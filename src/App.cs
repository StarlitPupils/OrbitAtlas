using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;
using System.Windows.Threading;

namespace Orbit {
internal static class Program {
    internal static void Theme(Application app){
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("theme"))
            app.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Load(stream));
    }
    [STAThread] public static void Main(string[] args){
        if(args.Length>0&&args[0]=="--uninstall"){
            try{Desktop.Uninstall(args);}catch(Exception ex){MessageBox.Show(ex.GetBaseException().Message,"卸载OrbitAtlas");}
            return;
        }
        bool owner;
        using(var mutex=new Mutex(true,ReleaseInfo.DesktopMutex,out owner)){
            if(!owner&&args.Length>=2&&args[0]=="--installed"){Environment.ExitCode=1;return;}
            if(!owner){MessageBox.Show("OrbitAtlas 已在运行，可以从任务栏返回学习工作台。","OrbitAtlas");return;}
            try {
                var app=new Application();Theme(app);
                var main=new MainWindow(Repository.Folder);
                if(args.Length>=2&&args[0]=="--installed")main.Loaded+=(s,e)=>Started(args);
                app.Run(main);
            }
            catch(Exception ex){
                if(args.Length>=2&&args[0]=="--installed"){Environment.ExitCode=1;return;}
                MessageBox.Show("无法打开学习工作台。\n"+ex.GetBaseException().Message+"\n\n数据目录  "+Repository.Folder,"OrbitAtlas",MessageBoxButton.OK,MessageBoxImage.Error);}
        }
    }
    static async void Started(string[] args){
        Guid id;
        if(!Guid.TryParseExact(args[1],"N",out id))return;
        try{using(var signal=EventWaitHandle.OpenExisting(Desktop.EventName(args[1])))signal.Set();}
        catch(WaitHandleCannotBeOpenedException){return;}
        if(args.Length!=3||!Guid.TryParseExact(args[2],"N",out id))return;
        var package=Desktop.TempFile(args[2]);
        for(int i=0;i<12&&File.Exists(package);i++){
            await System.Threading.Tasks.Task.Delay(1000);
            Desktop.TryDelete(package);
        }
    }
}
internal class Profile {
    public string Path;
    public string Key {get{return System.IO.Path.GetFileName(Path);}}
    public Model M;
    public string DisplayName {get{return M.Data.Custom&&(M.Data.Name=="数学"||M.Data.Name=="物理学"||M.Data.Name=="物理")?M.Data.Name+"（自定义）":M.Data.Name;}}
    public string FeedPath,FeedProblem;
    public FrontierSnapshot Bulletin=new FrontierSnapshot(),Pending;
    public List<Topic> Readings=new List<Topic>();
    public bool Fetching;
}
internal partial class MainWindow:Window {
    readonly string dataDir;
    readonly string chartDir;
    readonly List<Profile> profiles=new List<Profile>();
    Profile subject;
    internal Model M {get{return subject.M;}}
    string page="模板库";
    readonly string[] pages={"已学习","未学习","正在学习","路线图","能力评估","知识点"};
    readonly string[] symbols={"\uE8F1","\uE8B7","\uE768","\uE8D4","\uE9F9","\uE82D"};
    Grid sky,shell;StackPanel side,body;Grid top;ScrollViewer scroller;Border note;ColumnDefinition sideWidth;
    DispatcherTimer toastTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(7)};
    bool poolMode;
    string selectedTopic,selectedArea,librarySearch="",libraryCategory="全部分类",libraryOrder="难度从低到高",poolSearch="",poolArea="全部维度",treeSearch="";
    int poolPage,shelfPage,levelFilter;
    public MainWindow(string directory):this(directory,true){}
    internal MainWindow(string directory,bool autoRefresh){
        dataDir=directory;Directory.CreateDirectory(directory);
        string pictures=Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        chartDir=Path.Combine(string.IsNullOrWhiteSpace(pictures)?directory:pictures,"OrbitAtlas图表");
        string primary=Path.Combine(directory,"library.xml"),math=Path.Combine(directory,"mathematics.xml"),physics=Path.Combine(directory,"physics.xml");
        foreach(string path in new[]{primary,math,physics}.Concat(Directory.GetFiles(directory,"subject-*.xml").OrderBy(p=>p))){
            try {
                var library=File.Exists(path)?Repository.Load(path):path==math?Library.Mathematics():path==physics?Library.Physics():new Library();
                if((path==math)!=library.IsMath||(path==physics)!=library.IsPhysics)throw new InvalidDataException("内置学科与数据文件不匹配。");
                profiles.Add(new Profile{Path=path,M=new Model(library)});
            }
            catch(Exception ex){throw new InvalidDataException("读取 "+Path.GetFileName(path)+" 失败。可检查同目录的 .bak 备份。\n"+ex.Message,ex);}
        }
        subject=profiles[0];InitializeFrontier(autoRefresh);InitializeSharing();Title="OrbitAtlas · 科学学习工作台  "+ReleaseInfo.Tag;
        U.SetWindow(this,1240,820,770,525);
        shell=new Grid{Background=U.B(U.Bg)};sideWidth=new ColumnDefinition{Width=new GridLength(203)};
        shell.ColumnDefinitions.Add(sideWidth);shell.ColumnDefinitions.Add(new ColumnDefinition());
        Motion.Effects=ReadEffects();
        sky=new Grid{IsHitTestVisible=false};Grid.SetColumn(sky,1);shell.Children.Add(sky);
        sky.Children.Add(Motion.Sky());
        var left=new DockPanel{Background=new LinearGradientBrush(U.B("#0B1B31").Color,U.B("#071020").Color,90)};
        var footer=U.Col(U.Line(),U.Margin(U.Flat("来源与评分口径",Sources),0,10,0,2),
            U.Flat("打开本地数据目录",()=>OpenPath(dataDir)),U.Flat("设置",()=>Settings(false),U.Ink),
            U.Flat("GitHub 更新  ·  "+ReleaseInfo.Tag,Updates,U.Aqua));
        DockPanel.SetDock(footer,Dock.Bottom);left.Children.Add(U.Margin(footer,15,8,15,17));
        side=new StackPanel();left.Children.Add(new ScrollViewer{Content=side,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        shell.Children.Add(new Border{Child=left,BorderThickness=new Thickness(0,0,1,0),BorderBrush=U.B(U.Edge)});
        var main=new DockPanel();
        top=new Grid{Height=55};var topBorder=new Border{Child=top,Background=U.B("#DE081327"),BorderBrush=U.B(U.Edge),BorderThickness=new Thickness(0,0,0,1),Padding=new Thickness(27,0,27,0)};
        DockPanel.SetDock(topBorder,Dock.Top);main.Children.Add(topBorder);
        body=new StackPanel();scroller=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        main.Children.Add(scroller);Grid.SetColumn(main,1);shell.Children.Add(main);
        note=new Border{Visibility=Visibility.Collapsed,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Bottom,
            Background=U.B("#244248"),BorderBrush=U.B("#709BA2"),BorderThickness=new Thickness(1),Padding=new Thickness(15,8,15,8),CornerRadius=new CornerRadius(7),Margin=new Thickness(16)};
        Grid.SetColumn(note,1);shell.Children.Add(note);toastTimer.Tick+=(s,e)=>{note.Visibility=Visibility.Collapsed;toastTimer.Stop();};
        Content=shell;SizeChanged+=(s,e)=>Resize();PreviewKeyDown+=BackKey;Resize();Render();
    }
    string DisplayPath {get{return Path.Combine(dataDir,"display.settings");}}
    bool ReadEffects(){
        try{return !File.Exists(DisplayPath)||File.ReadAllText(DisplayPath).Trim()!="reduced";}
        catch(IOException){return true;}catch(UnauthorizedAccessException){return true;}
    }
    void ToggleEffects(){
        Motion.Effects=!Motion.Effects;
        sky.Children.Clear();sky.Children.Add(Motion.Sky());Render();
        try{File.WriteAllText(DisplayPath,Motion.Effects?"animated":"reduced");}
        catch(IOException){Toast("已切换本次动效，无法保存显示设置。");}
        catch(UnauthorizedAccessException){Toast("已切换本次动效，无法保存显示设置。");}
    }
    void Resize(){double w=ActualWidth>0?ActualWidth:Width;sideWidth.Width=new GridLength(w<1000?155:203);
        double gap=w<1000?20:32;body.Margin=new Thickness(gap,24,gap,28);}
    void Toast(string message,Action action=null){
        var label=U.T(message,12,U.Ink);note.Child=action==null?(UIElement)label:U.End(label,U.Margin(U.Flat("打开位置",action,U.Mint),12,0,0,0));
        note.Visibility=Visibility.Visible;toastTimer.Stop();toastTimer.Start();
    }
    void OpenPath(string path){
        try{Process.Start(new ProcessStartInfo(path){UseShellExecute=true});}
        catch(Exception ex){MessageBox.Show(this,ex.Message,"无法打开",MessageBoxButton.OK,MessageBoxImage.Information);}
    }
    internal void Navigate(string name){
        if(page!=name)Remember();
        NavigateCore(name);
    }
    void NavigateCore(string name){
        page=name;librarySearch="";libraryCategory="全部分类";levelFilter=0;libraryOrder=name=="已学习"?"按分类":"难度从低到高";
        poolMode=false;poolPage=0;shelfPage=0;poolSearch="";poolArea="全部维度";treeSearch="";
        note.Visibility=Visibility.Collapsed;Render();scroller.ScrollToTop();
    }
    void OpenSubject(Profile p,string tab="正在学习",Topic focus=null){
        Remember();subject=p;mapArea=mapBranch=selectedTopic=selectedArea=null;roadTab=2;normalizedRecommendations=false;mapZoom=1;mapFitAll=false;mapBack=null;routeArea=null;routeLayer=-1;routeOverview=true;routeAllLinks=false;routeSupport=true;ResetCatalog();
        if(focus!=null){mapArea=focus.Area;mapBranch=focus.Branch;selectedTopic=focus.Id;roadTab=0;mapBack=backStack.Peek();}
        NavigateCore(tab);
    }
    // A single save at a time, with the editing surface locked until the
    // durable replace completes. Only the snapshot, never WPF, runs on a worker.
    bool writing;
    async Task<bool> WriteLocalAsync(Window editor,Action save,Action<string> report){
        if(writing)return false;
        var content=(UIElement)editor.Content;
        System.ComponentModel.CancelEventHandler guard=(s,e)=>e.Cancel=true;
        writing=true;
        Closing+=guard;
        if(editor!=this)editor.Closing+=guard;
        content.IsEnabled=false;
        try{
            await Task.Run(save);
            return true;
        }catch(Exception ex){
            report("无法保存本次修改。"+ex.GetBaseException().Message);
            return false;
        }finally{
            content.IsEnabled=true;
            if(editor!=this)editor.Closing-=guard;
            Closing-=guard;writing=false;
            SchedulePendingFrontier();
        }
    }
    async Task<bool> CommitAsync(Action<Library> change,string message,FormWindow editor=null){
        if(writing)return false;
        var target=subject;
        Action<string> report=text=>{if(editor!=null)editor.Fail(text);else Toast(text);};
        Library next;Model candidate;
        try{
            next=target.M.Data.Copy();change(next);target.M.KeepReferencedPapers(next);
            candidate=new Model(next,target.Readings);
        }catch(Exception ex){report("无法保存本次修改。"+ex.Message);return false;}
        if(!await WriteLocalAsync(editor??(Window)this,()=>Repository.Save(next,target.Path),report))return false;
        target.M=candidate;RefreshSharing();Render();Toast(message);return true;
    }
    Button Nav(string text,string glyph,Action go,bool active=false,string count=null){
        string color=active?U.Mint:U.Soft;
        var wrap=new DockPanel();
        if(count!=null){var n=U.Number(count,13,active?U.Mint:U.Muted);DockPanel.SetDock(n,Dock.Right);wrap.Children.Add(n);}
        var icon=U.Margin(U.Icon(glyph,16,color),0,0,11,0);DockPanel.SetDock(icon,Dock.Left);wrap.Children.Add(icon);
        wrap.Children.Add(U.T(text=="计算机科学与人工智能"?"计算机科学\n与人工智能":text,13,color,active));
        var b=U.Button(text,go);b.Content=wrap;b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
        b.Background=active?U.B("#10334B"):Brushes.Transparent;b.BorderBrush=active?U.B("#235B73"):Brushes.Transparent;
        b.Padding=new Thickness(12,10,12,10);return U.Margin(b,0,1,0,1);
    }
    void Render(){
        currentMap=currentRoute=null;refreshFeedLabel=null;side.Children.Clear();body.Children.Clear();top.Children.Clear();
        var brand=U.Row(Motion.Atom(36),U.Margin(U.Col(U.Number("OrbitAtlas",18,U.Ink),U.T("科学学习工作台",10,U.Aqua)),7,0,0,0));
        side.Children.Add(U.Margin(brand,sideWidth.Width.Value<180?8:19,25,4,27));var nav=U.Col();nav.Margin=new Thickness(12,0,12,0);side.Children.Add(nav);
        nav.Children.Add(U.Margin(U.T("工作空间",11,U.Muted,true),12,0,0,7));
        nav.Children.Add(Nav("模板库","\uE80A",()=>Navigate("模板库"),page=="模板库"));
        nav.Children.Add(Nav("跨学科同步","\uE895",()=>Navigate("跨学科同步"),page=="跨学科同步"));
        if(page=="模板库"||page=="跨学科同步"){
            nav.Children.Add(U.Margin(U.T("我的学科",11,U.Muted,true),12,23,0,7));
            foreach(var item in profiles){var capture=item;nav.Children.Add(Nav(item.DisplayName,"\uE81E",()=>OpenSubject(capture)));}
        } else {
            nav.Children.Add(U.Margin(U.T("学科模块",11,U.Muted,true),12,24,0,6));
            for(int i=0;i<pages.Length;i++){string name=pages[i];int state=Array.IndexOf(Model.States,name);
                nav.Children.Add(Nav(name,symbols[i],()=>Navigate(name),page==name,state<0?null:M.Data.Entries.Count(b=>b.State==state).ToString()));}
        }
        var crumbs=U.T(page=="模板库"||page=="跨学科同步"?"个人工作空间    /    "+page:subject.DisplayName+"    /    "+page,12,U.Soft);
        var back=U.Flat("← 返回",GoBack,U.Aqua);back.IsEnabled=backStack.Count>0;back.ToolTip="返回上一视图（Alt + ←）";
        var effects=U.Flat(Motion.Enabled?"动效开":"动效关",ToggleEffects,Motion.Enabled?U.Aqua:U.Muted);
        var lamp=U.Card(new Border{Width=9,Height=9,CornerRadius=new CornerRadius(5),Background=U.B(Motion.Enabled?U.Mint:U.Muted),
            HorizontalAlignment=Motion.Enabled?HorizontalAlignment.Right:HorizontalAlignment.Left},2,Motion.Enabled?"#174354":U.Field,Motion.Enabled?"#347381":U.Edge,8);
        lamp.Width=26;lamp.VerticalAlignment=VerticalAlignment.Center;
        effects.Content=U.Row(U.T("动效",11,U.Soft),U.Margin(lamp,7,0,0,0));
        effects.IsEnabled=SystemParameters.ClientAreaAnimation;
        effects.ToolTip=effects.IsEnabled?"切换星空、原子轨道与图表动效":"已跟随 Windows 关闭动画";
        var indicators=U.Row(effects,U.Margin(U.T("│",11,U.Edge),6,0,12,0),U.T("●",9,U.Mint),U.Margin(U.T("本地存储",11,U.Soft),7,0,0,0));
        top.Children.Add(U.End(U.Margin(crumbs,74,0,5,0),indicators));
        back.HorizontalAlignment=HorizontalAlignment.Left;top.Children.Add(back);
        if(page=="模板库")Templates();
        else if(page=="跨学科同步")SharingPage();
        else if(page=="路线图")Roadmap();
        else if(page=="能力评估")Assessment();
        else if(page=="知识点")CatalogPage();
        else LibraryPage(Array.IndexOf(Model.States,page));
        Motion.Arrive(body);
    }
    void Heading(string title,string intro,FrameworkElement action=null){
        var accent=new Border{Width=3,Height=25,Background=U.B(U.Mint),CornerRadius=new CornerRadius(1.5)};
        var titleBlock=U.Col(U.Row(U.Margin(accent,0,3,11,0),U.T(title,28,U.Ink,true)),U.Margin(U.T(intro,13,U.Soft),0,6,0,0));
        body.Children.Add(U.Margin(action==null?(FrameworkElement)titleBlock:U.End(titleBlock,U.Margin(action,12,0,0,0)),0,0,0,22));
    }
    void Templates(){
        var libraryTitle=U.Col(U.T("选择学科模板",29,U.Ink,true),U.Margin(U.T("书目按学科保存。"+(sharingSettings.Paused?"已暂停跨学科同步。":"关联知识点在本机同步进度与学习证据。"),13,U.Soft),0,7,0,0));
        var atom=Motion.Atom(85);
        atom.Margin=new Thickness(0,-10,12,-8);
        body.Children.Add(U.Margin(U.End(libraryTitle,atom),0,0,0,20));
        var cards=new System.Windows.Controls.Primitives.UniformGrid{Columns=3,Margin=new Thickness(-8,0,-8,0)};
        cards.SizeChanged+=(s,e)=>cards.Columns=e.NewSize.Width<890?1:3;
        foreach(var p in profiles.Where(item=>!item.M.Data.Custom))cards.Children.Add(U.Margin(SubjectCard(p),8,0,8,16));
        body.Children.Add(cards);
        body.Children.Add(U.Margin(U.T("自定义学科",17,U.Ink,true),0,5,0,11));
        foreach(var custom in profiles.Where(p=>p.M.Data.Custom)){var p=custom;body.Children.Add(U.Margin(U.Card(U.End(U.Col(U.T(p.DisplayName,16,U.Ink,true),U.T(p.M.Areas.Length+" 个维度  ·  "+p.M.Topics.Count+" 个知识点",12,U.Soft)),U.Button("进入学科",()=>OpenSubject(p))),15),0,0,0,8));}
        body.Children.Add(U.Card(U.End(U.Col(U.T("空白学科模板",15,U.Ink,true),U.Margin(U.T("自定义能力维度，再添加知识分支和验证任务。",12,U.Soft),0,4,0,0)),U.Button("创建学科",CreateProfile,false,"\uE710")),15));
    }
    FrameworkElement SubjectCard(Profile profile){
        var atlas=profile.M;bool math=atlas.Data.IsMath,physics=atlas.Data.IsPhysics;
        var hero=new Grid{Height=270,ClipToBounds=true};
        hero.SizeChanged+=(s,e)=>hero.Clip=new RectangleGeometry(new Rect(e.NewSize),8,8);
        hero.Background=new LinearGradientBrush(U.B("#09182F").Color,U.B(physics?"#133A4B":math?"#1C2251":"#0D304C").Color,0);
        hero.Children.Add(new StarField(true,physics?435:math?388:1706));
        hero.Children.Add(new AtlasArt{IsHitTestVisible=false,Mathematics=math,Physics=physics});
        Motion.Scan(hero);
        var shade=new System.Windows.Shapes.Rectangle{IsHitTestVisible=false};
        var fade=new LinearGradientBrush();fade.StartPoint=new Point(0,0);fade.EndPoint=new Point(1,0);
        fade.GradientStops.Add(new GradientStop(U.B("#0A1B32").Color,0));fade.GradientStops.Add(new GradientStop(Color.FromArgb(210,10,27,50),.34));fade.GradientStops.Add(new GradientStop(Color.FromArgb(0,10,27,50),.67));
        shade.Fill=fade;hero.Children.Add(shade);
        var enter=U.Button(physics?"打开物理学模块":math?"打开数学模块":"打开学习模块",()=>OpenSubject(profile),true,"\uE76C");enter.HorizontalAlignment=HorizontalAlignment.Left;
        var title=U.T(physics?"物理学":math?"数学":"计算机科学\n与人工智能",28,U.Ink,true);
        var subtitle=U.Number(physics?"PHYSICS":math?"MATHEMATICS":"COMPUTER SCIENCE  /  AI",11,math?U.Lilac:U.Mint);
        var core=atlas.Topics.Where(t=>t.PaperId==null).ToList();
        int branches=core.Select(t=>new{t.Area,t.Branch}).Distinct().Count();
        var summary=new System.Windows.Controls.Primitives.UniformGrid{Columns=3};
        foreach(string value in new[]{atlas.Areas.Length+" 个维度",branches+" 个分支",core.Count+" 个知识点"}){
            var label=U.T(value,12,U.Soft);label.HorizontalAlignment=HorizontalAlignment.Center;summary.Children.Add(label);
        }
        hero.Children.Add(new Border{Child=summary,VerticalAlignment=VerticalAlignment.Bottom,
            Background=U.B("#CA0A1B32"),BorderBrush=U.B("#483C8499"),BorderThickness=new Thickness(0,1,0,0),Padding=new Thickness(0,12,0,12)});
        var titles=U.Col(title);titles.MinHeight=70;
        if(math||physics)titles.Children.Add(U.Margin(U.T(physics?"理论、实验与计算":"纯粹数学与应用数学",14,U.Ink),0,6,0,0));
        var heroContent=U.Col(subtitle,U.Margin(titles,0,10,0,7),U.Margin(enter,0,15,0,0));
        heroContent.VerticalAlignment=VerticalAlignment.Center;heroContent.HorizontalAlignment=HorizontalAlignment.Left;
        heroContent.Margin=new Thickness(18,0,0,42);hero.Children.Add(heroContent);
        var stats=new System.Windows.Controls.Primitives.UniformGrid{Columns=3};string[] names={"已学习","正在学习","未学习"};string[] tones={U.Mint,U.Aqua,U.Gold};
        for(int i=0;i<3;i++){string name=names[i];int state=Array.IndexOf(Model.States,name);
            var b=U.Button(name,()=>OpenSubject(profile,name));b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.Background=U.B(U.Surface);b.BorderBrush=U.B(U.Edge);
            b.Content=U.Col(U.End(U.T(name,13,U.Soft),U.Icon("\uE72A",12,U.Muted)),U.Margin(U.Number(atlas.Data.Entries.Count(x=>x.State==state).ToString("00"),25,tones[i]),0,9,0,0));
            b.Padding=new Thickness(8,11,8,11);stats.Children.Add(U.Margin(b,0,0,i==2?0:10,0));}
        return U.Col(U.Card(hero,0,U.Field,physics?"#2C686C":math?"#494779":"#26617D",9),U.Margin(stats,0,10,0,0));
    }
    void Export(string title,Func<Plot> create){
        try{string folder=chartDir;Directory.CreateDirectory(folder);
            string filename=title+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,4)+".svg";
            create().Save(Path.Combine(folder,filename));Toast("已导出 "+title+"  ·  "+folder,()=>OpenPath(folder));
        }catch(Exception ex){MessageBox.Show(this,"导出失败。\n"+ex.Message,"导出图表",MessageBoxButton.OK,MessageBoxImage.Error);}
    }
}
}
