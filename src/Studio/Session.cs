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
    bool started,busy,done,parking,resumeRequested,hasRun,notified;
    internal bool Sleeping {get;private set;}
    DateTime parkingAt,compactAt;
    string game;
    SynchronizationContext context;
    FileSystemWatcher commands;
    RegisteredWaitHandle onRestore;
    int queued;
    // Windows posts commands as soon as the renderer closes the temporary file.
    // A slow timer remains as a fallback for dropped filesystem notifications.
    void Wake(){
        var target=context;
        if(target==null||Interlocked.Exchange(ref queued,1)!=0)return;
        try{target.Post(_=>{Interlocked.Exchange(ref queued,0);Tick(null,EventArgs.Empty);},null);}
        catch(InvalidOperationException){Interlocked.Exchange(ref queued,0);}
    }
    void Watch(){
        context=SynchronizationContext.Current;
        if(context==null)return;
        try{
            commands=new FileSystemWatcher(dir,"command.json"){NotifyFilter=NotifyFilters.FileName};
            commands.Created+=(s,e)=>Wake();commands.Renamed+=(s,e)=>Wake();
            commands.EnableRaisingEvents=true;
        }catch(IOException){if(commands!=null)commands.Dispose();commands=null;}
        if(restore!=null)onRestore=ThreadPool.RegisterWaitForSingleObject(restore,(state,timedOut)=>{
            try{context.Post(_=>{if(!done)Restore();},null);}catch(InvalidOperationException){}
        },null,Timeout.Infinite,false);
    }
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
            game=EngineBundle.Prepare(test?Path.Combine(folder,"qa-engine"):EngineBundle.Root);
            Publish();
            StartRenderer();
            if(!test){
                var menu=new ContextMenu(new[]{new MenuItem("打开 OrbitAtlas",(s,e)=>Restore()),
                    new MenuItem("最小化到托盘",(s,e)=>HideToTray()),
                    new MenuItem("-"),new MenuItem("完全退出",(s,e)=>{if(db.Editing){Restore();Write("exit-request",true);}else ExitThread();})});
                using(var stream=typeof(Session).Assembly.GetManifestResourceStream("orbit-icon"))
                    tray=new NotifyIcon{Icon=new System.Drawing.Icon(stream),Text="OrbitAtlas  ·  "+ReleaseInfo.Tag,ContextMenu=menu,Visible=true};
                tray.MouseDoubleClick+=(s,e)=>{if(e.Button==MouseButtons.Left)Restore();};
            }
            boot=DateTime.UtcNow;nextFeed=boot.AddSeconds(10);
            timer.Tick+=Tick;timer.Start();
        }catch{Stop();throw;}
    }
    void StartRenderer(){
        int[] size=db.Test&&args.Contains("--4k")?new[]{3840,2160}:db.ScreenSize();
        var flags="-Windowed -ForceRes -dx11 -NoSplash -NoSound -Unattended -NoScreenMessages -ResX="+size[0]+" -ResY="+size[1]+
            " -AtlasOwner="+Process.GetCurrentProcess().Id+" -AtlasSession=\""+dir+"\""+
            (db.Test?" -AtlasCapture -UserDir=\""+Path.Combine(db.Folder,"render-test")+"\"":"");
        Desktop.TryDelete(FileAt("ready"));Desktop.TryDelete(FileAt("park"));
        hwnd=IntPtr.Zero;started=false;
        engine=Process.Start(new ProcessStartInfo(game,flags){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(game),
            WindowStyle=db.Test?ProcessWindowStyle.Hidden:ProcessWindowStyle.Normal});
        engine.Exited+=(s,e)=>Wake();
        engine.EnableRaisingEvents=true;
        boot=DateTime.UtcNow;timer.Interval=65;
        Sleeping=false;
    }
    internal void HideToTray(){
        if(done||!started||parking||Sleeping)return;
        if(hwnd==IntPtr.Zero){engine.Refresh();hwnd=engine.MainWindowHandle;}
        try{
            Write("park",true);parking=true;parkingAt=DateTime.UtcNow;
            if(hwnd!=IntPtr.Zero)ShowWindowAsync(hwnd,0);
            timer.Interval=100;
        }catch(IOException){Restore();}
    }
    internal void Restore(){
        if(done)return;
        if(parking){resumeRequested=true;return;}
        if(Sleeping){
            try{StartRenderer();}
            catch(Exception ex){
                if(db.Test)throw;
                MessageBox.Show("恢复失败，请重试。"+ex.Message,"OrbitAtlas");
            }
            return;
        }
        if(hwnd==IntPtr.Zero){resumeRequested=true;return;}
        ShowWindowAsync(hwnd,IsIconic(hwnd)?9:5);SetForegroundWindow(hwnd);
    }
    static void Compact(){
        System.Runtime.GCSettings.LargeObjectHeapCompactionMode=System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce;
        GC.Collect(2,GCCollectionMode.Forced,true,true);
    }
    void Ready(){
        started=true;
        Desktop.TryDelete(FileAt("resume.json"));
        if(!hasRun){Watch();hasRun=true;}
        timer.Interval=commands!=null?350:70;
        compactAt=DateTime.UtcNow.AddSeconds(1);
        if(notified)return;
        notified=true;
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
    // Windows may deliver the rename event before the publisher releases
    // command.json. Defer to the next timer tick, never block the UI thread.
    // Consume before dispatch so a locked delete cannot replay a saved edit.
    internal static bool TryConsumeCommand(string path,out string content){
        content=null;
        try{
            string payload=null;
            using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete)){
                if(file.Length<=512*1024)
                    using(var reader=new StreamReader(file,Encoding.UTF8))payload=reader.ReadToEnd();
            }
            File.Delete(path);
            content=payload;
            return payload!=null;
        }catch(FileNotFoundException){return false;}
        catch(IOException error){
            int code=error.HResult&0xffff;
            if(code==32||code==33)return false;
            throw;
        }
    }
    void Tick(object sender,EventArgs args0){
        if(busy||done)return;
        busy=true;
        try{
            var now=DateTime.UtcNow;
            if(restore!=null&&onRestore==null&&restore.WaitOne(0))Restore();
            if(Sleeping){if(db.Quit)ExitThread();return;}
            if(engine.HasExited){
                if(parking&&File.Exists(FileAt("resume.json"))){
                    // The UE process has confirmed an atomic snapshot. Keep the in-memory
                    // view model, including the action IDs and editor stack, until restore.
                    engine.Dispose();engine=null;hwnd=IntPtr.Zero;
                    started=false;parking=false;Sleeping=true;
                    timer.Interval=onRestore!=null?4000:300;
                    Desktop.TryDelete(FileAt("ready"));Desktop.TryDelete(FileAt("park"));
                    Compact();
                    if(resumeRequested){resumeRequested=false;Restore();}
                    return;
                }
                if(!started||engine.ExitCode!=0)throw new IOException("UE5 未能正常运行。请检查 DirectX 11 驱动和 Visual C++ x64 运行库。");
                ExitThread();return;
            }
            if(!started){
                if(File.Exists(FileAt("ready")))Ready();
                else if(now-boot>TimeSpan.FromSeconds(55))throw new IOException("星图启动超时，请检查显卡和引擎资源。");
                return;
            }
            if(hwnd==IntPtr.Zero){engine.Refresh();hwnd=engine.MainWindowHandle;}
            if(parking&&now-parkingAt>TimeSpan.FromSeconds(7)&&!File.Exists(FileAt("resume.json"))){
                Desktop.TryDelete(FileAt("park"));parking=false;resumeRequested=true;
            }
            if(!parking&&resumeRequested){resumeRequested=false;Restore();}
            if(!parking&&now>=check){check=now.AddSeconds(1);db.Pump(now>=nextFeed&&!db.Test);if(now>=nextFeed)nextFeed=now.AddMinutes(15);}
            var path=FileAt("command.json");
            if(File.Exists(path)){
                string payload;
                if(!TryConsumeCommand(path,out payload))return;
                Command cmd;
                try{cmd=json.Deserialize<Command>(payload);}catch(ArgumentException){cmd=null;}
                if(cmd!=null){
                    db.DisplayHandle=hwnd;
                    var reply=db.Dispatch(cmd);
                    if(db.Changed)Publish();
                    Write("reply.json",reply);
                }
            }else if(!parking&&(db.Changed||now>=nextSnapshot))Publish();
            else if(!parking&&now>=compactAt){compactAt=DateTime.MaxValue;Compact();}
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
        if(commands!=null)commands.Dispose();
        if(onRestore!=null)onRestore.Unregister(null);
        db.CancelUpdate();
        if(tray!=null){tray.Visible=false;tray.Dispose();}
        try{File.WriteAllText(FileAt("quit"),"1");}catch(IOException){}
        if(engine!=null){if(!engine.HasExited)engine.WaitForExit(2300);engine.Dispose();}
        foreach(string name in new[]{"atlas.json","command.tmp","command.json","changed","reply.json","quit","ready","exit-request","frame","park","resume.tmp","resume.json"}){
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
