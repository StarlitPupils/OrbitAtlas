using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Orbit {
internal partial class MainWindow {
    FrameworkElement Stats(params string[][] stats){
        var grid=new UniformGrid{Columns=stats.Length};
        for(int i=0;i<stats.Length;i++){var v=stats[i];var card=U.Card(U.Col(U.T(v[0],12,U.Soft),U.Margin(U.Number(v[1],27,v.Length>2?v[2]:U.Ink),0,4,0,0)),13);
            grid.Children.Add(U.Margin(card,0,0,i==stats.Length-1?0:9,0));}
        return U.Margin(grid,0,0,0,17);
    }
    Button Switch(string title,bool active,Action go){
        var b=U.Button(title,go);b.Content=U.T(title,13,active?U.Mint:U.Soft,active);b.Padding=new Thickness(14,7,14,7);
        b.Background=U.B(active?"#10394C":U.Field);b.BorderBrush=U.B(active?"#387C96":U.Edge);return U.Margin(b,0,0,7,0);
    }
    FrameworkElement Empty(string glyph,string title,string detail,string action=null,Action go=null){
        var children=U.Col(U.Icon(glyph,27,U.Aqua),U.Margin(U.T(title,17,U.Ink,true),0,12,0,6),U.T(detail,13,U.Soft));
        if(action!=null){var b=U.Flat(action+"   →",go,U.Mint);b.HorizontalAlignment=HorizontalAlignment.Left;children.Children.Add(U.Margin(b,-6,12,0,0));}
        return U.Card(children,23,U.Field);
    }
    StackPanel Pager(int count,int pageNo,int size,Action<int> flip){
        int pagesCount=Math.Max(1,(count+size-1)/size);
        var prev=U.Button("上一页",()=>flip(pageNo-1));var next=U.Button("下一页",()=>flip(pageNo+1));
        prev.IsEnabled=pageNo>0;next.IsEnabled=pageNo+1<pagesCount;
        var panel=U.Row(prev,U.Margin(U.Number((pageNo+1)+" / "+pagesCount,13,U.Soft),12,0,12,0),next);
        panel.HorizontalAlignment=HorizontalAlignment.Right;return U.Margin(panel,0,8,0,0);
    }
    bool MatchesRecord(Entry e,string key){
        if(key.Length==0)return true;
        var book=ReadingList.Find(e.TextbookId);
        var text=e.Title+" "+e.Category+" "+e.Plan+" "+e.Note+" "+(book==null?"":book.SearchText);
        return text.IndexOf(key,StringComparison.OrdinalIgnoreCase)>=0||
            e.Topics.Any(id=>M.Index[id].Name.IndexOf(key,StringComparison.OrdinalIgnoreCase)>=0||
                M.Index[id].Scope!=null&&M.Index[id].Scope.Matches(key)||M.Index[id].Parents.Any(g=>g.Matches(key)))||
            e.IsReadingPlan&&M.BooksFor(e).Any(b=>MatchesRecord(b,key));
    }
    void LibraryPage(int state){
        string[] intros={"规划待学内容，按难度和先修条件安排下一步。","更新页码后按阅读节奏估算剩余时间，读完后自动归档。","整理已学书籍和章节，保留页数、总结与掌握证据。"};
        Heading(Model.States[state],intros[state],U.Wrap(state==0?U.Margin(U.Button("新建书单",NewPlan),0,0,7,0):null,U.Margin(U.Button("教材库",()=>BrowseBooks(state),false,"\uE82D"),0,0,7,0),U.Button("添加记录",()=>EditEntry(state),true,"\uE710")));
        var list=M.Shelf(state);
        var recommendations=state==0?U.Col():null;
        if(state==0){
            var jump=U.Flat("跳至下一步推荐  ↓",()=>recommendations.BringIntoView(),U.Aqua);
            var tabs=U.Wrap(Switch("我的计划  "+list.Count,!poolMode,()=>{poolMode=false;Render();}),
                Switch("待学知识点  "+M.Topics.Count(t=>!M.Done(t)&&!M.Active(t)),poolMode,()=>{poolMode=true;Render();}),U.Flat("按方向学习",BrowseGroups,U.Aqua));
            foreach(var group in M.Groups.Where(g=>g.Root!=null)){
                var direction=group;
                tabs.Children.Add(U.Flat(direction.Name+"  ↗",()=>GroupDialog(direction),U.Mint));
            }
            body.Children.Add(U.Margin(U.End(tabs,jump),0,0,0,15));
            if(poolMode){TopicPool();AddPlanRecommendations(recommendations);return;}
            int ready=list.Count(e=>e.Topics.Count>0&&e.Topics.All(id=>M.Index[id].Needs.All(M.Graph.Continuous.Contains)));
            body.Children.Add(Stats(new[]{"待学记录",list.Count.ToString(),U.Gold},new[]{"先修已就绪",ready.ToString(),U.Mint},
                new[]{"已有学习计划",list.Count(e=>e.IsReadingPlan||!string.IsNullOrWhiteSpace(e.Plan)).ToString(),U.Aqua}));
        } else if(state==1) {
            var books=M.ExpandBooks(list).Where(e=>e.Kind=="书籍").ToList();long read=books.Sum(e=>(long)e.Page),total=books.Sum(e=>(long)e.Total);
            body.Children.Add(Stats(new[]{"在学记录",list.Count.ToString(),U.Aqua},new[]{"在读书籍页数",read+" / "+total},new[]{"在读书籍综合进度",Model.Percent(total==0?0:(double)read/total),U.Mint}));
        } else body.Children.Add(Stats(new[]{"已学习记录",list.Count.ToString(),U.Mint},new[]{"书目分类",list.Select(e=>e.Category).Distinct().Count().ToString()},new[]{"关联知识点",M.ExpandBooks(list).Concat(list).SelectMany(M.EffectiveTopics).Distinct().Count().ToString(),U.Aqua}));
        var q=U.Input(librarySearch);var cats=new[]{"全部分类"}.Concat(list.Select(e=>e.Category).Distinct().OrderBy(x=>x)).ToArray();
        var catBox=U.Select(cats,Array.IndexOf(cats,libraryCategory));var levels=U.Select(new[]{"全部难度"}.Concat(Enumerable.Range(1,5).Select(Difficulty)).Concat(new[]{"待评估"}),levelFilter);
        string[] orders=state==1?new[]{"进度从高到低","难度从低到高","按分类","按书名"}:new[]{"难度从低到高","难度从高到低","按分类","按书名"};
        var order=U.Select(orders,Array.IndexOf(orders,libraryOrder));List<Entry> visible=new List<Entry>();
        var filters=U.Wrap(U.Margin(catBox,0,0,6,0),U.Margin(levels,0,0,6,0),order);
        body.Children.Add(U.Margin(U.End(U.Search(q,state==0?"搜索学习方向、书名或计划":"搜索书名、内容或笔记"),U.Margin(filters,8,0,0,0)),0,0,0,12));
        var counter=U.T("",12,U.Muted);
        var export=U.Flat(state==1?"导出进度图  ↗":"导出清单图  ↗",()=>Export(Model.States[state],()=>Charts.Books(M,visible,state)),U.Aqua);
        body.Children.Add(U.Margin(U.End(counter,export),0,0,0,7));var rows=U.Col();body.Children.Add(rows);
        Action renderRows=null;renderRows=()=>{
            librarySearch=q.Text;libraryCategory=Choice(catBox);libraryOrder=Choice(order);levelFilter=levels.SelectedIndex;
            string key=q.Text.Trim();
            IEnumerable<Entry> matches=list.Where(b=>(catBox.SelectedIndex==0||b.Category==libraryCategory)
                &&(levelFilter==0||b.Level==(levelFilter==6?0:levelFilter))
                &&MatchesRecord(b,key));
            switch(libraryOrder){
                case "按分类":visible=matches.OrderBy(b=>b.Category).ThenBy(b=>b.Title).ToList();break;
                case "按书名":visible=matches.OrderBy(b=>b.Title).ToList();break;
                case "进度从高到低":visible=matches.OrderByDescending(b=>b.Progress).ThenBy(b=>b.Title).ToList();break;
                default:visible=matches.OrderBy(b=>b.Level==0).ThenBy(b=>libraryOrder=="难度从高到低"?-b.Level:b.Level).ThenBy(b=>b.Title).ToList();break;
            }
            if(key.Length>0)visible=visible.OrderByDescending(b=>b.Topics.Any(id=>
                M.Index[id].Scope!=null&&M.Index[id].Scope.Exact(key))).ToList();
            shelfPage=Math.Min(shelfPage,Math.Max(0,(visible.Count-1)/16));
            counter.Text="共 "+visible.Count+" 条记录";rows.Children.Clear();
            if(state==0&&key.Length>0){
                var group=M.Groups.FirstOrDefault(g=>g.Exact(key))??M.Groups.FirstOrDefault(g=>g.Matches(key));
                if(group!=null)rows.Children.Add(GroupLink(group));
                if(visible.Count==0){
                    var books=U.Flat("在教材库中搜索  →",()=>BrowseBooks(0,key),U.Aqua);
                    rows.Children.Add(U.Margin(U.End(U.T("当前计划中没有匹配记录。",12,U.Soft),books),0,5,0,7));
                    return;
                }
            }
            if(visible.Count==0){
                if(list.Count!=0)rows.Children.Add(Empty("\uE721","没有匹配的记录","调整关键词、分类或难度即可查看其他记录。"));
                else rows.Children.Add(Empty("\uE82D",state==1?"还没有在读记录":state==0?"开始规划第一项学习":"这里将保存已完成的学习",
                    state==1?"添加书籍并填写总页数和当前页数，阅读进度会出现在这里。":state==0?"可以直接添加书名，也可以从专业知识树选择一个起点。":"添加读完的书，关联知识点，记录你能够独立验证的内容。",
                    state==0?"浏览待学知识点":"查看专业知识树",()=>{if(state==0){poolMode=true;Render();}else Navigate("路线图");}));return;
            }
            foreach(var e in visible.Skip(shelfPage*16).Take(16))rows.Children.Add(BookRow(e));
            if(visible.Count>16)rows.Children.Add(Pager(visible.Count,shelfPage,16,n=>{shelfPage=n;renderRows();scroller.ScrollToTop();}));
        };
        Action refresh=()=>{shelfPage=0;renderRows();};
        q.TextChanged+=(s,e)=>refresh();catBox.SelectionChanged+=(s,e)=>refresh();levels.SelectionChanged+=(s,e)=>refresh();order.SelectionChanged+=(s,e)=>refresh();renderRows();
        if(state==0)AddPlanRecommendations(recommendations);
    }
    static void AddReadingEstimate(Panel host,Entry book){
        var estimate=ReadingEstimate.For(book,DateTime.UtcNow);
        if(estimate==null)return;
        bool ready=estimate.Hours.HasValue;
        string color=ready?U.Aqua:U.Muted;
        var line=U.Wrap(U.Margin(U.Row(U.Margin(U.Icon("\uE823",13,color),0,0,6,0),
            U.T(estimate.Duration,13,color,ready)),0,0,12,0),U.T(estimate.Timing,12,ready?U.Soft:U.Muted));
        host.Children.Add(U.Margin(line,0,8,0,0));
    }
    FrameworkElement BookRow(Entry e){
        if(e.IsReadingPlan)return PlanCard(e);
        bool placeholder=CanChooseBooks(e)&&!M.InPlan(e);
        var panel=U.Col();var actions=U.Wrap();
        if(placeholder){
            actions.Children.Add(U.Margin(U.Button("选择书籍",()=>PickReadingPlan(existing:e),true),0,0,7,0));
            if(e.State==1)actions.Children.Add(U.Flat("更新进度",()=>ProgressDialog(e)));
        }
        else if(e.State!=0)actions.Children.Add(U.Margin(U.Button("更新进度",()=>ProgressDialog(e)),0,0,7,0));
        if(e.State==0)actions.Children.Add(U.Margin(U.Button("开始学习",()=>{if(placeholder)PickReadingPlan(existing:e,start:true);else EditEntry(1,e);}),0,0,7,0));
        actions.Children.Add(U.Flat("编辑",()=>EditEntry(e.State,e),U.Aqua));
        var title=U.T(e.Title,17,U.Ink,true);var desc=U.Wrap(U.Margin(U.Pill(e.Kind,U.Aqua,"#20393D"),0,0,7,0),
            U.Margin(U.T(e.Category,12,U.Soft),0,0,9,0),U.T(Difficulty(e.Level),12,U.Gold));
        panel.Children.Add(U.End(U.Col(title,U.Margin(desc,0,6,0,0)),U.Margin(actions,10,0,0,0)));
        if(e.State!=0){
            if(placeholder)panel.Children.Add(U.Margin(U.T("选择一本或多本书后，按已读页数汇总进度。",12,U.Aqua),0,10,0,0));
            else if(e.Total>0){
                panel.Children.Add(U.Margin(U.End(U.T(e.Page+" / "+e.Total+" "+e.Unit,12,U.Soft),U.Number(Model.Percent(e.Progress),16,U.Mint)),0,12,0,5));
                panel.Children.Add(U.Bar(e.Progress));
                AddReadingEstimate(panel,e);
            }
            var latest=e.History.LastOrDefault();
            panel.Children.Add(U.Margin(U.End(U.T(latest==null?"早期记录 · 尚无更新时间":"最近更新  "+latest.LocalTime,12,U.Muted),
                U.Flat("更新历史",()=>ProgressHistory(e),U.Aqua)),0,6,0,0));
        }
        if(e.TracksTopics){
            var book=ReadingList.Find(e.TextbookId);
            var descLine=U.T("教材已学   "+e.ReadCount+" / "+e.Topics.Count+" 项"+(book==null?"":"    ·    "+book.Authors),12,U.Aqua);
            var controls=U.Wrap();
            if(e.State==1)controls.Children.Add(U.Flat("记录已学知识点",()=>ProgressDialog(e),U.Mint));
            if(book!=null)controls.Children.Add(U.Flat("教材详情",()=>TextbookDetails(book),U.Aqua));
            panel.Children.Add(U.Margin(U.End(descLine,controls),0,8,0,0));
            if(e.ReadCount>0&&e.ReadCount<e.Topics.Count)
                panel.Children.Add(U.Margin(U.T("本书已学  ·  "+U.Join(e.Topics.Where(e.TopicDone).Select(id=>M.Index[id].Name)),12,U.Mint),0,5,0,0));
        }
        if(e.Topics.Count>0)panel.Children.Add(U.Margin(U.T((e.IsTextbook?"覆盖范围  ·  ":"知识点  ·  ")+U.Short(U.Join(e.Topics.Select(id=>M.Index[id].Name)),95),12,U.Muted),0,9,0,0));
        foreach(var root in e.Topics.Select(id=>M.Index[id]).Where(t=>t.Scope!=null)){
            var group=root.Scope;
            panel.Children.Add(U.End(U.T((e.TopicDone(root.Id)?"整方向已同步 ":"完成整方向将同步 ")+group.Members.Length+" 个子知识点",12,U.Aqua),
                U.Flat("查看方向",()=>GroupDialog(group),U.Mint)));
        }
        if(e.State==2)panel.Children.Add(U.Margin(U.T("掌握证据  ·  "+Model.Evidence[e.Evidence]+(e.EvidenceNote==""?"":"  /  "+U.Short(e.EvidenceNote,78)),12,U.Soft),0,7,0,0));
        if(e.Plan!=""&&e.State!=2)panel.Children.Add(U.Margin(U.T("计划  ·  "+U.Short(e.Plan,115),12,U.Soft),0,6,0,0));
        if(e.Note!="")panel.Children.Add(U.Margin(U.T("总结  ·  "+U.Short(e.Note,115),12,U.Soft),0,6,0,0));
        return U.Margin(U.Card(panel,15),0,0,0,9);
    }
    void TopicPool(){
        var q=U.Input(poolSearch);var areas=new[]{"全部维度"}.Concat(M.Areas).ToArray();var area=U.Select(areas,Array.IndexOf(areas,poolArea));
        body.Children.Add(U.Margin(U.End(U.Search(q,"搜索待学知识点、分支或任务"),U.Margin(area,8,0,0,0)),0,0,0,12));
        var filtered=new List<Topic>();var count=U.T("",12,U.Soft);
        body.Children.Add(U.Margin(U.End(count,U.Flat("导出难度排序图  ↗",()=>Export("待学难度排序",()=>Charts.Route(M,filtered,"待学知识点 · 难度排序")),U.Aqua)),0,0,0,7));
        var panel=U.Col();body.Children.Add(panel);
        Action draw=null;draw=()=>{
            poolSearch=q.Text;poolArea=Choice(area);filtered=M.Topics.Where(t=>!M.Done(t)&&!M.Active(t)&&(area.SelectedIndex==0||t.Area==poolArea)&&Match(t,q.Text.Trim()))
                .OrderBy(t=>t.Level).ThenBy(t=>M.Missing(t).Count).ThenBy(t=>t.Area).ThenBy(t=>t.Name).OrderByDescending(t=>ExactTopic(t,poolSearch.Trim())).ToList();
            poolPage=Math.Min(poolPage,Math.Max(0,(filtered.Count-1)/14));count.Text="由易到难    /    "+filtered.Count+" 项";panel.Children.Clear();
            foreach(var t in filtered.Skip(poolPage*14).Take(14))panel.Children.Add(TopicRow(t,null));
            if(filtered.Count==0)panel.Children.Add(Empty("\uE8B7","没有匹配的待学知识点","可调整筛选或前往路线图新增知识点。"));
            if(filtered.Count>14)panel.Children.Add(Pager(filtered.Count,poolPage,14,n=>{poolPage=n;draw();scroller.ScrollToTop();}));};
        q.TextChanged+=(s,e)=>{poolPage=0;draw();};area.SelectionChanged+=(s,e)=>{poolPage=0;draw();};draw();
    }
    FrameworkElement TopicRow(Topic t,int? index){
        var missing=t.Needs.Where(id=>!M.Graph.Continuous.Contains(id)).Select(id=>M.Index[id]).ToList();string note=missing.Count>0?"待补先修  ·  "+U.Short(U.Join(missing.Select(b=>b.Name+(M.Done(b)?"（前序有缺口）":""))),42):M.Active(t)?"继续当前学习  ·  "+Model.Percent(M.Progress(t)):"先修已就绪";
        var detail=U.Col(U.T((index.HasValue?index.Value.ToString("000")+"    ":"")+t.Name,15,U.Ink,true),
            U.Margin(U.T(t.Area+"  /  "+(t.Scope==null?t.Branch:"学习方向")+"    ·    "+t.StageName+"    ·    "+Difficulty(t.Level)+(t.PaperId==null?"":"    ·    arXiv "+t.Announced),12,U.Soft),0,4,0,0),U.Margin(U.T(note,12,missing.Count==0?U.Mint:U.Muted),0,4,0,0));
        var book=ReadingList.For(M,t).First();
        var read=U.Flat(ReadingList.Label(book,t)+"  ·  "+book.Subject+"   ↗",()=>TextbookDetails(book,t),U.Aqua);
        read.Padding=new Thickness(0,5,0,1);read.HorizontalAlignment=HorizontalAlignment.Left;detail.Children.Add(read);
        var action=U.Col(U.Button("查看知识点",()=>TopicDialog(t)));
        if(t.Scope!=null){
            action.Children.Add(U.Margin(U.Button("查看方向",()=>GroupDialog(t.Scope),true),0,6,0,1));
            detail.Children.Insert(1,U.Margin(U.T(t.Scope.Sections.Length+" 个子方向    ·    "+t.Scope.Members.Count(M.Done)+" / "+t.Scope.Members.Length+" 项已学    ·    "+t.Scope.Guides.Length+" 份读物",12,U.Aqua),0,4,0,0));
        }
        action.Children.Add(U.Margin(U.T(M.Status(t),11,U.Muted),0,4,0,0));
        return U.Margin(U.Card(U.End(detail,U.Margin(action,8,0,0,0)),12),0,0,0,7);
    }
}
}
