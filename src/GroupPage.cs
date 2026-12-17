using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Orbit {
internal partial class MainWindow {
    const string AndroidOfflineGuide="https://developer.android.com/topic/architecture/data-layer/offline-first";
    static string DirectionNotice(StudyGroup group){
        return "学完整个方向后同步 "+group.Members.Length+" 个子知识点。只学部分内容时，请取消勾选「"+group.Name+"」，单独选择知识点。";
    }
    void BrowseGroups(){
        var d=new FormWindow(this,"按方向学习",M.Data.Name+"    /    选择一个方向，核对范围后加入计划或记录已学。",725,750,"关闭");
        var q=U.Input();var areas=U.Select(new[]{"全部维度"}.Concat(M.Areas));
        d.Fields.Children.Add(U.Parts(U.Search(q,"搜索方向或子知识点"),areas,2,1));
        var rows=U.Col();d.Fields.Children.Add(rows);
        int pageNo=0;const int size=7;
        Action show=null;
        show=()=>{
            string key=q.Text.Trim();rows.Children.Clear();
            // A shared member must not make its other parent a match for
            // this direction's name. Searching the shared topic still finds both.
            var exact=M.Groups.FirstOrDefault(g=>g.Root!=null&&g.Exact(key));
            var candidates=exact!=null?new[]{exact}.Concat(exact.Sections):M.Groups.Where(g=>
                g.Matches(key)||g.Sections.Any(section=>section.Matches(key))||
                g.Members.Any(t=>MatchContent(t,key)));
            var matches=candidates.Where(g=>areas.SelectedIndex==0||g.Area==Choice(areas)).OrderByDescending(g=>g.Exact(key))
                .ThenByDescending(g=>g.Matches(key)).ToList();
            rows.Children.Add(U.Margin(U.T(matches.Count==0?"当前没有匹配的方向，试试其他关键词。":matches.Count+" 个方向    ·    按已学知识点显示进度",12,U.Soft),0,10,0,3));
            foreach(var group in matches.Skip(pageNo*size).Take(size)){
                var g=group;
                var button=U.Button("查看方向",()=>{d.DialogResult=true;GroupDialog(g);});
                var title=U.Col(U.T(g.Name,15,U.Ink,true),U.Margin(U.T(g.Area+(g.Root!=null?"   ·   "+g.Sections.Length+" 组   ·   "+g.Guides.Length+" 份读物":""),12,U.Soft),0,3,0,0));
                int done=g.Members.Count(M.Done);
                var bar=U.Col(U.Number(done+" / "+g.Members.Length,14,U.Mint),U.Margin(U.Bar((double)done/g.Members.Length),0,5,0,0));bar.Width=93;
                rows.Children.Add(U.Margin(U.Card(U.End(title,U.Row(U.Margin(bar,8,0,19,0),button)),12),0,7,0,0));
            }
            if(matches.Count>size)rows.Children.Add(Pager(matches.Count,pageNo,size,n=>{pageNo=n;show();q.BringIntoView();}));
        };
        q.TextChanged+=(s,e)=>{pageNo=0;show();};areas.SelectionChanged+=(s,e)=>{pageNo=0;show();};show();
        d.ShowDialog();
    }
    void GroupDialog(StudyGroup group){
        var members=group.Members;var root=group.Root;
        var caption=M.Data.Name+"   /   "+(group.Name==group.Area?"":group.Area+"   /   ")+"学习方向";
        bool android=root!=null&&root.Id==Model.AndroidDirectionId;
        if(android)caption=M.Data.Name+"   /   Android 专项";
        var d=new FormWindow(this,group.Name,caption,820,group.Sections.Length>4?827:815,"关闭");
        int done=members.Count(M.Done);
        var status=U.Col(U.T("已学知识点",12,U.Soft),U.Margin(U.Number(done+" / "+members.Length,26,U.Mint),0,2,0,4),
            U.Bar((double)done/members.Length,U.Mint,5));status.Width=135;
        var note=root==null?"保存前可调整范围。完成专题后，选中的知识点会一起更新。":
                "完成整方向后会同步下方全部 "+members.Length+" 项。只学了部分内容，可以进入对应分组单独记录。";
        bool completed=root!=null&&M.LocalDone(root);
        if(completed)note="下方 "+members.Length+" 项均已学习。方向同步按阅读计入评估，个人自测记录独立保留。";
        if(android)note=(completed?"已同步 ":"完成后同步 ")+members.Length+" 项。仅「RPC、重试与幂等」与分布式系统共享进度。";
        var title=U.Col(U.T(root==null?"本组学习范围":completed?"整方向已学":android?"Android 应用开发":"整方向学习",16,U.Ink,true),U.Margin(U.T(note,12,U.Soft),0,5,0,0));
        if(root!=null)title.Children.Add(U.Margin(U.T("必要先修    "+U.Join(root.Needs.Select(id=>M.Index[id].Name+(M.Graph.Continuous.Contains(id)?" ✓":M.Done(M.Index[id])?"（前序有缺口）":""))),12,U.Aqua),0,7,0,0));
        var ids=new HashSet<string>(root==null?members.Select(t=>t.Id):new[]{root.Id});
        var record=M.Data.Entries.FirstOrDefault(e=>!e.IsTextbook&&e.Kind=="专题"&&ids.SetEquals(e.Topics));
        Action<int> edit=state=>{d.DialogResult=true;EditEntry(state,record,group:group);};
        var actions=U.Wrap();
        var savedPlan=ExistingPlan(ids);
        if(record!=null)actions.Children.Add(U.Margin(U.Button("编辑方向记录",()=>edit(record.State)),0,0,8,0));
        if(savedPlan!=null||done<members.Length)actions.Children.Add(U.Margin(U.Button(savedPlan!=null&&savedPlan.IsReadingPlan?"管理书单":"加入学习计划",()=>{d.DialogResult=true;PickReadingPlan(root,group,savedPlan);},true,"\uE710"),0,0,8,0));
        if(root!=null&&!M.Done(root))actions.Children.Add(U.Margin(U.Button("设为下一步",()=>{d.DialogResult=true;ChooseGoal(root);}),0,0,8,0));
        if(root!=null?!M.LocalDone(root):done<members.Length)
            actions.Children.Add(U.Button(root!=null?"记录整方向已学":"记录本组已学",()=>edit(2)));
        if(root!=null)actions.Children.Add(U.Margin(U.Flat("定位到思维导图",()=>{d.DialogResult=true;FocusTopic(root);},U.Aqua),9,0,0,0));
        var lead=U.Col(U.End(title,U.Margin(status,24,0,0,0)),U.Margin(actions,0,13,0,0));
        d.Fields.Children.Add(U.Card(lead,16,"#102D40","#286075"));
        if(group.Sections.Length>4){
            DirectionDirectory(d,group);
            d.ShowDialog();
            return;
        }
        var parent=StudyGroup.CommonDirection(members);
        if(root==null&&parent!=null)
            d.Extra.Children.Add(U.Flat("← 返回"+parent.Name,()=>{d.DialogResult=true;GroupDialog(parent);},U.Aqua));
        var readings=U.Col();
        if(group.Sections.Length>0){
            var grid=new UniformGrid{Columns=2,Margin=new Thickness(-5,0,-5,0)};
            var jump=U.Flat("推荐教材与课程  ↓",()=>readings.BringIntoView(),U.Aqua);
            d.Fields.Children.Add(U.Margin(U.End(U.T("子方向",16,U.Ink,true),jump),0,12,0,3));
            foreach(var section in group.Sections){
                var part=section;
                int n=part.Members.Count(M.Done);
                var link=U.Flat("查看分组  →",()=>{d.DialogResult=true;GroupDialog(part);},U.Aqua);
                link.Padding=new Thickness(4,1,4,1);
                var header=U.End(U.Row(U.T(part.Name,14,U.Ink,true),U.Margin(U.Number(n+" / "+part.Members.Length,13,U.Mint),10,0,0,0)),link);
                var lines=U.Col(header,U.Margin(U.Bar((double)n/part.Members.Length,U.Mint,4),0,8,0,6));
                foreach(var item in part.Members){
                    var topic=item;
                    bool learned=M.Done(topic);
                    string color=learned?U.Mint:U.Soft;
                    var mark=U.Icon(learned?"\uE73E":"\uEA3A",11,learned?U.Mint:U.Muted);
                    var row=U.FlatContent(topic.Name,()=>{d.DialogResult=true;TopicDialog(topic);},
                        U.Row(mark,U.Margin(U.T(topic.Name,12,color),8,0,0,0)));
                    row.ToolTip=M.Status(topic)+" · 查看知识点";
                    row.HorizontalContentAlignment=HorizontalAlignment.Left;
                    row.Padding=new Thickness(1,2,1,2);
                    lines.Children.Add(row);
                }
                grid.Children.Add(U.Margin(U.Card(lines,12),5,5,5,5));
            }
            grid.SizeChanged+=(s,e)=>grid.Columns=e.NewSize.Width<610?1:2;
            d.Fields.Children.Add(grid);
        }else{
            d.Fields.Children.Add(U.Margin(U.T("知识点与教材",16,U.Ink,true),0,16,0,5));
            foreach(var member in members){
                var t=member;
                var open=U.Flat("查看知识点",()=>{d.DialogResult=true;TopicDialog(t);},U.Aqua);
                var shared=t.Parents.Count>1?"    ·    "+U.Join(t.Parents.Select(g=>g.Name))+" 共享":"";
                var line=U.Col(U.T(t.Name,14,U.Ink,true),U.Margin(U.T(t.StageName+"    ·    "+Difficulty(t.Level)+"    ·    "+M.Status(t)+shared,12,U.Soft),0,4,0,0));
                d.Fields.Children.Add(U.Margin(U.Card(U.End(line,open),12),0,5,0,0));
            }
        }
        if(root!=null){
            d.Fields.Children.Add(readings);
            readings.Children.Add(U.Margin(U.T("推荐教材与课程",16,U.Ink,true),0,14,0,2));
            foreach(var item in ReadingList.GuidesFor(M,root)){
                var book=item;
                var info=U.Col(U.T(book.Title,14,U.Ink,true),U.Margin(U.T(book.Authors+"    ·    "+book.Source,12,U.Soft),0,4,0,0));
                var view=U.Button("教材详情",()=>{d.DialogResult=true;TextbookDetails(book,root);});
                var row=U.End(info,U.Margin(view,10,0,0,0));
                var badge=U.Pill(book.Focus,U.Aqua,"#153746");
                var panel=new DockPanel();panel.Children.Add(U.Margin(badge,0,0,12,0));panel.Children.Add(row);
                readings.Children.Add(U.Margin(U.Card(panel,12),0,6,0,0));
            }
        }
        d.ShowDialog();
    }
    // A large field needs a visible reading list without scrolling past every topic.
    void DirectionDirectory(FormWindow d,StudyGroup group){
        var guides=ReadingList.GuidesFor(M,group.Root);
        var filter=U.Select(new[]{"全部子方向"}.Concat(group.Sections.Select(p=>p.Name)));
        var count=U.T("",15,U.Ink,true);
        var list=U.Col();
        Action display=()=>{
            list.Children.Clear();
            var section=filter.SelectedIndex>0?group.Sections[filter.SelectedIndex-1]:group;
            var ids=new HashSet<string>(section.Members.Select(t=>t.Id));
            foreach(var item in guides){
                int overlap=item.TopicIds.Count(ids.Contains);
                if(overlap==0)continue;
                var book=item;
                var name=U.Col(U.T(book.Title,14,U.Ink,true),U.Margin(U.T(book.Authors,12,U.Soft),0,3,0,3),
                    U.T(book.Source,11,U.Muted));
                var view=U.Button("教材详情",()=>{d.DialogResult=true;TextbookDetails(book,group.Root);});
                var detail=U.Col(U.T((section==group?"覆盖 ":"本组 ")+overlap+" 项",12,U.Aqua),U.Margin(view,0,4,0,0));
                var label=U.Col(U.Pill(book.Focus),U.Margin(U.T(Difficulty(book.Level),11,U.Muted),1,5,0,0));
                var row=new DockPanel();
                row.Children.Add(U.Margin(label,0,2,14,0));
                row.Children.Add(U.End(name,U.Margin(detail,9,0,0,0)));
                list.Children.Add(U.Margin(U.Card(row,12),0,7,0,0));
            }
            count.Text="推荐书籍   "+list.Children.Count+" 本";
        };
        filter.SelectionChanged+=(s,e)=>display();display();
        var grid=new UniformGrid{Columns=2,Margin=new Thickness(-4,0,-4,0)};
        grid.SizeChanged+=(s,e)=>grid.Columns=e.NewSize.Width<590?1:2;
        foreach(var section in group.Sections){
            var part=section;int total=part.Members.Length,done=part.Members.Count(M.Done);
            var label=U.End(U.T(part.Name,13,U.Ink,true),
                U.Row(U.Number(done+" / "+total,13,done==total?U.Mint:U.Soft),U.Margin(U.Icon("\uE76C",11,U.Muted),10,0,0,0)));
            var content=U.Col(label,U.Margin(U.Bar((double)done/total,U.Mint,4),0,8,0,0));
            var item=U.FlatContent(part.Name,()=>{d.DialogResult=true;GroupDialog(part);},content);
            item.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            grid.Children.Add(U.Margin(U.Card(item,4),4,4,4,4));
        }
        if(group.Sections.Length%2==1){
            var jump=U.Button("查看全部 "+guides.Count+" 本教材  ↓",()=>{
                filter.SelectedIndex=0;
                d.ScrollTo(filter);
            });
            jump.Content=U.T("查看全部 "+guides.Count+" 本教材  ↓",13,U.Aqua,true);
            grid.Children.Add(U.Margin(jump,4,4,4,4));
        }
        FrameworkElement help=U.T("点击分组查看知识点",12,U.Muted);
        if(group.Root.Id==Model.AndroidDirectionId){
            help=U.Wrap(U.Flat("Android 官方入门课  ↗",()=>OpenPath("https://developer.android.com/courses/android-basics-compose/course"),U.Aqua),
                U.Flat("离线同步指南  ↗",()=>OpenPath(AndroidOfflineGuide),U.Aqua));
        }
        d.Fields.Children.Add(U.Margin(U.End(U.T("子方向   "+group.Sections.Length+" 组",15,U.Ink,true),help),0,14,0,4));
        d.Fields.Children.Add(grid);
        d.Fields.Children.Add(U.Margin(U.End(count,filter),0,12,0,0));
        d.Fields.Children.Add(list);
    }
    FrameworkElement GroupLink(StudyGroup group,Action close=null){
        var count=group.Members.Count(M.Done);
        var info=U.Col(U.T(group.Name+"   ·   学习方向",14,U.Ink,true),
            U.Margin(U.T("已学 "+count+" / "+group.Members.Length+" 项"+(group.Root==null?"":"    ·    "+group.Sections.Length+" 个子方向    ·    "+group.Guides.Length+" 份读物"),12,U.Soft),0,4,0,0));
        var view=U.Button("查看方向",()=>{if(close!=null)close();GroupDialog(group);},true);
        return U.Margin(U.Card(U.End(info,view),13,"#103043","#286075"),0,0,0,9);
    }
}
}
