using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Threading;
using Orbit;

// Exercises the installed payload using a private profile and private engine cache.
// It never opens the user's study directory, tray, network feeds or desktop shortcut.
static class UnrealRegression {
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
    static readonly Assembly Assembly=typeof(Model).Assembly;
    static readonly JavaScriptSerializer Json=new JavaScriptSerializer();
    static Window window;
    static string folder,session,library;
    static object Field(string name){return window.GetType().GetField(name,Flags).GetValue(window);}
    static void Check(bool value,string reason){if(!value)throw new InvalidOperationException(reason);}
    static async Task Until(Func<bool> ready,string reason,int ms=12000){
        var time=Stopwatch.StartNew();
        while(!ready()){
            if(time.ElapsedMilliseconds>ms)throw new TimeoutException(reason);
            await Task.Delay(100);
        }
    }
    static string Child(string name){return Path.Combine(session,name);}
    static void Put(string name,string text){
        string path=Child(name);
        File.WriteAllText(path+".test",text);File.Move(path+".test",path);
    }
    static async Task Frame(string name){
        Put("frame",name);await Until(()=>!File.Exists(Child("frame")),"Could not change view: "+name);
        await Task.Delay(name=="guide"?1200:500);
        Put("frame","snap");
        await Until(()=>File.Exists(Child("screen.png")),"No image: "+name);
        await Task.Delay(160);
        string file=Path.Combine(folder,name+".png");
        File.Move(Child("screen.png"),file);
        Check(new FileInfo(file).Length>30000,"Empty frame: "+name);
        Console.WriteLine("Rendered "+name);
    }
    static void VerifyGuide(Model m,string query,string expected){
        var type=Assembly.GetType("Orbit.LocalGuide");
        var classifier=Activator.CreateInstance(type,Flags,null,new object[]{m},null);
        var topics=(Topic[])type.GetMethod("Find",Flags).Invoke(classifier,new object[]{query});
        Check(topics.Length>0&&topics[0].Name.Contains(expected),"Guide mismatch: "+query+" -> "+string.Join(", ",topics.Select(t=>t.Name)));
    }
    static Entry Seed(){
        var data=new Library();
        DateTime now=DateTime.UtcNow.AddMinutes(-9);
        var book=new Entry{Title="Distributed Systems",Category="系统与网络",Topics=new List<string>{"dist","d_rpc","events","p2p"},
            State=1,Total=600,Page=250,Schedule=new PageSchedule(),Note="PRIVATE-SAMPLE-NOTE"};
        for(int i=3;i>=0;i--)book.History.Add(new ProgressUpdate{Page=250-i*20,Unit="页",State=1,Total=book.Total,Utc=now.AddHours(-i*2)});
        data.Entries.Add(book);
        var second=new Entry{Title="Designing Data-Intensive Applications",Category="系统与网络",State=1,Total=400,Page=180};
        for(int i=3;i>=0;i--)second.History.Add(new ProgressUpdate{Page=180-i*10,Unit="页",State=1,Total=400,Utc=now.AddHours(-i*2-1)});
        data.Entries.Add(second);
        Repository.Save(data,library);
        VerifyGuide(new Model(data),"我想学分布式系统，应该先学什么？","分布式系统");
        VerifyGuide(new Model(Library.Mathematics()),"学习概率与统计","概率与统计");
        var ph=new Model(Library.Physics());var focus=ph.Topics.First(t=>t.Name.Length>4);
        VerifyGuide(ph,focus.Name,focus.Name);
        Console.WriteLine("PASS subject retrieval and ranking.");
        return book;
    }
    static async Task Run(Entry book){
        window.GetType().GetMethod("StartEngine",Flags).Invoke(window,new object[]{true});
        await Until(()=>(bool)Field("activeEngine")||!(bool)Field("booting"),"Engine startup",105000);
        Check((bool)Field("activeEngine"),"Engine could not start");
        var ue=(Process)Field("engine");
        Check(!ue.HasExited&&!window.IsVisible,"UE must own the main view after startup");
        session=(string)Field("session");
        Check(File.ReadAllText(Child("atlas.json")).Contains("1 天 11 小时"),"Wrong duration");
        Check(!File.ReadAllText(Child("atlas.json")).Contains("PRIVATE-SAMPLE-NOTE"),"Note in engine projection");
        await Task.Delay(1350);
        foreach(var view in new[]{"home","math","physics","reading","scores","guide"})await Frame(view);
        var rank=(int)Field("revision");
        window.GetType().GetField("refreshTime",Flags).SetValue(window,DateTime.UtcNow.AddSeconds(-1));
        await Until(()=>(DateTime)Field("refreshTime")>DateTime.UtcNow&&!File.Exists(Child("changed")),"Timer refresh");
        Check((int)Field("revision")==rank,"Time-only refresh invalidated the current page edit");
        Put("command.json",Json.Serialize(new{action="page",subject=0,id=book.Id,value="270",rev=rank}));
        await Until(()=>(int)Field("revision")>rank&&!File.Exists(Child("changed")),"Save and refresh");
        var saved=Repository.Load(library);
        Check(saved.Entries[0].Page==270&&saved.Entries[0].History.Count==5&&saved.Entries[1].Page==180,"Wrong progress");
        Check(saved.Entries[0].Note==book.Note,"Lost original note");
        Put("command.json",Json.Serialize(new{action="page",subject=0,id=book.Id,value="273",rev=rank}));
        await Until(()=>!File.Exists(Child("command.json")),"Stale edit");
        Check(Repository.Load(library).Entries[0].Page==270,"Stale edit was applied");
        var current=(int)Field("revision");
        Put("command.json",Json.Serialize(new{action="page",subject=0,id=book.Id,value="601",rev=current}));
        await Until(()=>!File.Exists(Child("command.json")),"Invalid page");
        Check(Repository.Load(library).Entries[0].Page==270,"Invalid page was applied");
        Put("command.json",Json.Serialize(new{action="route",subject=1,id="",rev=current}));
        await Until(()=>window.IsVisible&&(string)Field("page")=="路线图","Route handoff");
        Check(((Model)window.GetType().GetProperty("M",Flags).GetValue(window,null)).Data.IsMath,"Wrong subject");
        Check((bool)window.GetType().GetMethod("EngineVisibility",Flags).Invoke(window,new object[]{true}),"Could not return to UE");
        Check(!window.IsVisible,"Workbench did not yield to the star map");
        var visibility=window.GetType().GetMethod("EngineVisibility",Flags);
        Check((bool)visibility.Invoke(window,new object[]{false})&&(bool)Field("engineHidden"),"Tray hide");
        Check((bool)visibility.Invoke(window,new object[]{true})&&!(bool)Field("engineHidden"),"Tray restore");
        window.Close();
        Check(!File.Exists(Child("atlas.json")),"Session data not removed");
        Console.WriteLine("PASS UE5 runtime, forecast, book persistence, stale/invalid updates, route handoff and cleanup.");
    }
    [STAThread] static int Main(string[] args){
        try{
            folder=Path.GetFullPath(args[0]);
            if(Directory.Exists(folder))throw new IOException("Use a fresh folder.");
            Directory.CreateDirectory(folder);
            library=Path.Combine(folder,"library.xml");
            var book=Seed();
            var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            Assembly.GetType("Orbit.Program").GetMethod("Theme",Flags).Invoke(null,new object[]{app});
            window=(Window)Activator.CreateInstance(Assembly.GetType("Orbit.MainWindow"),Flags,null,new object[]{folder,false},null);
            window.Opacity=0;window.ShowActivated=false;window.ShowInTaskbar=false;
            app.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(async ()=>{
                try{await Run(book);app.Shutdown(0);}
                catch(Exception err){Console.Error.WriteLine(err);window.Close();app.Shutdown(1);}
            }));
            return app.Run(window);
        }catch(Exception err){Console.Error.WriteLine(err);return 1;}
    }
}
