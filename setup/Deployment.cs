using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;

namespace Orbit {
// Stage and verify on the destination volume before the running app exits.
// Only replace the single program image. A portable copy keeps its own name.
internal sealed class Deployment : IDisposable {
    internal readonly string Target;
    readonly string stage,backup,previous;
    internal Deployment(string target,bool update){
        Target=target;
        Directory.CreateDirectory(Path.GetDirectoryName(target));
        if(File.Exists(target)){
            var old=Desktop.CheckApplication(target);
            if(old>ReleaseInfo.Current || (update&&old==ReleaseInfo.Current))
                throw new InvalidOperationException("已有相同或更高版本，请使用最新安装包。");
            previous=Desktop.Digest(target);
        }else if(update)throw new FileNotFoundException("未找到正在更新的程序。");
        string prefix=target+"."+Guid.NewGuid().ToString("N");
        stage=prefix+".new.exe";backup=prefix+".bak";
        try{
            var assembly=Assembly.GetExecutingAssembly();
            using(var input=assembly.GetManifestResourceStream("desktop"))
            using(var output=new FileStream(stage,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                input.CopyTo(output);output.Flush(true);
            }
            using(var reader=new StreamReader(assembly.GetManifestResourceStream("checksum"))){
                if(Desktop.Digest(stage)!=reader.ReadToEnd().Trim()||Desktop.CheckApplication(stage)!=ReleaseInfo.Current)
                    throw new InvalidDataException("程序包不完整，请重新下载。");
            }
        }catch{Dispose();throw;}
    }
    internal void Apply(Action<string> launch){
        if(previous!=null){
            if(Desktop.Digest(Target)!=previous)throw new IOException("原程序已变化，请重试。");
            File.Replace(stage,Target,backup);
        }else File.Move(stage,Target);
        try{
            using(var locked=File.Open(Target,FileMode.Open,FileAccess.Read,FileShare.Read)){
                using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("checksum")))
                    if(Desktop.Digest(locked)!=reader.ReadToEnd().Trim())throw new InvalidDataException("安装校验失败。");
                launch(Target);
            }
        }
        catch{
            if(previous!=null)File.Replace(backup,Target,null);
            else File.Delete(Target);
            throw;
        }
        if(previous!=null)Desktop.TryDelete(backup);
    }
    public void Dispose(){Desktop.TryDelete(stage);}
    internal static void Launch(string target){Launch(target,null);}
    static void Launch(string target,string cleanup){
        string token=Guid.NewGuid().ToString("N");
        using(var started=new EventWaitHandle(false,EventResetMode.ManualReset,Desktop.EventName(token)))
        using(var app=Process.Start(new ProcessStartInfo(target,"--installed "+token+(cleanup==null?"":" "+cleanup)){
            WorkingDirectory=Path.GetDirectoryName(target),UseShellExecute=false})){
            if(app==null)throw new IOException("无法启动 OrbitAtlas。");
            // First launch verifies the offline engine cache and waits for Slate readiness.
            for(int i=0;i<900;i++){
                if(started.WaitOne(100))return;
                if(app.HasExited)throw new IOException("新版启动失败，本次安装已撤销。");
            }
            // A slow disk or an open startup message must not cause a running
            // program to be replaced or forcibly terminated.
        }
    }
    internal static string Integrate(string target,bool shortcut){
        string warning="";
        try{Desktop.Register(target);}catch(Exception ex){warning="未能登记 Windows 卸载入口。"+ex.Message;}
        try{Desktop.StartMenu(target);}catch(Exception ex){warning+="\n开始菜单快捷方式未创建。"+ex.Message;}
        try{Desktop.RemovalShortcut(target);}catch(Exception ex){warning+="\n卸载快捷方式未创建。"+ex.Message;}
        if(shortcut)try{Desktop.Shortcut(target);}catch(Exception ex){warning+="\n桌面快捷方式未创建，可在设置中重试。"+ex.Message;}
        return warning.Trim();
    }
    internal static string Update(int id,string token){
        if(!Desktop.Same(Desktop.Running,Desktop.TempFile(token)))throw new InvalidOperationException("更新路径无效。");
        using(var ready=EventWaitHandle.OpenExisting(Desktop.EventName(token)))
        using(var source=Process.GetProcessById(id)){
            string target=source.MainModule.FileName;
            using(var deploy=new Deployment(target,true)){
                ready.Set();
                if(!source.WaitForExit(30000))throw new TimeoutException("原程序尚未退出，更新已取消。");
                try{deploy.Apply(path=>Launch(path,token));}
                catch{
                    // A failed replacement or launch leaves the original program usable.
                    if(File.Exists(target)&&Desktop.Digest(target)==deploy.previous)
                        Process.Start(new ProcessStartInfo(target){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(target)});
                    throw;
                }
                return Desktop.Same(target,Desktop.ApplicationPath)?Integrate(target,false):"";
            }
        }
    }
}
}
