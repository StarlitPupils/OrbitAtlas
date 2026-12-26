using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Orbit {
// The existing single-instance desktop process remains the only writer.
// UE receives a projection with no notes, evidence text or file paths.
internal partial class MainWindow {
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr window,int command);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
    readonly JavaScriptSerializer serializer=new JavaScriptSerializer{MaxJsonLength=8*1024*1024};
    readonly DispatcherTimer engineTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(160)};
    Process engine;
    string session;
    int revision;
    bool booting,activeEngine,engineDirty,commandBusy,hostClosed,engineHidden;
    Border cover;
    DateTime bootTime,refreshTime;
    LocalGuide guide;
    Model guideModel;
    internal bool InEngine {get{return activeEngine&&!IsVisible&&!engineHidden;}}
    string PathInSession(string name){return Path.Combine(session,name);}
    internal sealed class Command {
        public string action {get;set;}
        public int subject {get;set;}
        public int rev {get;set;}
        public string id {get;set;}
        public string value {get;set;}
    }
    void Emit(string name,object payload){
        string path=PathInSession(name),temp=path+".new";
        File.WriteAllText(temp,serializer.Serialize(payload),new UTF8Encoding(false));
        if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
    }
    void PublishAtlas(){
        var now=DateTime.UtcNow;
        if(!activeEngine||engineDirty)revision++;
        Emit("atlas.json",new{rev=revision,motion=Motion.Enabled,subjects=profiles.Select(p=>LocalGuide.Snapshot(p.M,p.DisplayName,now)).ToArray()});
        if(activeEngine)File.WriteAllText(PathInSession("changed"),"1");
        engineDirty=false;refreshTime=now.AddMinutes(5);
    }
    void Reply(Command cmd,string message){
        Emit("reply.json",new{subject=cmd.subject,message});
    }
    async Task HandleCommand(Command cmd){
        if(cmd==null||cmd.subject<0||cmd.subject>=profiles.Count)return;
        if(cmd.rev!=revision){Reply(cmd,"进度已刷新，请重试。");return;}
        var target=profiles[cmd.subject];var m=target.M;
        var value=cmd.value??"";
        var book=m.Data.Entries.FirstOrDefault(e=>e.Id==cmd.id&&!e.IsReadingPlan&&e.State==1);
        if(cmd.action=="ask"){
            if(guideModel!=m){guide=new LocalGuide(m);guideModel=m;}
            var result=guide.Find(value);
            Emit("reply.json",new{subject=cmd.subject,items=LocalGuide.Describe(m,result),
                message=result.Length==0?"没有找到匹配内容，请更换关键词或学科。":""});
            return;
        }
        if(cmd.action=="motion"){
            if(Motion.Effects!=(value=="on"))ToggleEffects();
            return;
        }
        if(cmd.action=="page"){
            int at;
            if(book==null||book.Kind!="书籍"||book.Total<=0||!int.TryParse(value,out at)||at<0||at>book.Total){
                Reply(cmd,"请核对当前书籍和页码。");return;
            }
            if(at==book.Page){Reply(cmd,"页码未变化，已保留原记录。");return;}
            OpenSubject(target);
            var updated=book.WithProgress(at);
            bool saved=await CommitAsync(data=>data.Entries[data.Entries.FindIndex(e=>e.Id==book.Id)]=updated,"已更新阅读进度");
            if(!hostClosed)Reply(cmd,saved?(updated.Finished?"已读完，记录已归档。":"已保存至本地。"):"保存失败，原记录已保留。");
            return;
        }
        string tab;
        switch(cmd.action){
            case "learned":tab="已学习";break;
            case "pending":tab="未学习";break;
            case "topics":tab="知识点";break;
            case "route":tab="路线图";break;
            case "sharing":tab="跨学科同步";break;
            case "assessment":tab="能力评估";break;
            case "template":tab="模板库";break;
            case "plan":case "topic":case "work":case "add":case "progress":case "history":
            case "catalog":case "settings":tab="正在学习";break;
            default:return;
        }
        ShowWorkbench();OpenSubject(target,tab);
        Topic t;
        switch(cmd.action){
            case "topic":if(m.Index.TryGetValue(cmd.id??"",out t))TopicDialog(t);break;
            case "plan":if(m.Index.TryGetValue(cmd.id??"",out t))PickReadingPlan(t,goal:true);break;
            case "progress":if(book!=null)ProgressDialog(book);break;
            case "history":if(book!=null)ProgressHistory(book);break;
            case "add":EditEntry(1);break;
            case "catalog":BrowseBooks(1);break;
            case "settings":Settings(false);break;
            case "assessment":if(m.Areas.Contains(cmd.id)){selectedArea=cmd.id;Render();}break;
        }
    }
    void ShowWorkbench(){
        if(!IsVisible)Show();
        if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;
        Activate();
        if(engine!=null&&!engine.HasExited&&engine.MainWindowHandle!=IntPtr.Zero)ShowWindowAsync(engine.MainWindowHandle,6);
    }
    internal bool EngineVisibility(bool visible){
        if(!activeEngine||engine==null||engine.HasExited||IsVisible&&OwnedWindows.OfType<Window>().Any(w=>w.IsVisible))return false;
        if(engine.MainWindowHandle==IntPtr.Zero)engine.Refresh();
        var handle=engine.MainWindowHandle;
        if(handle==IntPtr.Zero)return false;
        if(!visible){ShowWindowAsync(handle,0);engineHidden=true;return true;}
        ShowWindowAsync(handle,IsIconic(handle)?9:5);
        engineHidden=false;SetForegroundWindow(handle);
        if(IsVisible)Hide();
        return true;
    }
    void EndCover(){
        if(cover!=null){shell.Children.Remove(cover);cover=null;}
        booting=false;
    }
    void CloseEngine(){
        engineTimer.Stop();engineTimer.Tick-=ServiceEngine;
        if(session!=null){
            try{File.WriteAllText(PathInSession("quit"),"quit");}catch(IOException){}catch(UnauthorizedAccessException){}
            if(engine!=null&&!engine.HasExited)engine.WaitForExit(1600);
            foreach(string name in new[]{"atlas.json","atlas.json.new","ready","reply.json","reply.json.new","command.json","command.tmp","changed","quit"})
                Desktop.TryDelete(PathInSession(name));
            try{Directory.Delete(session);}catch(IOException){}catch(UnauthorizedAccessException){}
            session=null;
        }
        if(engine!=null){engine.Dispose();engine=null;}
        activeEngine=false;EndCover();
    }
    async void ServiceEngine(object sender,EventArgs args){
        if(hostClosed||commandBusy||engine==null||writing)return;
        commandBusy=true;
        try{
            if(engine.HasExited){
                bool normal=activeEngine&&engine.ExitCode==0;
                CloseEngine();
                if(normal&&!IsVisible){Close();return;}
                ShowWorkbench();Render();
                if(!normal)Toast("UE5 未能正常运行，已切换到兼容工作台。");
                return;
            }
            if(!activeEngine){
                if(File.Exists(PathInSession("ready"))){
                    activeEngine=true;EndCover();Render();EngineVisibility(true);
                }else if(DateTime.UtcNow-bootTime>TimeSpan.FromSeconds(45)){
                    CloseEngine();ShowWorkbench();Toast("UE5 启动超时，仍可在工作台学习。");
                }
                return;
            }
            if(OwnedWindows.OfType<Window>().Any(w=>w.IsVisible))return;
            if(engineDirty||DateTime.UtcNow>=refreshTime)PublishAtlas();
            var path=PathInSession("command.json");
            if(!File.Exists(path))return;
            if(new FileInfo(path).Length>8192){Desktop.TryDelete(path);return;}
            var text=File.ReadAllText(path);Desktop.TryDelete(path);
            await HandleCommand(serializer.Deserialize<Command>(text));
            if(!hostClosed&&engineDirty)PublishAtlas();
        }catch(Exception ex){
            if(!hostClosed){ShowWorkbench();Toast("星图同步失败。"+ex.GetBaseException().Message);}
        }finally{commandBusy=false;}
    }
    internal async void StartEngine(bool capture=false){
        if(hostClosed||booting||writing||EngineVisibility(true))return;
        if(engine!=null||!EngineBundle.Available)return;
        booting=true;
        var label=U.Col(Motion.Atom(66),U.Margin(U.Number("OrbitAtlas",32,U.Aqua),0,18,0,14),
            U.T("正在启动学科星图，首次启动需要准备 UE5 资源。",14,U.Soft));
        label.HorizontalAlignment=HorizontalAlignment.Center;label.VerticalAlignment=VerticalAlignment.Center;
        cover=new Border{Background=U.B(U.Bg),Child=label};Grid.SetColumnSpan(cover,2);shell.Children.Add(cover);
        try{
            string game=await Task.Run(()=>EngineBundle.Prepare(capture?Path.Combine(dataDir,"qa-engine"):EngineBundle.Root));
            if(hostClosed)return;
            session=Path.Combine(capture?dataDir:Path.GetTempPath(),"OrbitAtlas-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(session);PublishAtlas();
            int w=(int)Math.Max(720,Math.Min(1520,SystemParameters.WorkArea.Width*.92));
            int h=(int)Math.Max(460,Math.Min(w*.62,SystemParameters.WorkArea.Height*.88));
            var options="-Windowed -dx11 -NoSplash -NoSound -Unattended -NoScreenMessages -ResX="+w+" -ResY="+h+
                " -AtlasOwner="+Process.GetCurrentProcess().Id+" -AtlasSession=\""+session+"\""+(capture?" -AtlasCapture -UserDir=\""+Path.Combine(dataDir,"render-test")+"\"":"");
            engine=Process.Start(new ProcessStartInfo(game,options){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(game),
                WindowStyle=capture?ProcessWindowStyle.Hidden:ProcessWindowStyle.Normal});
            bootTime=DateTime.UtcNow;engineTimer.Tick+=ServiceEngine;engineTimer.Start();
        }catch(Exception ex){
            CloseEngine();if(!hostClosed){ShowWorkbench();Toast("UE5 暂不可用，可继续使用工作台。"+ex.GetBaseException().Message);}
        }
    }
}
}
