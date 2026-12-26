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
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Orbit;
using Forms=System.Windows.Forms;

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
        var button=Body<Button>().FirstOrDefault(b=>AutomationProperties.GetName(b)==text);
        Check(button!=null,"Missing button "+text);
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
    static byte[] Frame(FrameworkElement scene){
        int width=(int)scene.ActualWidth,height=(int)scene.ActualHeight;
        Check(width>100&&height>90,"Empty scene");
        var bitmap=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
        bitmap.Render(scene);
        var pixels=new byte[width*height*4];
        bitmap.CopyPixels(pixels,width*4,0);return pixels;
    }
    static async Task CheckSubjectScenes(){
        var type=typeof(Model).Assembly.GetType("Orbit.SubjectScene",true);
        Func<FrameworkElement,bool> playing=v=>(bool)type.GetProperty("Playing",Flags).GetValue(v,null);
        Func<FrameworkElement,CurriculumKind> kind=v=>(CurriculumKind)type.GetField("Subject",Flags).GetValue(v);
        Func<FrameworkElement[]> scenes=()=>Body<FrameworkElement>().Where(v=>v.GetType()==type).ToArray();
        var assets=type.Assembly.GetManifestResourceNames();
        Check(!assets.Any(n=>n.IndexOf("observer",StringComparison.OrdinalIgnoreCase)>=0),"Unexpected video payload");
        foreach(string id in new[]{"computing","mathematics","physics"})
            Check(assets.Contains("scene-"+id),"Missing scene "+id);
        Func<FrameworkElement,int> widthOf=v=>((BitmapSource)type.GetMethod("Backdrop",Flags).Invoke(v,null)).PixelWidth;
        var cards=scenes();
        Check(cards.All(v=>widthOf(v)<=600),"Card decoding budget");
        Check(cards.Length==3&&cards.Select(kind).Distinct().Count()==3,"Three distinct scene types");
        var names=new[]{"计算机科学与人工智能","数学","物理学"};
        foreach(string name in names){
            InDialog("放大画面 "+name,(d,press)=>{
                var scene=Find<FrameworkElement>(d).Single(v=>v.GetType()==type);
                Check(d.Title.Contains(name)&&names[(int)kind(scene)]==name&&scene.ActualHeight>200,"Wrong expanded scene");
                Check(widthOf(scene)>=1280,"Preview resolution");
                if(SystemParameters.ClientAreaAnimation){
                    Check(playing(scene),"Preview paused");
                    Check(!cards.Any(playing),"Background cards still running behind the preview");
                }
                press("返回");
            });
        }
        await Idle();
        if(SystemParameters.ClientAreaAnimation){
            Check(cards.All(playing),"Start scene clocks");
            var before=cards.Select(Frame).ToArray();
            await Task.Delay(390);
            for(int i=0;i<cards.Length;i++)
                Check(!Frame(cards[i]).SequenceEqual(before[i]),"No motion in "+kind(cards[i]));
            window.WindowState=WindowState.Minimized;await Task.Delay(150);
            Check(!cards.Any(playing),"Pause scenes when minimized");
            window.WindowState=WindowState.Normal;await Task.Delay(150);
            Check(cards.All(playing),"Resume after restore");
            double width=window.Width;
            window.Width=800;await Idle();await Task.Delay(150);
            var scroll=(ScrollViewer)Field("scroller");
            scroll.ScrollToBottom();await Idle();await Task.Delay(150);
            Check(!playing(cards[0])&&playing(cards[2]),"Pause off-screen scenes while scrolling");
            scroll.ScrollToTop();window.Width=width;await Idle();await Task.Delay(150);
            Check(cards.All(playing),"Restore visible scenes after resize");
            Call("ToggleEffects");await Idle();
            Check(!cards.Any(playing),"Release previous clocks");
        }
        var reduced=scenes();
        Check(reduced.Length==3&&!reduced.Any(playing),"Reduced motion");
        var still=reduced.Select(Frame).ToArray();
        await Task.Delay(220);
        for(int i=0;i<reduced.Length;i++)
            Check(Frame(reduced[i]).SequenceEqual(still[i])&&still[i].Any(p=>p>0),"Static scene");
        if(SystemParameters.ClientAreaAnimation){Call("ToggleEffects");await Idle();}
        cards=scenes();Click("打开学习模块");await Idle();
        Check(!cards.Any(playing)&&kind(scenes().Single())==CurriculumKind.Computing,"Subject banner and card cleanup");
        Call("GoBack");await Idle();
        Console.WriteLine("PASS subject art, enlarged views, rendered frames, motion preference and scene lifetime.");
    }
    // Exercise the real presenter and render queue without taking control of
    // the desktop cursor. Test bounded work and final positions, not FPS.
    static async Task Pan(ScrollViewer view,double x,double y){
        var type=view.GetType();
        var limit=type.GetMethod("Destination",Flags);
        var point=(Point)limit.Invoke(null,new object[]{new Point(30,40),new Vector(85,-1e6),view.ScrollableWidth,view.ScrollableHeight});
        Check(point.X==0&&point.Y==view.ScrollableHeight,"Pan bounds");
        var queue=type.GetMethod("QueuePan",Flags);
        for(int i=0;i<=100;i++)queue.Invoke(view,new object[]{new Point(x*i/100,y*i/100)});
        for(int i=0;i<60;i++){
            await Task.Delay(15);window.UpdateLayout();
            if(Math.Abs(view.HorizontalOffset-x)<1&&Math.Abs(view.VerticalOffset-y)<1)return;
        }
        throw new Exception("Lost last pan sample "+view.HorizontalOffset+","+view.VerticalOffset+" expected "+x+","+y);
    }
    static async Task CheckGraphPanning(){
        Click("打开学习模块");Call("Navigate","路线图");await Idle();
        var main=(ScrollViewer)Field("currentRoute");
        var area=Find<Button>(main.Content as DependencyObject).First();
        area.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
        await Idle();Check(!(bool)Field("routeOverview"),"Open route layer from a card");
        Call("GoBack");await Idle();
        Body<ComboBox>().Single(b=>b.Items.Cast<object>().Any(i=>i.ToString().Contains("全部知识点"))).SelectedIndex=1;
        await Idle();
        var viewer=(ScrollViewer)Field("currentRoute");
        var canvas=(Canvas)viewer.Content;
        var model=(Model)window.GetType().GetProperty("M",Flags).GetValue(window,null);
        Func<Button[]> cards=()=>Find<Button>(canvas).Where(b=>b.Visibility==Visibility.Visible).ToArray();
        var first=cards();double initial=viewer.ActualHeight;
        Check(first.Length>0&&first.Length<model.Topics.Count,"Only visible route slots should be materialized");
        string entry=AutomationProperties.GetName(first.First());
        int changes=0;
        viewer.ScrollChanged+=(s,e)=>{if(e.HorizontalChange!=0||e.VerticalChange!=0)changes++;};
        await Pan(viewer,0,viewer.ScrollableHeight);
        Check(changes==1,"Pan samples were not coalesced");
        var last=cards();
        Check(last.Length>0&&last.Any(first.Contains)&&last.All(b=>Canvas.GetTop(b)+180>viewer.VerticalOffset),
            "Recycle cards at the last row");
        var row=last.First(b=>Canvas.GetTop(b)>=viewer.VerticalOffset);
        string name=AutomationProperties.GetName(row);
        Check(Find<TextBlock>(row).First().Text==name,"Stale label on a recycled card");
        InDialog(name,(d,press)=>{
            Check(Find<TextBlock>(d).Any(t=>t.Text==name),"Recycled card opened a stale topic");
            press("关闭");
        });
        await Pan(viewer,viewer.ScrollableWidth*.45,viewer.ScrollableHeight*.4);
        double left=viewer.HorizontalOffset,top=viewer.VerticalOffset;
        Click("思维导图");await Idle();
        var map=(ScrollViewer)Field("currentMap");
        Click("放大");Click("放大");await Idle();
        Check(map.ScrollableWidth>0&&map.ScrollableHeight>0,"Mind map zoom");
        await Pan(map,map.ScrollableWidth*.55,map.ScrollableHeight*.5);
        Click("适应窗口");await Idle();
        Check(map.ScrollableWidth<1&&map.ScrollableHeight<1,"Fit after panning");
        Call("GoBack");await Idle();viewer=(ScrollViewer)Field("currentRoute");canvas=(Canvas)viewer.Content;
        Check(Math.Abs(viewer.HorizontalOffset-left)<1&&Math.Abs(viewer.VerticalOffset-top)<1,"Restore both route offsets");
        await Pan(viewer,0,0);await Task.Delay(200);await Idle();
        Check(cards().Any(b=>AutomationProperties.GetName(b)==entry)&&
              !(bool)viewer.GetType().GetProperty("Moving",Flags).GetValue(viewer,null),"Recover after a pan");
        double height=window.Height;
        window.Height=height+96;await Idle();
        Check(viewer.ActualHeight>initial+50,"Fit route after resizing");
        window.Height=height;await Idle();
        Call("Navigate","模板库");await Idle();
        Console.WriteLine("PASS virtual route cards, click targets, 101 coalesced samples, two-axis scrolling, mind map fit, back and resize.");
    }
    static async Task CheckAssessment(){
        Click("打开学习模块");Call("Navigate","能力评估");await Idle();
        var model=(Model)window.GetType().GetProperty("M",Flags).GetValue(window,null);
        Check(Body<TextBlock>().Any(b=>b.Text=="暂无自测")&&Body<TextBlock>().Any(b=>b.Text=="自测计分覆盖"),
            "Untested scores must not appear precise");
        InDialog("查看计分明细",(d,press)=>{
            var filter=Find<ComboBox>(d).Single();
            var list=Find<ListBox>(d).Single();
            Check(list.Items.Count==model.Topics.Count,"All topics available in the breakdown");
            filter.SelectedIndex=3;d.UpdateLayout();
            Check(list.Items.Count==0&&!Find<Button>(d).Single(b=>AutomationProperties.GetName(b)=="查看知识点").IsEnabled,
                "No artificial self-tests from cross-subject evidence");
            filter.SelectedIndex=0;
            Find<TextBox>(d).Single().Text="分布式系统";d.UpdateLayout();
            Check(list.Items.Count>0&&list.Items.Count<model.Topics.Count,"Search assessment details");
            press("取消");
        });
        InDialog("查看维度明细",(d,press)=>{
            var rows=Find<ListBox>(d).Single().Items.Cast<Topic>().ToList();
            Check(rows.Count>0&&rows.Select(t=>t.Area).Distinct().Count()==1,"Dimension breakdown isolated");
            press("取消");
        });
        Func<List<AbilityAxis>> currentAxes=()=>{
            var views=Body<FrameworkElement>().Where(v=>v.GetType().Name=="RadarView").ToList();
            Check(views.Count==2,"Expected one overview and one branch chart");
            var view=views.Last();
            var chart=view.GetType().GetField("chart",Flags).GetValue(view);
            return (List<AbilityAxis>)chart.GetType().GetField("Axes",Flags).GetValue(chart);
        };
        Check(!Body<TextBlock>().Any(t=>t.Text.Contains("波动范围")),"Removed score range");
        Click("直接查看 · 软件与信息系统 · Android 开发");await Idle();
        Check(currentAxes().Count==8&&(string)Field("selectedArea")=="软件与信息系统","Third-level shortcut from a different area");
        Click("直接查看 · 人工智能 · 基础模型与评测");await Idle();
        Check(currentAxes().Count==2&&(string)Field("selectedArea")=="人工智能","Third-level shortcut across parents");
        Click("软件与信息系统");await Idle();
        Check(currentAxes().Count==5&&currentAxes().Sum(a=>a.Leaves().Count())==16,"Compact software chart");
        Click("展开分组 · Android 开发");await Idle();
        Check(currentAxes().Count==8&&currentAxes().All(a=>!a.IsGroup),"Android eight axes");
        Click("查看知识树 · 组件与生命周期");await Idle();
        Check((string)Field("mapBranch")=="组件与生命周期","Leaf mapping");
        Call("GoBack");await Idle();
        Check(currentAxes().Count==8,"Return to open chart group");
        Click("← 返回上一级");await Idle();
        Click("展开分组 · 语言与编译");await Idle();
        Check(currentAxes().Count==2,"Two-branch group");
        Call("GoBack");await Idle();
        Check(currentAxes().Count==5,"Global back should go up a level");
        Click("展开分组 · Android 开发");await Idle();
        Click("人工智能");await Idle();
        Check(currentAxes().Count==7&&!Body<Button>().Any(b=>AutomationProperties.GetName(b)=="← 返回上一级"),"Switch dimension clears group");

        var data=new Library();
        data.Practices.Add(new Practice{Utc=DateTime.UtcNow,TopicId="ml",Mode=1,Correct=8,Total=10});
        var simulated=new Model(data);
        var export=typeof(Model).Assembly.GetType("Orbit.Charts",true).GetMethod("Assessment",Flags);
        foreach(string area in new string[]{null,simulated.Index["ml"].Area,simulated.Index["appdev"].Area}){
            var plot=export.Invoke(null,new object[]{simulated,area});
            var svg=plot.GetType().GetField("Svg",Flags).GetValue(plot).ToString();
            Check(!svg.Contains("波动范围")&&svg.Contains("计分覆盖")&&svg.Contains("多教材增益")&&svg.Contains("先修折减"),
                "Missing assessment diagnostics in SVG");
            var xml=new System.Xml.XmlDocument();xml.LoadXml(svg);
            var polygons=xml.GetElementsByTagName("polygon").Cast<System.Xml.XmlElement>().ToList();
            Check(polygons.Count>0&&polygons.All(p=>p.GetAttribute("points").Split(' ').Length<=8),"Crowded SVG polygon");
            var labels=xml.GetElementsByTagName("text").Cast<System.Xml.XmlElement>().Select(x=>x.InnerText).ToList();
            Check(simulated.AbilityAxes(area).SelectMany(a=>a.Leaves()).All(a=>labels.Contains(a.Name)),"Missing branch in SVG export");
            if(area==simulated.Index["appdev"].Area)
                Check(polygons.Count>=15&&labels.Contains("Android 开发")&&labels.Contains("界面与 Jetpack Compose"),"Export all subcharts");
        }
        Call("GoBack");await Idle();Call("GoBack");await Idle();
        Console.WriteLine("PASS assessment overview, branch drill-down, map return, dimension switch, empty samples, filters and complete eight-axis SVG exports.");
    }
    static async Task CheckProbabilityDirectory(){
        Click("打开数学模块");Call("Navigate","未学习");await Idle();
        var model=(Model)window.GetType().GetProperty("M",Flags).GetValue(window,null);
        var root=model.Index["m_probstat"];
        var guides=ReadingList.GuidesFor(model,root);
        var advisor=typeof(Model).Assembly.GetType("Orbit.BookAdvisor").GetMethod("Suggest",Flags);
        foreach(string key in new[]{"概率与统计","概率统计","概率论与数理统计","PROBABILITY AND STATISTICS","Probability & Statistics"}){
            Body<TextBox>().Single().Text=key;await Idle();
            var topics=(IEnumerable<Topic>)advisor.Invoke(null,new object[]{model,key});
            Check(topics.Single()==root&&Button("查看方向").IsEnabled,"Find probability by "+key);
        }
        InDialog("概率与统计  ↗",(d,press)=>{
            Func<int> count=()=>Find<Button>(d).Count(b=>AutomationProperties.GetName(b)=="教材详情");
            Check(count()==guides.Count,"Every probability guide is visible");
            var sections=Find<ComboBox>(d).Single();
            Check(sections.Items.Count==8,"Seven section filters and all");
            for(int i=1;i<sections.Items.Count;i++){
                sections.SelectedIndex=i;d.UpdateLayout();
                var branch=model.Subtopics(root).Where(t=>t.Branch==(string)sections.SelectedItem).ToList();
                Check(branch.Count==6&&count()==guides.Count(b=>branch.Any(t=>b.TopicIds.Contains(t.Id))),"Book filter for "+sections.SelectedItem);
            }
            press("查看全部 24 本教材  ↓");
            Check(count()==guides.Count,"Restore full reading list");
            press("关闭");
        });
        InDialog("教材库",(d,press)=>{
            var input=Find<TextBox>(d).First();
            foreach(string term in new[]{"概率与统计","Probability & Statistics","概率论与数理统计"}){
                input.Text=term;d.UpdateLayout();
                Check(Find<TextBlock>(d).Any(t=>t.Text.StartsWith("24 本")),"Catalog count for "+term);
                Check(Find<TextBlock>(d).Any(t=>t.Text==guides.First().Title),"Show the primer on the first page");
            }
            press("关闭");
        });
        Call("GoBack");await Idle();Call("GoBack");await Idle();
        Console.WriteLine("PASS Chinese and English probability lookup, section filters and catalog agreement.");
    }
    static async Task CheckAndroidDirectory(){
        Click("打开学习模块");Call("Navigate","未学习");await Idle();
        var model=(Model)window.GetType().GetProperty("M",Flags).GetValue(window,null);
        var root=model.Index["appdev"];
        var guides=ReadingList.GuidesFor(model,root);
        var advisor=typeof(Model).Assembly.GetType("Orbit.BookAdvisor").GetMethod("Suggest",Flags);
        foreach(string key in new[]{"移动应用开发","安卓开发","Android","ANDROID APP DEVELOPMENT","Mobile Application Development"}){
            Body<TextBox>().Single().Text=key;await Idle();
            var topics=(IEnumerable<Topic>)advisor.Invoke(null,new object[]{model,key});
            Check(topics.Single()==root&&Button("查看方向").IsEnabled,"Find Android by "+key);
        }
        InDialog("按方向学习",(d,press)=>{
            var input=Find<TextBox>(d).First();
            input.Text="Android";d.UpdateLayout();
            Check(Find<TextBlock>(d).Any(t=>t.Text=="移动应用开发")&&!Find<TextBlock>(d).Any(t=>t.Text=="分布式系统"),"No unrelated parent on Android search");
            input.Text="RPC";d.UpdateLayout();
            Check(Find<TextBlock>(d).Any(t=>t.Text=="移动应用开发")&&Find<TextBlock>(d).Any(t=>t.Text=="分布式系统"),"RPC appears in both directions");
            press("关闭");
        });
        InDialog("移动应用开发  ↗",(d,press)=>{
            Func<int> count=()=>Find<Button>(d).Count(b=>AutomationProperties.GetName(b)=="教材详情");
            Check(count()==guides.Count,"Every Android guide is visible");
            var sections=Find<ComboBox>(d).Single();
            Check(sections.Items.Count==8,"Seven section filters and all");
            for(int i=1;i<sections.Items.Count;i++){
                sections.SelectedIndex=i;d.UpdateLayout();
                var branch=model.Subtopics(root).Where(t=>t.Branch==(string)sections.SelectedItem||t.Id=="d_rpc"&&(string)sections.SelectedItem=="联网与离线同步").ToList();
                Check(branch.Count==4&&count()==guides.Count(b=>branch.Any(t=>b.TopicIds.Contains(t.Id))),"Book filter for "+sections.SelectedItem);
            }
            Check(Find<TextBlock>(d).Any(b=>b.Text.Contains("共享进度")),"Explain the shared knowledge point");
            press("查看全部 12 本教材  ↓");
            Check(count()==guides.Count,"Restore full reading list");
            press("关闭");
        });
        InDialog("教材库",(d,press)=>{
            var input=Find<TextBox>(d).First();
            foreach(string term in new[]{"移动应用开发","Mobile Application Development","Android"}){
                input.Text=term;d.UpdateLayout();
                Check(Find<TextBlock>(d).Any(t=>t.Text.StartsWith("12 本")),"Catalog count for "+term);
                Check(Find<TextBlock>(d).Any(t=>t.Text==guides.First().Title),"Show the primer on the first page");
            }
            press("关闭");
        });
        Call("GoBack");await Idle();Call("GoBack");await Idle();
        Console.WriteLine("PASS Chinese and English Android lookup, section filters and catalog agreement.");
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
        bool offered=false;
        var offer=window.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>{
            var dialog=Application.Current.Windows.OfType<Window>().First(w=>w.Owner==window&&w.IsVisible);
            dialog.UpdateLayout();
            var controls=Find<Button>(dialog).ToList();
            offered=controls.Any(b=>AutomationProperties.GetName(b)=="自定义书籍")&&controls.Any(b=>AutomationProperties.GetName(b)=="加入书单");
            controls.First(b=>AutomationProperties.GetName(b)=="仅设目标").RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
        }));
        Click("设为下一步");
        Check(offer.Status==DispatcherOperationStatus.Completed&&offered,"Recommendation should offer recommended and custom books");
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
    static void InDialog(string trigger,Action<Window,Action<string>> edit){
        Exception failure=null;
        var task=window.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>{
            Window dialog=null;
            try{
                dialog=Application.Current.Windows.OfType<Window>().Single(w=>w.Owner==window&&w.IsVisible);
                dialog.Opacity=0;dialog.UpdateLayout();
                edit(dialog,label=>{
                    dialog.UpdateLayout();
                    Find<Button>(dialog).First(b=>b.IsEnabled&&AutomationProperties.GetName(b)==label)
                        .RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    dialog.UpdateLayout();
                });
                if(dialog.IsVisible&&((UIElement)dialog.Content).IsEnabled)throw new Exception("Dialog did not submit");
            }catch(Exception problem){
                failure=problem;
                if(dialog!=null)dialog.Close();
            }
        }));
        Click(trigger);
        Check(task.Status==DispatcherOperationStatus.Completed,"Missing dialog "+trigger);
        if(failure!=null)throw new Exception(trigger,failure);
    }
    static async Task CheckBookTiming(string file){
        var now=DateTime.UtcNow;
        var sample=new Entry{Title="阅读时间示例",Total=180,Page=60,State=1};
        sample.History.Add(new ProgressUpdate{State=1,Total=180,Page=20,Unit="页",Utc=now.AddHours(-4)});
        sample.History.Add(new ProgressUpdate{State=1,Total=180,Page=60,Unit="页",Utc=now});
        Action<Library> add=l=>l.Entries.Add(sample);
        Check(await (Task<bool>)Call("CommitAsync",add,"saved",null),"Book with existing page logs");
        Call("Navigate","正在学习");await Idle();
        Body<TextBox>().Single().Text=sample.Title;await Idle();
        var expected=ReadingEstimate.For(sample,now);
        Check(Body<TextBlock>().Any(t=>t.Text=="预计还需 0 天 12 小时")&&Body<TextBlock>().Any(t=>t.Text==expected.Timing),"Single book forecast");
        InDialog("更新进度",(d,press)=>{
            var at=Find<TextBox>(d).Single();
            at.Text="180";
            Check(Find<TextBlock>(d).Any(t=>t.Text.Contains("剩余 0 天 0 小时")),"Completion preview");
            at.Text="40";
            Check(Find<TextBlock>(d).Any(t=>t.Text.Contains("暂无估算")),"Rollback preview");
            at.Text="181";
            Check(!Find<TextBlock>(d).Any(t=>t.Text.Contains("预计")),"Out of range value retains a prediction");
            press("取消");
        });
        var restored=Repository.Load(file).Entries.Single(e=>e.Id==sample.Id);
        Check(restored.Page==60&&restored.History.Count==2&&ReadingEstimate.For(restored,now).Summary==expected.Summary,
            "Reading forecasts are recomputed after reload, and cancelled edits leave no trace");
        InDialog("更新历史",(d,press)=>{
            Check(Find<TextBlock>(d).Any(t=>t.Text.Contains("平均 10 页/小时"))&&
                Find<TextBlock>(d).Any(t=>t.Text.Contains("休息")),"History explains elapsed pace");
            press("关闭");
        });
        var export=typeof(Model).Assembly.GetType("Orbit.Charts",true).GetMethod("Books",Flags);
        var m=new Model(Repository.Load(file));
        var plot=export.Invoke(null,new object[]{m,m.Data.Entries,1});
        var svg=plot.GetType().GetField("Svg",Flags).GetValue(plot).ToString();
        Check(svg.Contains(expected.Duration)&&svg.Contains(expected.Timing),"Export includes duration and local finish hour");
        Body<TextBox>().Single().Clear();await Idle();
        Console.WriteLine("PASS book forecast on shelf, preview, cancel, history, XML round trip and SVG.");
    }
    static async Task CheckReadingPlan(string file){
        Call("Navigate","未学习");await Idle();
        var profile=(Model)window.GetType().GetProperty("M",Flags).GetValue(window,null);
        var target=profile.Planner.Board().First(d=>d.Target.Id!=profile.Planner.FocusId).Target;
        InDialog("设为下一步",(dialog,press)=>{
            press("加入书单");press("自定义书籍");
            var boxes=Find<TextBox>(dialog).ToList();
            boxes.First(b=>AutomationProperties.GetName(b)=="自定义书名").Text="自选读本";
            var totals=boxes.Where(b=>AutomationProperties.GetName(b).StartsWith("总页数 ")).ToList();
            Check(totals.Count==2,"One page count per book");
            totals[0].Text="300";totals[1].Text="100";press("保存书单");
        });
        await Idle();
        var saved=Repository.Load(file);
        Check(saved.FocusTopicId==target.Id&&saved.Entries.Single(e=>e.IsReadingPlan).Total==400,"Atomic goal and book selection");
        Click("开始学习");
        for(int n=0;n<500&&(bool)Field("writing");n++)await Task.Delay(10);
        Call("Navigate","正在学习");await Idle();
        Body<TextBox>().Single().Text="自选读本";await Idle();
        Check(Body<Button>().Count(b=>AutomationProperties.GetName(b)=="更新进度")==2,"Find all plan books by nested name");
        InDialog("更新进度",(dialog,press)=>{
            var input=Find<TextBox>(dialog).ToList();
            input[0].Text="150";input[1].Text="100";
            Check(Find<TextBlock>(dialog).Any(t=>t.Text.Contains("0 天 1 小时")),"Plan forecast preview");
            var topic=Find<CheckBox>(dialog).First();
            Check(topic.IsChecked==true,"Chapter preview");
            topic.IsChecked=false;topic.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
            press("保存进度");
        });
        await Idle();
        var updated=new Model(Repository.Load(file));
        var plan=updated.Data.Entries.Single(e=>e.IsReadingPlan);
        var first=updated.Data.Entries.Single(e=>e.Id==plan.BookIds.First());
        Check(plan.Page==150&&plan.Total==400&&first.Schedule.Ends.Single().Page==100&&!first.TopicDone(first.Topics.First()),"Persist override and recompute total");
        var remaining=ReadingEstimate.For(first,DateTime.UtcNow);
        Check(remaining.Hours==1&&Body<TextBlock>().Any(t=>t.Text==remaining.Duration)&&
            Body<TextBlock>().Any(t=>t.Text=="暂无估算"),"Separate estimates for started books in one plan");
        Console.WriteLine("PASS recommendations, multi-book selection, shelf totals, search, endpoint preview and manual correction.");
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
    static async Task CheckDesktopSession(){
        // The real listener, icon and native menu, with a private signal. No
        // access to a running user's single-instance lock or study records.
        var type=typeof(Model).Assembly.GetType("Orbit.DesktopSession");
        using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset))
        using(var session=(IDisposable)Activator.CreateInstance(type,Flags,null,new object[]{window,signal},null)){
            var tray=(Forms.NotifyIcon)type.GetField("tray",Flags).GetValue(session);
            Check(tray.Visible&&tray.Icon!=null,"Tray icon");
            var commands=tray.ContextMenu.MenuItems.Cast<Forms.MenuItem>().ToDictionary(item=>item.Text);
            var minimize=commands["最小化到托盘"];var open=commands["打开 OrbitAtlas"];var exit=commands["完全退出"];
            Action doubleClick=()=>typeof(Forms.NotifyIcon).GetMethod("OnMouseDoubleClick",Flags)
                .Invoke(tray,new object[]{new Forms.MouseEventArgs(Forms.MouseButtons.Left,2,0,0,0)});
            Func<Task> relaunch=async ()=>{
                signal.Set();
                for(int i=0;i<200&&(!window.IsVisible||window.WindowState==WindowState.Minimized);i++)await Task.Delay(10);
                await Idle();
            };
            var original=Field("subject");
            foreach(var state in new[]{WindowState.Normal,WindowState.Maximized}){
                window.WindowState=state;await Idle();
                window.WindowState=WindowState.Minimized;await Idle();
                await relaunch();
                Check(window.IsVisible&&window.WindowState==state,"Restore taskbar "+state);
                minimize.PerformClick();await Idle();
                Check(!window.IsVisible&&tray.Visible,"Hide to tray");
                doubleClick();await Idle();
                Check(window.IsVisible&&window.WindowState==state,"Restore tray double-click "+state);
                minimize.PerformClick();await relaunch();
                Check(window.IsVisible&&window.WindowState==state,"Restore tray by relaunch "+state);
            }
            window.WindowState=WindowState.Normal;await Idle();
            Check(ReferenceEquals(original,Field("subject")),"Keep open subject");
            var input=new TextBox{Text="未保存的阅读笔记"};
            var dialog=new Window{Owner=window,Content=input,ShowActivated=false,ShowInTaskbar=false,Opacity=0};
            bool returned=false;
            var check=window.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>{
                minimize.PerformClick();
                bool hidden=!window.IsVisible;
                open.PerformClick();
                returned=hidden&&window.IsVisible&&dialog.IsVisible&&input.Text=="未保存的阅读笔记";
                dialog.Close();
            }));
            dialog.ShowDialog();
            Check(check.Status==DispatcherOperationStatus.Completed&&returned,"Restore owned editor and preserve unsaved changes");
            using(var gate=new ManualResetEventSlim()){
                var writing=(Task<bool>)Call("WriteLocalAsync",window,(Action)(()=>gate.Wait(5000)),(Action<string>)(reason=>{throw new Exception(reason);}));
                try{
                    exit.PerformClick();
                    Check(window.IsVisible&&tray.Visible,"Tray exit must respect save guard");
                }finally{gate.Set();}
                Check(await writing,"Save after tray exit request");
            }
            minimize.PerformClick();exit.PerformClick();
            Check(!tray.Visible&&!Application.Current.Windows.Cast<Window>().Contains(window),"Close from tray and release the icon");
            Console.WriteLine("PASS taskbar and tray restore, double-click, normal/maximized state, modal, write guard and full exit.");
        }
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
            EventManager.RegisterClassHandler(typeof(Window),FrameworkElement.LoadedEvent,new RoutedEventHandler((s,e)=>{
                var dialog=(Window)s;dialog.Opacity=0;dialog.ShowInTaskbar=false;
            }));
            window=(Window)Activator.CreateInstance(assembly.GetType("Orbit.MainWindow"),Flags,null,new object[]{folder,false},null);
            window.Opacity=0;window.ShowActivated=false;window.ShowInTaskbar=false;
            app.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(async ()=>{
                try{await CheckSubjectScenes();await CheckGraphPanning();await CheckAssessment();await CheckProbabilityDirectory();await CheckAndroidDirectory();await CheckPlanRecommendations();await CheckPages();await CheckSaves(file);await CheckBookTiming(file);await CheckReadingPlan(file);await CheckDesktopSession();app.Shutdown(0);}
                catch(Exception error){Console.Error.WriteLine(error);app.Shutdown(1);}
            }));
            return app.Run(window);
        }finally{
            foreach(var name in new[]{"display.settings","library.xml","library.xml.bak","mathematics.xml","physics.xml","cross-subject.xml","cross-subject.xml.bak"})
                File.Delete(Path.Combine(folder,name));
            if(Directory.Exists(folder))Directory.Delete(folder,false);
        }
    }
}
