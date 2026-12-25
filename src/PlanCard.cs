using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Orbit {
internal partial class MainWindow {
    async void StartReading(IEnumerable<Entry> selection){
        var books=selection.Where(b=>b.State==0).ToList();
        await CommitAsync(lib=>{
            foreach(var original in books){
                var next=original.CopyForEdit();
                next.State=1;next.RecordChange(original);
                lib.Entries[lib.Entries.IndexOf(original)]=next;
            }
        },"已开始阅读，可在「正在学习」逐本更新。");
    }
    FrameworkElement PlanCard(Entry plan){
        var books=M.BooksFor(plan);
        var root=plan.Topics.Count==1?M.Index[plan.Topics[0]].Scope:null;
        var topics=books.SelectMany(b=>b.Topics).Distinct().ToList();
        int read=topics.Count(id=>books.Any(b=>b.TopicDone(id)));
        var actions=U.Wrap();
        if(plan.State==0)actions.Children.Add(U.Margin(U.Button("开始学习",()=>StartReading(books),true),0,0,8,0));
        actions.Children.Add(U.Button("管理书单",()=>PickReadingPlan(existing:plan),false,"\uE710"));
        if(root!=null)actions.Children.Add(U.Flat("查看方向",()=>GroupDialog(root),U.Aqua));
        string label="读完 "+books.Count(b=>b.Finished)+" / "+books.Count+" 本    ·    书中已学 "+read+" / "+topics.Count+" 项";
        var info=U.Col(U.T(plan.Title,18,U.Ink,true),U.Margin(U.T(label,12,U.Soft),0,5,0,0));
        var content=U.Col(U.End(info,U.Margin(actions,8,0,0,0)));
        var summary=U.Row(U.Pill("总进度",U.Aqua),U.Margin(U.T(plan.Page+" / "+plan.Total+" 页",13,U.Ink),9,0,0,0));
        content.Children.Add(U.Margin(U.End(summary,U.Number(Model.Percent(plan.Progress),20,U.Mint)),0,12,0,5));
        content.Children.Add(U.Bar(plan.Progress,U.Mint,6));
        if(root!=null){
            string status=!plan.SyncDirection?"仅同步逐本已学内容":plan.TopicDone(root.Root.Id)?"整方向已同步":
                plan.Finished?"仍有未勾选项，已暂停整方向同步":"全单读完且各项已学后同步整方向";
            content.Children.Add(U.Margin(U.T("方向覆盖   "+root.Members.Count(M.Done)+" / "+root.Members.Length+" 项    ·    "+status,12,U.Aqua),0,8,0,0));
        }
        if(plan.Plan!="")content.Children.Add(U.Margin(U.T("计划  ·  "+U.Short(plan.Plan,130),12,U.Soft),0,6,0,0));
        if(plan.Note!="")content.Children.Add(U.Margin(U.T("总结  ·  "+U.Short(plan.Note,130),12,U.Soft),0,6,0,0));
        int index=0;
        foreach(var book in books){
            var title=U.T(book.Title,14,U.Ink,true);
            var controls=U.Wrap();
            if(book.State==0)controls.Children.Add(U.Button("开始本书",()=>StartReading(new[]{book})));
            else controls.Children.Add(U.Button("更新进度",()=>ProgressDialog(book)));
            controls.Children.Add(U.Flat("编辑",()=>EditEntry(book.State,book),U.Aqua));
            var row=U.Col(U.End(U.End(U.Margin(title,0,0,6,0),U.Pill(book.Finished?"已读完":Model.States[book.State],
                book.Finished?U.Mint:U.Aqua)),U.Margin(controls,12,0,0,0)));
            var ratio=U.Row(U.T(book.Page+" / "+book.Total+" 页",12,U.Soft),
                U.Margin(U.Number(Model.Percent(book.Progress),15,book.Finished?U.Mint:U.Aqua),12,0,0,0));
            var latest=book.History.LastOrDefault();
            string stamp=latest==null?"":"    ·    "+latest.LocalTime;
            string method=book.Schedule==null?"原记录":book.Schedule.Manual?"手动勾选":"按页推算";
            var detail=U.T(method+"    ·    已学 "+book.ReadCount+" / "+book.Topics.Count+" 项"+stamp,12,U.Muted);
            row.Children.Add(U.Margin(U.End(detail,ratio),0,6,0,6));
            row.Children.Add(U.Bar(book.Progress,book.Finished?U.Mint:U.Aqua,4));
            AddReadingEstimate(row,book);
            var links=U.Wrap();
            if(book.State!=0)links.Children.Add(U.Flat("知识点进度",()=>ProgressDialog(book),U.Mint));
            var source=ReadingList.Find(book.TextbookId);
            if(source!=null)links.Children.Add(U.Flat("教材详情",()=>TextbookDetails(source),U.Aqua));
            if(latest!=null)links.Children.Add(U.Flat("更新历史",()=>ProgressHistory(book),U.Soft));
            if(links.Children.Count!=0)row.Children.Add(U.Margin(links,-6,4,0,-4));
            var number=U.Number((++index).ToString("00"),15,U.Muted);
            number.VerticalAlignment=VerticalAlignment.Top;number.Margin=new Thickness(0,6,0,0);
            var line=new DockPanel();line.Children.Add(number);line.Children.Add(U.Margin(row,13,0,0,0));
            content.Children.Add(U.Margin(U.Card(line,12,U.Field,"#1E4159",7),0,10,0,0));
        }
        return U.Margin(U.Card(content,16,"#0D2338","#23506A"),0,0,0,10);
    }
}
}
