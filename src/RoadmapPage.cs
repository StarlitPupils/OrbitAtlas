using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Orbit {
internal partial class MainWindow {
    int roadTab=2;
    bool normalizedRecommendations;
    Action mapBack;
    ScrollViewer currentMap,currentRoute;
    string routeArea;
    int routeLayer=-1;
    bool routeSupport=true, routeOverview=true,routeAllLinks;
    string mapArea,mapBranch;
    double mapZoom=1;
    bool mapFitAll;

    void Roadmap(){
        Heading("专业路线图","探索知识之间的联系，选择下一步学习方向。",U.Button("添加知识点",NewTopic,true,"\uE710"));
        var tabs=U.Wrap(Switch("完整路线",roadTab==2,()=>ShowRoadTab(2)),Switch("思维导图",roadTab==0,()=>ShowRoadTab(0)),
            Switch("下一步推荐",roadTab==1,()=>ShowRoadTab(1)));
        body.Children.Add(U.Margin(tabs,0,0,0,16));
        if(M.Topics.Count==0&&roadTab!=0){
            body.Children.Add(Empty("\uE8D4","这个学科还没有知识点","先在导图中添加知识点和先修关系，系统即可生成学习方向。","添加知识点",NewTopic));return;
        }
        if(roadTab==0)ShowMap();
        else if(roadTab==1)ShowRecommendations();
        else ShowRoute();
    }
    void ShowRoadTab(int tab){
        if(roadTab==tab)return;
        Remember();roadTab=tab;Render();scroller.ScrollToTop();
    }
    void MapTo(string area,string branch,string id){
        if(page=="路线图"&&roadTab==0&&area==mapArea&&branch==mapBranch&&id==selectedTopic&&treeSearch.Length==0)return;
        Remember();mapBack=backStack.Peek();
        mapArea=area;mapBranch=branch;selectedTopic=id;treeSearch="";mapZoom=1;mapFitAll=false;roadTab=0;
        NavigateCore("路线图");
    }
    void FocusTopic(Topic topic){MapTo(topic.Area,topic.Branch,topic.Id);}
    void ShowMap(){
        var scene=MindMap.Around(M,mapArea,mapBranch,selectedTopic);
        var q=U.Input(treeSearch);var results=U.Col();
        body.Children.Add(U.Search(q,"搜索知识点并定位到导图"));body.Children.Add(results);
        Action find=()=>{
            treeSearch=q.Text;results.Children.Clear();string key=treeSearch.Trim();if(key.Length==0)return;
            var matched=M.Topics.Where(t=>Match(t,key)).OrderByDescending(t=>ExactTopic(t,key)).ToList();
            results.Children.Add(U.Margin(U.T("匹配 "+matched.Count+" 项"+(matched.Count>24?"，显示前 24 项。可继续细化关键词。":""),12,U.Soft),0,6,0,4));
            var picks=U.Wrap();foreach(var t in matched.Take(24))picks.Children.Add(U.Flat(t.Name,()=>FocusTopic(t),U.Aqua));results.Children.Add(picks);
        };q.TextChanged+=(s,e)=>find();find();
        var bread=U.Wrap(U.Flat("学科全景",()=>MapTo(null,null,null),U.Aqua));
        if(mapArea!=null)bread.Children.Add(U.Flat("›  "+mapArea,()=>MapTo(mapArea,null,null),U.Aqua));
        if(mapBranch!=null)bread.Children.Add(U.Flat("›  "+mapBranch,()=>MapTo(mapArea,mapBranch,null),U.Aqua));
        var group=M.Groups.FirstOrDefault(g=>g.Area==mapArea&&(g.Name==mapBranch||
            g.Root!=null&&(g.Root.Branch==mapBranch||mapBranch==null&&g.Name==mapArea)));
        if(group!=null)bread.Children.Add(U.Margin(U.Flat("查看方向",()=>GroupDialog(group),U.Mint),12,0,0,0));
        body.Children.Add(U.Margin(bread,0,8,0,6));
        var viewport=GraphViewport(218);currentMap=viewport;
        Action layout;
        var canvas=scene.Draw(n=>MapTo(n.Area,n.Branch,n.Id),out layout);
        var scale=new ScaleTransform();canvas.LayoutTransform=scale;viewport.Content=canvas;
        double oldW=-1,oldH=-1,oldZoom=-1;
        Action resize=()=>{
            double w=viewport.ActualWidth-18,h=viewport.ActualHeight-18;
            if(w<50||h<50||Math.Abs(w-oldW)<1&&Math.Abs(h-oldH)<1&&Math.Abs(oldZoom-mapZoom)<.001)return;
            oldW=w;oldH=h;oldZoom=mapZoom;
            double widthUnit=Math.Min(w/510,Math.Max(.82,Math.Min(1.7,w/990)));
            double heightUnit=h/scene.MinHeight;
            double unit=Math.Min(widthUnit,mapFitAll?heightUnit:Math.Max(.74,heightUnit));
            scene.Arrange(w/unit,h/unit);layout();
            scale.ScaleX=scale.ScaleY=unit*mapZoom;
        };
        viewport.SizeChanged+=(s,e)=>resize();
        var back=U.Button("返回上一步",()=>{
            if(mapBack==null)return;
            var restore=mapBack;
            if(backStack.Count>0&&backStack.Peek()==restore)GoBack();else{Remember();restore();}
        },false,"\uE72B");back.IsEnabled=mapBack!=null;
        var tools=U.Wrap(U.Margin(back,0,0,8,0),U.Flat("缩小",()=>{mapZoom=Math.Max(.6,mapZoom/1.2);resize();}),U.Flat("放大",()=>{mapZoom=Math.Min(3,mapZoom*1.2);resize();}),
            U.Flat("适应窗口",()=>{mapZoom=1;mapFitAll=true;oldZoom=-1;resize();}),U.Flat("导出此图",()=>Export("当前思维导图",()=>scene.Export("知识思维导图",M.Data.Name)),U.Aqua),
            U.Flat("导出全图",()=>Export("完整思维导图",()=>Charts.Tree(M)),U.Aqua));
        var hint=selectedTopic==null?"点击节点查看下一层，放大后可拖动画布。":"实线为必要先修或后续应用，虚线为辅助知识";
        body.Children.Add(U.Card(U.Col(U.Margin(tools,8,3,8,2),U.Margin(U.T(hint,11,U.Muted),12,0,8,4),viewport),4,U.Field));
        if(selectedTopic!=null&&M.Index.ContainsKey(selectedTopic)){
            var t=M.Index[selectedTopic];body.Children.Add(U.Margin(U.Card(TopicDetails(t,null),15),0,10,0,0));
        }else if(M.Topics.Count==0)body.Children.Add(U.Margin(U.T("选择维度后可添加第一个知识点。",13,U.Soft),0,10,0,0));
    }
    GraphViewer GraphViewport(double minimum=185){
        var view=new GraphViewer{Height=280,Background=U.B("#091B25"),HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalContentAlignment=HorizontalAlignment.Stretch};
        Action fit=()=>{
            if(!view.IsVisible||view.ActualWidth<1||!body.IsAncestorOf(view))return;
            double top=view.TranslatePoint(new Point(0,0),body).Y+body.Margin.Top;
            double available=Math.Max(minimum,Math.Floor(scroller.ActualHeight-top-body.Margin.Bottom-7));
            if(Math.Abs(available-view.Height)>1)view.Height=available;
        };
        SizeChangedEventHandler resize=(s,e)=>fit();
        view.Loaded+=(s,e)=>{body.SizeChanged+=resize;scroller.SizeChanged+=resize;fit();};
        view.Unloaded+=(s,e)=>{body.SizeChanged-=resize;scroller.SizeChanged-=resize;};
        return view;
    }
    void ShowRoute(){
        var model=M;var graph=model.Graph;
        var diagram=new RouteDiagram(model,graph,routeArea,routeLayer,routeSupport,routeOverview,routeAllLinks);
        var options=new[]{"学科并行总览","全部知识点"}.Concat(model.Areas).ToArray();
        var scope=U.Select(options,routeArea==null?(routeOverview?0:1):Array.IndexOf(options,routeArea));
        scope.ToolTip="选择并行总览、全部知识点或某个专业维度";
        scope.SelectionChanged+=(s,e)=>{
            Remember();routeOverview=scope.SelectedIndex==0;routeArea=scope.SelectedIndex<2?null:Choice(scope);routeLayer=-1;Render();
        };
        var support=new CheckBox{Content="辅助关联",IsChecked=routeSupport,Foreground=U.B(U.Soft),VerticalAlignment=VerticalAlignment.Center};
        support.Click+=(s,e)=>{routeSupport=support.IsChecked==true;Render();};
        var full=new CheckBox{Content="全部连线",IsChecked=routeAllLinks,Foreground=U.B(U.Soft),VerticalAlignment=VerticalAlignment.Center};
        full.Click+=(s,e)=>{routeAllLinks=full.IsChecked==true;Render();};
        var viewport=GraphViewport();currentRoute=viewport;viewport.Content=diagram.Draw(viewport,n=>{
            if(!diagram.Overview){TopicDialog(n.Topics[0]);return;}
            Remember();routeOverview=false;routeArea=n.Area;routeLayer=n.Layer;Render();scroller.ScrollToTop();
        });
        var controls=U.Wrap(U.Margin(scope,0,0,12,0),U.Margin(support,0,0,12,0),U.Margin(full,0,0,12,0));
        if(!routeOverview)controls.Children.Add(U.Flat("返回学科总览",()=>{Remember();routeOverview=true;routeArea=null;routeLayer=-1;Render();},U.Aqua));
        controls.Children.Add(U.Flat("向左",()=>viewport.ScrollToHorizontalOffset(Math.Max(0,viewport.HorizontalOffset-viewport.ViewportWidth*.8))));
        controls.Children.Add(U.Flat("向右",()=>viewport.ScrollToHorizontalOffset(viewport.HorizontalOffset+viewport.ViewportWidth*.8)));
        controls.Children.Add(U.Flat("导出此图",()=>Export("横向学习路线",()=>diagram.Export(model.Data.Name)),U.Aqua));
        controls.Children.Add(U.Flat("导出知识点全图",()=>Export("完整知识点路线",()=>new RouteDiagram(model,graph,null,-1,true,false,true).Export(model.Data.Name)),U.Aqua));
        string hint=routeOverview?"同列方向可并行。悬停查看关联，点击维度展开该层知识点。":
            routeArea==null?"全部知识点按必要先修深度从左向右排列。":routeArea+(routeLayer<0?"":" · 先修层 "+routeLayer)+"，含直接相连的其他方向。";
        var legend=U.Wrap(U.Margin(U.T("━  必要先修",12,U.Soft),0,0,16,0),U.Margin(U.T("┄  辅助关联",12,"#BAAFDD"),0,0,16,0),
            U.Margin(U.T("━  连续完成",12,U.Mint,true),0,0,16,0),U.T("◇  已学但前序有缺口",12,U.Gold));
        body.Children.Add(U.Card(U.Col(U.Margin(controls,8,5,8,6),U.Margin(U.T("按住左键或中键拖动画布。"+hint,12,U.Soft),10,0,10,5),
            U.Margin(legend,10,0,10,9),viewport),4,U.Field));
    }
    async void ChooseGoal(Topic t,bool withoutBooks=false){
        if(page=="未学习"&&!withoutBooks){PickReadingPlan(t,goal:true);return;}
        if(M.Done(t))return;
        if(page!="路线图"||roadTab!=1)Remember();
        roadTab=1;page="路线图";
        if(await CommitAsync(lib=>lib.FocusTopicId=t.Id,"下一步目标已保存，推荐已重新计算"))scroller.ScrollToTop();
    }
    void ShowRecommendations(){
        var planner=M.Planner;var board=planner.Board();
        ReviewReminder();
        if(board.Count==0){body.Children.Add(Empty("\uE73E","已完成当前知识目录","新增知识点后可以继续规划。"));return;}
        bool normalized=normalizedRecommendations;
        var goal=board.FirstOrDefault(d=>d.Target.Id==planner.FocusId);
        var head=U.Col(U.T(goal==null?"下一步学什么":"我的目标  ·  "+goal.Target.Name,17,U.Ink,true));
        if(goal==null)head.Children.Add(U.Margin(U.T("设定目标后，可比较每个方向的基础值和目标加权值。",12,U.Soft),0,5,0,0));
        else{
            var comparison=(normalized?"归一化百分比":"独立推荐度")+"    "+goal.Percent(normalized,false)+"  →  "+goal.Percent(normalized,true);
            head.Children.Add(U.Margin(U.T(comparison,13,normalized?U.Lilac:U.Mint,true),0,5,0,0));
            head.Children.Add(BookSuggestion(goal.Target));
            string cross=SharingReason(goal.Target);
            if(cross.Length>0)head.Children.Add(U.Margin(U.T(cross+"    ·    在「目标依据」查看来源",12,U.Aqua),0,5,0,0));
            if(!goal.Ready)head.Children.Add(U.Margin(U.T("还缺 "+goal.Missing.Count+" 项先修，建议先学「"+goal.FirstStep.Name+"」。",12,U.Gold),0,4,0,0));
        }
        var buttons=U.Col(U.Button("从全部知识点选择",ChooseAnyGoal,false,"\uE8B3"));
        if(goal!=null){
            var explain=U.Flat("目标依据",()=>Explain(goal),U.Aqua);
            var clear=U.Flat("清除目标",async ()=>await CommitAsync(lib=>lib.FocusTopicId="","已恢复基础推荐"),U.Soft);
            buttons.Children.Add(U.Row(explain,clear));
        }
        body.Children.Add(U.Margin(U.Card(U.End(head,U.Margin(buttons,10,0,0,0)),15,"#102638","#24536B"),0,0,0,13));
        Action<bool> changeMode=value=>{if(value!=normalizedRecommendations){normalizedRecommendations=value;Render();}};
        var modes=U.Wrap(Switch("独立推荐度",!normalized,()=>changeMode(false)),Switch("归一化百分比",normalized,()=>changeMode(true)));
        var commands=U.Wrap(U.Flat("学科权重",EditWeights,U.Aqua),U.Flat("计算依据",()=>Explain(null),U.Aqua),
            U.Flat("导出推荐图",()=>Export("下一步推荐",()=>Charts.Recommendations(M,board,normalized)),U.Aqua));
        body.Children.Add(U.End(modes,commands));
        string hint=normalized?"同组方向的相对优先级，每列合计 100.0%。候选变化时，占比会随之变化。":
            "每项单独按 0–100% 评分，100% 为最推荐。各项无需相加，数值不代表学习成功率。";
        body.Children.Add(U.Margin(U.T(board.Count+" 个方向    ·    "+hint,12,U.Soft),0,6,0,4));
        body.Children.Add(U.Margin(U.T(planner.Rhythm.Title+"    "+planner.Rhythm.Advice,12,U.Aqua),0,0,0,12));
        var tiles=new UniformGrid{Columns=2,Margin=new Thickness(-5,0,-5,0)};
        tiles.SizeChanged+=(s,e)=>tiles.Columns=e.NewSize.Width<850?1:e.NewSize.Width<1400?2:3;
        int rank=0;
        foreach(var d in board){
            var t=d.Target;bool selected=t.Id==planner.FocusId;
            string color=d.Ready?(normalized?U.Lilac:U.Mint):U.Gold;
            var title=U.T(U.Short(t.Name,64),16,U.Ink,true);
            if(t.Name.Length>64)title.ToolTip=t.Name;
            var topLine=U.Wrap(U.Margin(U.Number((++rank).ToString("00"),13,color),0,2,10,0),
                U.Pill(selected?"当前目标":d.Ready?"可以开始":"待补先修",color,normalized&&d.Ready?"#302E49":d.Ready?"#103742":"#392F26"),
                U.Margin(U.T(Difficulty(t.Level),11,U.Muted),9,1,0,0));
            var label=U.Col(topLine,U.Margin(title,0,7,0,3),U.T(t.Area+"  /  "+t.Branch,12,U.Soft));
            double fraction=normalized?d.AfterTenths/1000.0:d.PlanFit/100;
            var dial=Motion.Gauge(fraction,d.Percent(normalized,true),color);
            var pct=U.Col(dial);
            if(goal!=null){
                var baseline=U.T("基础 "+d.Percent(normalized,false),11,U.Soft);
                baseline.HorizontalAlignment=HorizontalAlignment.Center;pct.Children.Add(U.Margin(baseline,0,4,0,0));
            }
            string need=t.Needs.Count==0?"无先修要求，可直接学习。":"必要先修  ·  "+U.Join(t.Needs.Select(id=>M.Index[id].Name+
                (M.Graph.Continuous.Contains(id)?" ✓":M.Done(M.Index[id])?"（前序有缺口）":"")));
            var block=U.Col(U.End(label,U.Margin(pct,8,0,0,0)),U.Margin(U.Line(),0,10,0,9),
                U.T(need,12,d.Ready?U.Soft:U.Gold));
            if(!d.Ready&&d.FirstStep!=null)block.Children.Add(U.Margin(U.T("先学「"+d.FirstStep.Name+"」，尚缺 "+d.Missing.Count+" 项先修。",12,U.Gold,true),0,5,0,0));
            else if(d.Weakest!=null&&d.WeakestCredit<.8)
                block.Children.Add(U.Margin(U.T("建议巩固  ·  "+d.Weakest.Name,12,U.Gold),0,5,0,0));
            if(t.Helpful.Count>0)block.Children.Add(U.Margin(U.T("辅助知识  ·  "+U.Join(t.Helpful.Select(id=>M.Index[id].Name)),12,U.Muted),0,5,0,0));
            var shared=SharingReason(t);
            if(shared.Length>0)block.Children.Add(U.Margin(U.T(shared,12,U.Aqua),0,6,0,0));
            block.Children.Add(BookSuggestion(t));
            var choose=U.Button(selected?"当前目标":"设为下一步",()=>ChooseGoal(t),!selected);choose.IsEnabled=!selected;
            var more=U.Flat("查看各因素与先修路径",()=>Explain(d),U.Aqua);
            more.HorizontalAlignment=HorizontalAlignment.Left;more.Padding=new Thickness(0,5,7,5);
            var links=U.Margin(U.End(more,choose),0,12,0,0);
            var cell=new DockPanel();DockPanel.SetDock(links,Dock.Bottom);cell.Children.Add(links);cell.Children.Add(block);
            tiles.Children.Add(U.Margin(U.Card(cell,15,selected?"#102D3D":U.Surface,selected?"#40ABBF":U.Edge),5,0,5,10));
        }
        body.Children.Add(tiles);
    }
    void ChooseAnyGoal(){
        var d=new FormWindow(this,"选择下一步计划","可选择任一待学知识点。选择高级目标后，将优先推荐其尚缺的先修。",665,700,"采用目标");
        var q=U.Input();var area=U.Select(new[]{"全部维度"}.Concat(M.Areas));
        var choices=new TopicList(270,t=>U.Margin(U.T(t.Name+"    ·    "+Difficulty(t.Level),13,U.Soft),6,6,6,6));
        d.Fields.Children.Add(U.Parts(U.Search(q,"搜索下一步目标"),area,2,1));d.Fields.Children.Add(U.Margin(choices,0,10,0,0));
        var preview=U.Col();d.Fields.Children.Add(preview);
        choices.SelectionChanged+=(s,e)=>{
            preview.Children.Clear();var topic=choices.SelectedItem as Topic;
            if(topic!=null)preview.Children.Add(BookSuggestion(topic,()=>d.DialogResult=false));
        };
        var available=M.Topics.Where(t=>!M.Done(t)).OrderBy(t=>t.Level).ToList();
        var goal=M.Planner.FocusId;
        Action filter=()=>{
            string key=q.Text.Trim();
            var rows=available.Where(t=>Match(t,key)&&(area.SelectedIndex==0||t.Area==Choice(area))).OrderByDescending(t=>ExactTopic(t,key)).ToList();
            choices.ItemsSource=rows;
            choices.SelectedItem=rows.FirstOrDefault(t=>t.Id==goal);
        };
        q.TextChanged+=(s,e)=>filter();area.SelectionChanged+=(s,e)=>filter();filter();
        Topic picked=null;d.Submit=()=>{picked=choices.SelectedItem as Topic;return picked!=null||d.Fail("请选择一个目标知识点。");};
        if(d.ShowDialog()==true&&picked!=null)ChooseGoal(picked);
    }
    void EditWeights(){
        var rhythm=M.Planner.Rhythm;
        var d=new FormWindow(this,"学科权重",subject.DisplayName+"  ·  仅调整本学科的推荐，不改变学习记录或能力评分。",635,653,"保存权重");
        d.Fields.Children.Add(U.Card(U.Col(U.T(rhythm.Advice,13,U.Aqua,true),U.Margin(U.T(rhythm.Timing,12,U.Soft),0,5,0,0)),13));
        var edits=new List<TextBox>();
        d.MinWidth=520;
        var total=U.T("",13,U.Mint,true);d.Extra.Children.Add(total);
        Func<List<int>> values=()=>edits.Select(e=>{int n;return int.TryParse(e.Text,out n)?n:-1;}).ToList();
        Action refresh=()=>{
            var current=values();bool valid=StudyRhythm.Valid(current);
            total.Foreground=U.B(valid?U.Mint:U.Gold);
            total.Text=current.Any(x=>x<0||x>100)?"每项请输入 0–100 的整数。":"合计 "+current.Sum()+"%"+(valid?"":"    ·    请调整到 100%");
            d.Accept.IsEnabled=valid;
        };
        for(int i=0;i<StudyRhythm.Labels.Count;i++){
            var field=U.Input(rhythm.Weights[i].ToString(),3);field.Width=62;field.Padding=new Thickness(3,2,3,2);field.MinHeight=34;field.TextAlignment=TextAlignment.Center;
            System.Windows.Automation.AutomationProperties.SetName(field,StudyRhythm.Labels[i]);
            edits.Add(field);field.TextChanged+=(s,e)=>refresh();
            var line=U.End(U.T(StudyRhythm.Labels[i],13,U.Ink,true),U.Row(U.Margin(U.T("默认 "+rhythm.Defaults[i]+"%",12,U.Muted),0,0,16,0),field,U.Margin(U.T("%",13,U.Soft),7,0,0,0)));
            d.Fields.Children.Add(U.Margin(line,4,8,4,0));
        }
        d.Fields.Children.Add(U.Margin(U.Flat("恢复学科默认值",()=>{
            for(int i=0;i<edits.Count;i++)edits[i].Text=rhythm.Defaults[i].ToString();
        },U.Aqua),4,10,0,5));
        d.Fields.Children.Add(U.T("必要先修仍须满足。保存后重新排列候选并更新两种百分比。",12,U.Muted));refresh();
        d.SubmitAsync=async ()=>{
            var weights=values();
            if(!StudyRhythm.Valid(weights))return d.Fail("权重合计应为 100%。");
            return await CommitAsync(lib=>lib.RecommendationWeights=weights.SequenceEqual(rhythm.Defaults)?new List<int>():weights,"已更新本学科的推荐权重。",d);
        };
        d.ShowDialog();
    }
    void Explain(Direction item){
        var d=new FormWindow(this,"推荐依据",item==null?"独立推荐度与归一化百分比":item.Target.Name,700,725,"关闭");
        d.Fields.Children.Add(U.T("独立推荐度直接显示每项的匹配分，100% 为最高推荐。归一化百分比按 exp(匹配分 ÷ 16) 计算候选权重，再除以本组总权重。用最大余数法保留一位小数，各列合计 100.0%。",13,U.Soft));
        var rhythm=item==null?M.Planner.Rhythm:item.Rhythm;
        d.Fields.Children.Add(U.Margin(U.T(rhythm.Title+"    "+rhythm.Advice,13,U.Aqua,true),0,10,0,0));
        d.Fields.Children.Add(U.Margin(U.T(rhythm.Timing+"只取本学科最近 13 个有进度或自测的日期。以 3 天为参考，按间隔比的平方根调整 "+rhythm.BaseHalfLife+" 天的基准半衰期，调整幅度限制在 0.75–1.5 倍。",12,U.Soft),0,6,0,0));
        var labels=StudyRhythm.Labels;
        string[] info={"无必要先修时取满值。整条先修链去重后按距离加权，占 "+StudyRhythm.Percent(1-rhythm.Weakest)+"。最弱的直接先修占 "+StudyRhythm.Percent(rhythm.Weakest)+"。完成度同时参考学习证据。",
            "依据同维度和相邻知识的难度与掌握证据估计，优先参考同分支。有相关经验时，在加权难度上增加 "+rhythm.Step.ToString("0.##")+" 级。",
            "当前进度占 "+StudyRhythm.Percent(.9-rhythm.Recent)+"，近期进度或自测占 "+StudyRhythm.Percent(rhythm.Recent)+"（"+rhythm.HalfLife+" 天半衰期），已有记录占 10%。",
            "相邻知识占 70%，同分支占 30%。熟悉度综合进度 45% 与评估证据 55%。",
            "距已接触知识的最短距离和去重后的待补先修数量。","按辅助知识的熟悉度计算，无辅助项取 50%。"+(rhythm.BalanceTools?"多项辅助知识取均值的 65% 与最弱项的 35%。":"")+"其他学科的基础按来源进度 45% 与记录估分证据 55% 求平均，按此比例补足剩余空间的一半。",
            "每个未学后续按其余缺口数加 1 的倒数计权，合计 u，折算为 u / (u + 3)。若能支持其他学科的当前目标，最多补足剩余空间的 35%，随先修距离加 1 取倒数衰减，多个目标取最大值。"};
        var values=item==null?null:item.Factors;
        for(int i=0;i<labels.Count;i++){
            int w=rhythm.Weights[i];
            var line=U.End(U.T(labels[i]+"   ·   权重 "+w+"%",13,U.Ink,true),
                U.T(values==null?"":Model.Percent(values[i])+"     +"+(w*values[i]).ToString("0.00")+" 分",12,U.Mint,true));
            var part=U.Col(line);
            if(values!=null)part.Children.Add(U.Margin(U.Bar(values[i],U.Mint,3),0,6,0,4));
            part.Children.Add(U.T(info[i],12,U.Muted));d.Fields.Children.Add(U.Margin(part,0,11,0,0));
        }
        d.Fields.Children.Add(U.Margin(U.T("目标加权后，基础因素占 76%，目标关联度占 24%。缺少必要先修时，乘以 0.48 + 0.27 × 就绪度，最高 56%。有其他学科的关联目标时，候选中会优先保留一项能直接开始的基础。权重是经验设定，用于学习排序，未做成功率校准。",12,U.Soft),0,15,0,8));
        if(item!=null){
            var text="加权合计 "+item.RawFit.ToString("0.0")+" 分"+(M.Planner.FocusId==null?"":"    ·    目标关联 "+Model.Percent(item.Affinity))+
                (item.Ready?"":"    ·    先修系数 "+(.48+.27*item.Readiness).ToString("0.000"));
            d.Fields.Children.Add(U.T(text,12,U.Muted));
            d.Fields.Children.Add(BookSuggestion(item.Target,()=>d.DialogResult=true,true));
            if(!item.Ready){
                d.Fields.Children.Add(U.Margin(U.T("建议先学   "+item.FirstStep.Name,13,U.Gold,true),0,9,0,2));
                d.Fields.Children.Add(BookSuggestion(item.FirstStep,()=>d.DialogResult=true));
            }
            d.Fields.Children.Add(U.Margin(U.T("独立推荐度  "+item.Percent(false,true)+"    ·    归一化百分比  "+item.After,14,U.Aqua,true),0,5,0,6));
            d.Fields.Children.Add(U.T("先修链共 "+item.RequiredCount+" 项"+(item.Ready?"，已就绪。":"，待补 "+item.Missing.Count+" 项。同层可并行。"),13,U.Soft));
            AddSubjectDetails(d.Fields,item.Target,()=>d.DialogResult=true);
            if(!item.Ready){
                var start=U.Flat("从「"+item.FirstStep.Name+"」开始  →",()=>{d.DialogResult=true;FocusTopic(item.FirstStep);},U.Aqua);
                start.HorizontalAlignment=HorizontalAlignment.Left;d.Fields.Children.Add(start);
                foreach(var layer in item.Missing.GroupBy(t=>M.Graph.Depth[t.Id]))
                    d.Fields.Children.Add(U.Margin(U.T((layer.Key==0?"起点":"第 "+layer.Key+" 层")+"    "+U.Join(layer.Select(t=>t.Name)),12,U.Soft),0,4,0,3));
            }
            if(item.Weakest!=null){
                var w=item.Weakest;
                d.Fields.Children.Add(U.Margin(U.End(U.T("最弱直接先修  ·  "+w.Name+"    "+Model.Percent(item.WeakestCredit),12,U.Gold),
                    U.Flat("自测此项",()=>{d.DialogResult=true;LogPractice(w);},U.Aqua)),0,5,0,0));
            }
        }
        d.ShowDialog();
    }
}
}
