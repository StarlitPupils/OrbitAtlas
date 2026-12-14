using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Orbit;

// Exercise the shipping WPF tree with a temporary library and no feed requests.
// Test realized row counts rather than a timing threshold tied to one computer.
static class DesktopRegression {
    const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly;
    static Window window;
    static void Check(bool condition,string message){if(!condition)throw new Exception(message);}
    static object Field(string key){return window.GetType().GetField(key,Flags).GetValue(window);}
    static object Call(string name,params object[] args){return window.GetType().GetMethod(name,Flags).Invoke(window,args);}
    static IEnumerable<T> Find<T>(DependencyObject root) where T:DependencyObject {
        if(root is T)yield return (T)root;
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
            foreach(var match in Find<T>(VisualTreeHelper.GetChild(root,i)))yield return match;
    }
    static List<T> Body<T>() where T:DependencyObject {
        window.UpdateLayout();return Find<T>((DependencyObject)Field("body")).ToList();
    }
    static Button Button(string text){return Body<Button>().First(b=>AutomationProperties.GetName(b)==text);}
    static void Click(string text){
        var button=Button(text);
        Check(button.IsEnabled,"Disabled "+text);
        button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
    }
    static async Task Idle(){
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        window.UpdateLayout();
    }
    static List<Connection> Rows(){
        return Body<Border>().Select(b=>b.Tag).OfType<Connection>().ToList();
    }
    static async Task CheckPlanRecommendations(){
        Call("Navigate","未学习");await Idle();
        var model=(Model)window.GetType().GetProperty("M",Flags).GetValue(window,null);
        var expected=model.Planner.Board();
        Action assertBoard=()=>{
            var ids=Body<Grid>().Select(AutomationProperties.GetAutomationId)
                .Where(id=>id.StartsWith("Recommendation:",StringComparison.Ordinal)).ToList();
            Check(ids.SequenceEqual(expected.Select(d=>"Recommendation:"+d.Target.Id)),"Shelf and roadmap ranks");
            var labels=Body<Button>().Select(AutomationProperties.GetHelpText).ToList();
            Check(expected.All(d=>labels.Contains(d.Target.Name+" "+d.Percent(false,true))),"Goal-adjusted independent ratings");
        };
        assertBoard();
        Body<TextBox>().Single().Text="分布式系统";await Idle();
        Check(Button("查看方向").IsEnabled,"Direct discovery from an empty shelf");
        Click("查看完整推荐  →");await Idle();
        Check((string)Field("page")=="路线图"&&(int)Field("roadTab")==1&&Button("独立推荐度").IsEnabled,"Full board navigation");
        Call("GoBack");await Idle();
        Check(Body<TextBox>().Single().Text=="分布式系统","Restore shelf query");
        Click(Body<Button>().Select(AutomationProperties.GetName).First(s=>s.StartsWith("待学知识点  ")));
        await Idle();assertBoard();
        Click("跳至下一步推荐  ↓");await Idle();
        Check(((ScrollViewer)Field("scroller")).VerticalOffset>0,"Jump below paginated topics");
        Body<TextBox>().Single().Text="Distributed Systems";await Idle();
        Check(Button("查看方向").IsEnabled,"English lookup");
        Click("设为下一步");
        for(int n=0;n<500&&(bool)Field("writing");n++)await Task.Delay(10);
        await Idle();
        var changed=(Model)window.GetType().GetProperty("M",Flags).GetValue(window,null);
        Check(changed.Planner.FocusId==expected.First().Target.Id,"Goal selected directly from shelf");
        Call("GoBack");await Idle();expected=changed.Planner.Board();assertBoard();
        Check((bool)Field("poolMode")&&Body<TextBox>().Single().Text=="Distributed Systems","Restore pool after goal selection");
        Console.WriteLine("PASS study direction lookup, recommendations in both planning tabs, scroll, choose and return.");
    }
    static async Task CheckPages(){
        Call("Navigate","跨学科同步");
        await Idle();
        var all=((SubjectSharing)Field("sharing")).Connections.OrderByDescending(c=>c.Familiarity>0)
            .ThenByDescending(c=>c.Manual!=null).ThenBy(c=>c.Kind).ToList();
        Check(all.Count>16,"Missing built-in connections");
        const string cs="计算机科学与人工智能 · ";
        Check(AutomationProperties.GetHelpText(Button(cs+"进度提升"))=="进度提升 2 项","Double-counted shared topics");
        Click(cs+"进度提升");
        Check(Rows().Count==3&&Rows().Select(c=>c.Target.Id).Distinct().Count()==2,"Show both sources for a tie");
        Click(cs+"同步完成");
        Check(Rows().Count==2&&Rows().All(c=>c.Target.Id=="sim"),"Completed topics only");
        Click(cs+"计入评估");
        Check(Rows().Count==3&&Rows().All(c=>c.Evidence>0),"Assessment contributions");
        Click("查看全部 6 项来源");
        Check(Button("停用此方向").IsEnabled&&Body<Button>().Count(b=>AutomationProperties.GetName(b).EndsWith("  ↗"))==13,
            "Show the full source bundle and its destination");
        Click("向量空间、基与维数   ·   60%  ↗");
        Call("GoBack");await Idle();
        Check(Button("收起详情").IsEnabled&&Rows().Count==3&&Body<ComboBox>()[1].SelectedIndex==8,"Restore filter and expanded bundle");
        Click("重置筛选");Click("收起概览");Click("展开概览");
        for(int start=0;start<all.Count;start+=8){
            var page=all.Skip(start).Take(8).ToList();
            var labels=Body<Button>().Select(AutomationProperties.GetName).ToList();
            Check(Rows().SequenceEqual(page)&&labels.Count(n=>n=="展开详情")==page.Count&&!labels.Contains("停用此方向"),
                "Only the current page may have rows and details should start collapsed");
            var names=labels.Where(n=>n.EndsWith("  ↗",StringComparison.Ordinal)).ToList();
            var topics=page.SelectMany(c=>new[]{c.Inputs[0],c.Target}).ToList();
            Check(names.Count==topics.Count&&topics.Select((t,i)=>names[i].StartsWith(t.Name+"   ·   ",StringComparison.Ordinal)).All(v=>v),
                "Wrong connection order at "+start);
            Check(Button("← 上一页").IsEnabled==(start>0),"Previous button");
            Check(Button("下一页 →").IsEnabled==(start+8<all.Count),"Next button");
            if(start+8<all.Count)Click("下一页 →");
        }
        var query=Body<TextBox>().Single();
        query.Text="invalid";query.Text=all.Last().Target.Id;
        await Idle();
        Check(Body<Button>().Any(b=>AutomationProperties.GetName(b).StartsWith(all.Last().Target.Name+"   ·   ")),"Search outside first page");
        Check(!Button("← 上一页").IsEnabled,"Reset page on query");
        query.Text="no-match-133";
        await Idle();
        Check(Rows().Count==0,"Empty search");
        query.Text="";
        Body<ComboBox>()[1].SelectedIndex=4;
        await Idle();
        Check(Rows().Count==0,"Latest filter wins");
        Body<ComboBox>()[1].SelectedIndex=0;
        Click("下一页 →");Click("展开详情");Click("停用此方向");
        for(int n=0;n<500&&(bool)Field("writing");n++)await Task.Delay(10);
        await Idle();
        Check(Button("← 上一页").IsEnabled&&Button("启用此方向").IsEnabled,"Keep page after an edit");
        Check(((SubjectSharing)Field("sharing")).Connections.Single(c=>c.Disabled).Rule==all[8].Rule,"Wrong rule saved");
        Console.WriteLine("PASS "+all.Count+" connections, all pages, search, filters and direction toggles.");
    }
    static async Task CheckSaves(string file){
        Action<string> fail=text=>{throw new Exception(text);};
        using(var gate=new ManualResetEventSlim()){
            var pending=(Task<bool>)Call("WriteLocalAsync",window,(Action)(()=>{if(!gate.Wait(5000))throw new TimeoutException();}),fail);
            try{
                await Idle();
                Check(!pending.IsCompleted&&!((UIElement)window.Content).IsEnabled,"Editor must wait for the worker");
                var duplicate=(Task<bool>)Call("WriteLocalAsync",window,(Action)(()=>{throw new Exception("Concurrent write");}),fail);
                Check(!await duplicate,"Duplicate save");
                window.Close();
                Check(window.IsVisible,"Do not close during replacement");
            }finally{gate.Set();}
            Check(await pending&&((UIElement)window.Content).IsEnabled,"Re-enable the editor");
        }
        var profile=(Model)window.GetType().GetProperty("M",Flags).GetValue(window,null);
        Action<Library> change=l=>l.Entries.Add(new Entry{Title="唯一记录",Total=30,Page=10,State=1});
        using(var blocked=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.None)){
            Check(!await (Task<bool>)Call("CommitAsync",change,"failed",null),"Failed write must not commit");
        }
        Check(profile.Data.Entries.Count==0&&Repository.Load(file).Entries.Count==0,"Rollback in memory and on disk");
        Check(await (Task<bool>)Call("CommitAsync",change,"saved",null),"Retry");
        Check(Repository.Load(file).Entries.Single().Page==10&&Repository.Load(file+".bak").Entries.Count==0,"Backup and retry");
        Console.WriteLine("PASS responsive dispatcher, duplicate and close guards, failed write, retry and backup.");
    }
    [STAThread] static int Main(){
        var folder=Path.Combine(Path.GetTempPath(),"OrbitAtlas-ui-"+Guid.NewGuid().ToString("N"));
        try{
            var file=Path.Combine(folder,"library.xml");
            Repository.Save(new Library(),file);
            // Both subjects independently complete the same CS topic. Only mathematics contributes to linear algebra.
            var math=Library.Mathematics();var physics=Library.Physics();
            math.Entries.Add(new Entry{Title="线性代数",Page=192,Total=320,State=1,Evidence=2,
                Topics="m_matrix,m_linear,m_det,m_eigen,m_inner,m_spectral".Split(',').ToList()});
            math.Entries.Add(new Entry{Title="蒙特卡洛",State=2,Page=100,Total=100,Evidence=2,Topics=new List<string>{"m_mc"}});
            physics.Entries.Add(new Entry{Title="计算物理",State=2,Page=100,Total=100,Evidence=2,Topics=new List<string>{"p_mc"}});
            Repository.Save(math,Path.Combine(folder,"mathematics.xml"));
            Repository.Save(physics,Path.Combine(folder,"physics.xml"));
            var assembly=typeof(Model).Assembly;
            var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            assembly.GetType("Orbit.Program").GetMethod("Theme",Flags).Invoke(null,new object[]{app});
            window=(Window)Activator.CreateInstance(assembly.GetType("Orbit.MainWindow"),Flags,null,new object[]{folder,false},null);
            window.Opacity=0;window.ShowActivated=false;window.ShowInTaskbar=false;
            app.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(async ()=>{
                try{await CheckPlanRecommendations();await CheckPages();await CheckSaves(file);app.Shutdown(0);}
                catch(Exception error){Console.Error.WriteLine(error);app.Shutdown(1);}
            }));
            return app.Run(window);
        }finally{
            foreach(var name in new[]{"library.xml","library.xml.bak","mathematics.xml","physics.xml","cross-subject.xml","cross-subject.xml.bak"})
                File.Delete(Path.Combine(folder,name));
            if(Directory.Exists(folder))Directory.Delete(folder,false);
        }
    }
}
