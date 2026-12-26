using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;

[assembly:System.Runtime.CompilerServices.InternalsVisibleTo("OrbitAtlas.Checks")]
[assembly:System.Reflection.AssemblyTitle("OrbitAtlas")]
namespace Orbit {
// One UE process owns the only work surface. This windowless process holds the
// per-user library mutex and serializes writes, including changes from the tray.
internal sealed class Session:ApplicationContext {
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr handle);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr handle,int cmd);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr handle);
    readonly JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=16*1024*1024};
    internal readonly Workspace db;
    readonly string dir;
    readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer{Interval=60};
    readonly EventWaitHandle restore;
    readonly string[] args;
    NotifyIcon tray;
    internal Process engine;
    IntPtr hwnd;
    DateTime boot,nextSnapshot,nextFeed,check;
    bool started,busy,done;
    internal string FileAt(string name){return Path.Combine(dir,name);}
    void Write(string name,object value){
        string path=FileAt(name),tmp=path+".new";
        File.WriteAllText(tmp,json.Serialize(value),new UTF8Encoding(false));
        if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
    }
    void Publish(){
        Write("atlas.json",db.Snapshot());
        if(engine!=null)File.WriteAllText(FileAt("changed"),"1");
        db.Changed=false;nextSnapshot=DateTime.UtcNow.AddMinutes(5);
    }
    internal Session(string folder,EventWaitHandle signal,string[] options,bool test){
        args=options;restore=signal;
        db=new Workspace(folder,test);
        dir=Path.Combine(test?folder:Path.GetTempPath(),"OrbitAtlas-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try{
            var game=EngineBundle.Prepare(test?Path.Combine(folder,"qa-engine"):EngineBundle.Root);
            Publish();
            int[] size=db.ScreenSize();
            var flags="-Windowed -ForceRes -dx11 -NoSplash -NoSound -Unattended -NoScreenMessages -ResX="+size[0]+" -ResY="+size[1]+
                " -AtlasOwner="+Process.GetCurrentProcess().Id+" -AtlasSession=\""+dir+"\""+
                (test?" -AtlasCapture -UserDir=\""+Path.Combine(folder,"render-test")+"\"":"");
            engine=Process.Start(new ProcessStartInfo(game,flags){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(game),
                WindowStyle=test?ProcessWindowStyle.Hidden:ProcessWindowStyle.Normal});
            if(!test){
                var menu=new ContextMenu(new[]{new MenuItem("打开 OrbitAtlas",(s,e)=>Restore()),
                    new MenuItem("最小化到托盘",(s,e)=>{if(hwnd!=IntPtr.Zero)ShowWindowAsync(hwnd,0);}),
                    new MenuItem("-"),new MenuItem("完全退出",(s,e)=>{if(db.Editing){Restore();Write("exit-request",true);}else ExitThread();})});
                using(var stream=typeof(Session).Assembly.GetManifestResourceStream("orbit-icon"))
                    tray=new NotifyIcon{Icon=new System.Drawing.Icon(stream),Text="OrbitAtlas  ·  "+ReleaseInfo.Tag,ContextMenu=menu,Visible=true};
                tray.MouseDoubleClick+=(s,e)=>{if(e.Button==MouseButtons.Left)Restore();};
            }
            boot=DateTime.UtcNow;nextFeed=boot.AddSeconds(10);
            timer.Tick+=Tick;timer.Start();
        }catch{Stop();throw;}
    }
    void Restore(){
        if(hwnd==IntPtr.Zero)return;
        ShowWindowAsync(hwnd,IsIconic(hwnd)?9:5);SetForegroundWindow(hwnd);
    }
    void Ready(){
        started=true;
        if(args.Length<2||args[0]!="--installed")return;
        Guid token;
        if(!Guid.TryParseExact(args[1],"N",out token))return;
        try{using(var ev=EventWaitHandle.OpenExisting(Desktop.EventName(args[1])))ev.Set();}
        catch(WaitHandleCannotBeOpenedException){return;}
        if(args.Length==3&&Guid.TryParseExact(args[2],"N",out token)){
            var temp=Desktop.TempFile(args[2]);ThreadPool.QueueUserWorkItem(delegate{
                for(int n=0;n<12&&File.Exists(temp);n++){Thread.Sleep(1000);Desktop.TryDelete(temp);}
            });
        }
    }
    void Tick(object sender,EventArgs args0){
        if(busy||done)return;
        busy=true;
        try{
            var now=DateTime.UtcNow;
            if(engine.HasExited){
                if(!started||engine.ExitCode!=0)throw new IOException("UE5 未能正常运行。请检查 DirectX 11 驱动和 Visual C++ x64 运行库。");
                ExitThread();return;
            }
            if(!started){
                if(File.Exists(FileAt("ready")))Ready();
                else if(now-boot>TimeSpan.FromSeconds(55))throw new IOException("星图启动超时，请检查显卡和引擎资源。");
                return;
            }
            if(hwnd==IntPtr.Zero){engine.Refresh();hwnd=engine.MainWindowHandle;}
            if(restore!=null&&restore.WaitOne(0))Restore();
            if(now>=check){check=now.AddSeconds(1);db.Pump(now>=nextFeed&&!db.Test);if(now>=nextFeed)nextFeed=now.AddMinutes(15);}
            var path=FileAt("command.json");
            if(File.Exists(path)){
                if(new FileInfo(path).Length>512*1024){Desktop.TryDelete(path);return;}
                Command cmd;
                try{cmd=json.Deserialize<Command>(File.ReadAllText(path));}catch(ArgumentException){cmd=null;}
                Desktop.TryDelete(path);
                if(cmd!=null){
                    var reply=db.Dispatch(cmd);
                    if(db.Changed)Publish();
                    Write("reply.json",reply);
                }
            }else if(db.Changed||now>=nextSnapshot)Publish();
            if(db.Quit)ExitThread();
        }catch(Exception err){
            Environment.ExitCode=1;
            if(db.Test)Console.WriteLine(err);
            if(!db.Test&&(args.Length==0||args[0]!="--installed"))MessageBox.Show(err.GetBaseException().Message,"OrbitAtlas");
            ExitThread();
        }finally{busy=false;}
    }
    protected override void ExitThreadCore(){Stop();base.ExitThreadCore();}
    protected override void Dispose(bool disposing){if(disposing)Stop();base.Dispose(disposing);}
    void Stop(){
        if(done)return;done=true;
        timer.Stop();timer.Dispose();
        db.CancelUpdate();
        if(tray!=null){tray.Visible=false;tray.Dispose();}
        try{File.WriteAllText(FileAt("quit"),"1");}catch(IOException){}
        if(engine!=null){if(!engine.HasExited)engine.WaitForExit(2300);engine.Dispose();}
        foreach(string name in new[]{"atlas.json","command.tmp","command.json","changed","reply.json","quit","ready","exit-request","frame"}){
            Desktop.TryDelete(FileAt(name));Desktop.TryDelete(FileAt(name+".new"));
        }
        try{Directory.Delete(dir);}catch(IOException){}catch(UnauthorizedAccessException){}
    }
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int process);
    [STAThread] static void Main(string[] args){
        try{
            if(args.Length>0&&args[0]=="--uninstall"){Desktop.Uninstall(args);return;}
            bool owner;
            using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,ReleaseInfo.DesktopMutex+".Restore"))
            using(var mutex=new Mutex(true,ReleaseInfo.DesktopMutex,out owner)){
                if(!owner){
                    if(args.Length>=2&&args[0]=="--installed")Environment.ExitCode=1;
                    else{
                        foreach(var other in Process.GetProcessesByName("OrbitAtlas"))using(other){
                            try{if(Desktop.Same(other.MainModule.FileName,Desktop.Running))AllowSetForegroundWindow(other.Id);}
                            catch(System.ComponentModel.Win32Exception){}catch(InvalidOperationException){}
                        }
                        signal.Set();
                    }
                    return;
                }
                using(var session=new Session(Repository.Folder,signal,args,false))Application.Run(session);
            }
        }catch(Exception err){
            Environment.ExitCode=1;
            if(args.Length==0||args[0]!="--installed")MessageBox.Show(err.GetBaseException().Message,"OrbitAtlas");
        }
    }
}
}
