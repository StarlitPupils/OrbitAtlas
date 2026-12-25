using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Orbit {
internal partial class MainWindow {
    FrameworkElement BookSuggestion(Topic t,Action close=null,bool all=false){
        var books=all?ReadingList.GuidesFor(M,t):ReadingList.For(M,t);
        var rows=U.Col();
        foreach(var b in books.Take(all?books.Count:1)){
            var book=b;var existing=b.Record(M);
            string label=ReadingList.Label(b,t);
            var info=U.Col(U.T(label+"   /   "+b.Subject+"    ·    "+Difficulty(b.Level),11,U.Aqua,true),
                U.Margin(U.T(b.Title,13,U.Ink,true),0,3,0,3),U.T(b.Authors,11,U.Soft),
                U.Margin(U.T((b.Source??b.Origin)+(existing!=null?"    ·    "+Model.States[existing.State]:""),11,U.Muted),0,3,0,0));
            var detail=U.Flat("教材详情",()=>{if(close!=null)close();TextbookDetails(book,t);},U.Mint);
            rows.Children.Add(U.Margin(U.Card(U.End(info,U.Margin(detail,6,0,0,0)),11,"#0B2230","#214554"),0,8,0,0));
        }
        if(!all&&t.Scope!=null){
            var link=U.Flat("查看方向与书单  →",()=>{if(close!=null)close();GroupDialog(t.Scope);},U.Aqua);
            link.HorizontalAlignment=HorizontalAlignment.Left;rows.Children.Add(link);
        }
        return rows;
    }

    void BrowseBooks(int state,string initial=""){
        var d=new FormWindow(this,"教材库",M.Data.Name+"    /    高校课程书目与专业参考资料，按本学科筛选。",790,750,"关闭");
        var search=U.Input(initial);var origin=U.Select(new[]{"全部来源","高校课程书目","专业参考资料"});
        var area=U.Select(new[]{"全部维度"}.Concat(M.Areas));
        d.Fields.Children.Add(U.Search(search,"搜索书名、作者、高校、课程号或知识点"));
        d.Fields.Children.Add(U.Margin(U.Parts(origin,area),0,9,0,8));
        var count=U.T("",12,U.Soft);var list=U.Col();var pages=U.Col();
        d.Fields.Children.Add(count);d.Fields.Children.Add(list);d.Fields.Children.Add(pages);
        var items=ReadingList.Books.Select(b=>new{Book=b,Topics=b.DefaultCoverage(M)})
            .Where(r=>r.Topics.Count!=0||M.Data.Custom||r.Book.Record(M)!=null)
            .OrderByDescending(r=>r.Book.Course).ThenBy(r=>r.Book.Level).ThenBy(r=>r.Book.Title).ToList();
        int pageNo=0;const int size=6;
        Action draw=null;
        draw=()=>{
            string term=search.Text.Trim();
            var direction=M.Groups.FirstOrDefault(g=>g.Root!=null&&g.Exact(term));
            var filtered=items.Where(r=>(origin.SelectedIndex==0||r.Book.Course==(origin.SelectedIndex==1))&&
                (area.SelectedIndex==0||r.Topics.Any(t=>t.Area==Choice(area)))&&
                (direction!=null?direction.Guides.Contains(r.Book.Id):
                r.Book.SearchText.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0||r.Topics.Any(t=>Match(t,term))))
                .OrderByDescending(r=>term.Length>0&&r.Book.Title.Equals(term,StringComparison.OrdinalIgnoreCase))
                .ThenBy(r=>direction==null?0:direction.GuideRank(r.Book.Id))
                .ThenByDescending(r=>term.Length>0&&r.Book.Subject==term)
                .ThenByDescending(r=>term.Length>0&&r.Book.SearchText.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0).ToList();
            list.Children.Clear();pages.Children.Clear();
            count.Text=filtered.Count+" 本    ·    高校书目附课程出处，其他书目可查出版信息。";
            foreach(var r in filtered.Skip(pageNo*size).Take(size)){
                var b=r.Book;var existing=b.Record(M);
                var focus=b.GuideLabel(M);
                var info=U.Col(U.T((focus!=""?focus+"   /   ":"")+b.Subject+"    ·    "+Difficulty(b.Level)+"    ·    "+(b.Source??b.Origin),12,U.Aqua),
                    U.Margin(U.T(b.Title,15,U.Ink,true),0,4,0,3),U.T(b.Authors,12,U.Soft));
                var view=U.Button("教材详情",()=>{d.DialogResult=true;TextbookDetails(b,null,state);});
                var tag=existing==null?r.Topics.Count+" 个知识点":Model.States[existing.State];
                list.Children.Add(U.Margin(U.Card(U.End(info,U.Margin(U.Col(U.T(tag,12,U.Mint),U.Margin(view,0,6,0,0)),12,0,0,0)),14),0,8,0,0));
            }
            if(filtered.Count>size)pages.Children.Add(Pager(filtered.Count,pageNo,size,n=>{pageNo=n;draw();search.BringIntoView();}));
        };
        Action refresh=()=>{pageNo=0;draw();};
        search.TextChanged+=(s,e)=>refresh();origin.SelectionChanged+=(s,e)=>refresh();area.SelectionChanged+=(s,e)=>refresh();refresh();
        d.ShowDialog();
    }

    void TextbookDetails(Textbook book,Topic focus=null,int state=0){
        var entry=book.Record(M);
        var d=new FormWindow(this,"教材详情",M.Data.Name+"    /    "+book.Subject,735,750,"关闭");
        var header=U.Col(U.Wrap(U.Margin(U.Pill(book.Origin,U.Mint),0,0,7,0),U.Pill(Difficulty(book.Level),U.Gold,"#373123")),
            U.Margin(U.T(book.Title,20,U.Ink,true),0,9,0,4),U.T(book.Authors,13,U.Soft));
        var src=U.Flat((book.Source??"在 WorldCat 检索书目")+"   ↗",()=>OpenPath(book.Link),U.Aqua);
        src.HorizontalAlignment=HorizontalAlignment.Left;header.Children.Add(U.Margin(src,-7,6,0,0));
        d.Fields.Children.Add(U.Card(header,16,"#0E293A","#24536B"));
        if(book.Id=="androidmaster")
            d.Fields.Children.Add(U.Margin(U.Flat("配套阅读  ·  Android 官方离线同步指南  ↗",
                ()=>OpenPath(AndroidOfflineGuide),U.Aqua),0,6,0,0));
        var topics=book.DefaultCoverage(M);
        var scope=entry==null?topics:entry.Topics.Where(M.Index.ContainsKey).Select(id=>M.Index[id]).ToList();
        var direction=M.Groups.FirstOrDefault(g=>g.Root!=null&&g.ConfirmBookScope&&g.Guides.Contains(book.Id));
        if(direction!=null&&!scope.Contains(direction.Root)){
            int count=direction.Members.Count(scope.Contains);
            var text=U.T("本书覆盖「"+direction.Name+"」中的 "+count+" / "+direction.Members.Length+" 项。单独读完只同步本书所选范围。",12,U.Soft);
            d.Fields.Children.Add(U.Margin(U.End(text,U.Flat("查看方向",()=>{d.DialogResult=true;GroupDialog(direction);},U.Aqua)),0,10,0,0));
        }
        if(focus!=null&&!scope.Contains(focus)&&(direction==null||focus.Scope!=direction))
            d.Fields.Children.Add(U.Margin(U.T("这是背景读物，当前范围不含「"+focus.Name+"」。读完不会自动完成此项。",12,U.Gold),0,10,0,0));
        var actions=U.Wrap();
        if(entry==null){
            foreach(int i in new[]{state,0,1,2}.Distinct()){
                int target=i;
                actions.Children.Add(U.Margin(U.Button("加入"+Model.States[target],()=>{
                    d.DialogResult=true;EditEntry(target,null,null,book);
                },target==state),0,0,8,6));
            }
        }else{
            actions.Children.Add(U.Margin(U.Button(entry.State==0?"开始学习":"更新教材记录",()=>{
                d.DialogResult=true;EditEntry(entry.State==0?1:entry.State,entry);
            },true),0,0,10,6));
            actions.Children.Add(U.T(Model.States[entry.State]+"    ·    阅读 "+Model.Percent(entry.Progress)+"    ·    已学 "+entry.ReadCount+" / "+scope.Count+" 项",13,U.Mint));
        }
        if(book.Id!="dsmit"){
            foreach(var plan in M.Data.Entries.Where(e=>e.IsReadingPlan&&e.Topics.Any(id=>
                book.TopicIds.Contains(id)||M.Subtopics(M.Index[id]).Any(t=>book.TopicIds.Contains(t.Id))))){
                if(entry!=null&&plan.BookIds.Contains(entry.Id))continue;
                actions.Children.Add(U.Flat("加入「"+U.Short(plan.Title,18)+"」书单",()=>{
                    d.DialogResult=true;PickReadingPlan(existing:plan,suggested:book);
                },U.Aqua));
            }
        }
        d.Fields.Children.Add(U.Margin(actions,0,15,0,4));
        if(entry!=null)AddReadingEstimate(d.Fields,entry);
        d.Fields.Children.Add(U.T((book.Id=="dsmit"?"按讲次或实验填写进度，逐项勾选已学内容。":"页数按实际版本填写。新书可按页推算或逐项勾选。手动取消的项目在读完后仍会保留为未学。")+"独立解题和研究能力需另行验证。",12,U.Soft));
        foreach(var root in scope.Where(t=>t.Scope!=null)){
            var track=root.Scope;
            var note=U.T(DirectionNotice(track),12,U.Gold);
            d.Fields.Children.Add(U.Margin(U.End(note,U.Flat("核对方向范围",()=>{d.DialogResult=true;GroupDialog(track);},U.Aqua)),0,9,0,0));
        }
        Action<string,List<Topic>> show=(label,group)=>{
            d.Fields.Children.Add(U.Margin(U.T(label+"    /    "+group.Count+" 项",15,U.Ink,true),0,17,0,6));
            foreach(var item in group.OrderByDescending(t=>t==focus)){
                var t=item;string status=entry!=null&&entry.TopicDone(t.Id)?"本书已学":M.Status(t);
                var open=U.Flat("查看知识点",()=>{d.DialogResult=true;TopicDialog(t);},U.Aqua);
                var row=U.Col(U.T(t.Name,14,t==focus?U.Mint:U.Ink,true),U.Margin(U.T(t.Branch+"   ·   "+Difficulty(t.Level)+"   ·   "+status,12,U.Soft),0,3,0,0));
                d.Fields.Children.Add(U.Margin(U.Card(U.End(row,open),11,t==focus?"#0E3341":U.Surface),0,4,0,0));
            }
        };
        show(entry==null?"本学科覆盖知识点":"本书已确认的覆盖范围",scope);
        if(entry!=null&&!new HashSet<Topic>(topics).SetEquals(scope))show("书目建议范围",topics);
        foreach(var other in profiles.Where(s=>s!=subject&&!s.M.Data.Custom)){
            var related=book.DefaultCoverage(other.M);
            if(related.Count==0)continue;
            d.Fields.Children.Add(U.Margin(U.T(other.DisplayName+"    /    关联 "+related.Count+" 项",14,U.Ink,true),0,15,0,4));
            d.Fields.Children.Add(U.T(U.Join(related.Select(t=>t.Name+"（"+other.M.Status(t)+"）")),12,U.Soft));
            d.Fields.Children.Add(U.Margin(U.T("仅通过已启用的跨学科关联同步，不会重复添加记录。",11,U.Muted),0,4,0,0));
        }
        if(scope.Count==0)d.Fields.Children.Add(U.T("请在添加记录时手动核对并选择本学科的知识点。",13,U.Gold));
        d.Fields.Children.Add(U.Margin(U.T("覆盖范围由 OrbitAtlas 按知识主题整理，可能因版次而异。高校出处说明该课程曾列出此书，具体章节请对照目录。",12,U.Muted),0,12,0,0));
        d.ShowDialog();
    }

    // Checked topics are explicit evidence. Preview automatic coverage without
    // changing those checks so a later page correction is reversible.
    Action AddChecklist(Panel parent,IEnumerable<string> ids,HashSet<string> learned,Func<int> state,Func<bool> finish){
        var title=U.T("",13,U.Aqua,true);var hint=U.T("",12,U.Soft);
        var list=U.Col();var wrapper=U.Card(U.Col(title,U.Margin(hint,0,5,0,6),list),12,U.Field);
        parent.Children.Add(U.Margin(wrapper,0,0,0,13));
        Action refresh=()=>{
            list.Children.Clear();
            var scope=ids.Where(M.Index.ContainsKey).Select(id=>M.Index[id]).ToList();
            bool full=finish();bool plan=state()==0;
            Action summary=()=>title.Text="本书已学知识点    "+(full?scope.Count:plan?0:scope.Count(t=>learned.Contains(t.Id)))+" / "+scope.Count;
            summary();
            hint.Text=plan?"开始学习后可逐项勾选。":full?"全书完成，将同步下列所有知识点。若版本不同，可在编辑中调整范围。":
                "勾选已学内容后保存，同步到路线、推荐与评估。页数单独统计。";
            foreach(var item in scope){
                var t=item;
                var box=new CheckBox{IsChecked=full||(!plan&&learned.Contains(t.Id)),IsEnabled=!plan&&!full,
                    Content=U.T(t.Name+(t.Scope==null?"":"  ·  整方向，勾选即同步 "+t.Scope.Members.Length+" 项"),13,t.Scope!=null?U.Gold:full?U.Mint:U.Ink),Margin=new Thickness(1,4,0,4)};
                AutomationProperties.SetName(box,t.Name);
                box.Click+=(s,e)=>{if(box.IsChecked==true)learned.Add(t.Id);else learned.Remove(t.Id);summary();};
                list.Children.Add(box);
            }
        };
        refresh();return refresh;
    }
}
}
