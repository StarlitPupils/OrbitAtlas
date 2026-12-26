using System;
using System.Linq;
using System.Collections.Generic;

namespace Orbit {
internal sealed partial class Workspace {
    bool Placeholder(Entry e){
        return !e.IsReadingPlan&&!e.IsTextbook&&!M.InPlan(e)&&e.Topics.Count>0&&e.State!=2&&e.Page==0&&e.Total<=1
            &&(e.Kind=="专题"||e.Kind=="书籍"&&e.Topics.Any(id=>M.Index[id].Name==e.Title||M.Index[id].Branch==e.Title));
    }
    void ChoosePlan(Topic target,bool goal){
        Require(target!=null,"请先选择学习目标");
        Plan(target,target.Scope,null,goal);
    }
    void Plan(Topic target,StudyGroup group=null,Entry existing=null,bool goal=false){
        var ids=existing!=null?existing.Topics:target!=null?new List<string>{target.Id}:group.Members.Select(t=>t.Id).ToList();
        var same=M.Data.Entries.Where(b=>new HashSet<string>(ids).SetEquals(b.Topics));
        if(existing==null)existing=same.FirstOrDefault(e=>e.IsReadingPlan)??same.FirstOrDefault(Placeholder);
        if(target==null&&ids.Count==1)target=M.Index[ids[0]];
        if(group==null&&target!=null)group=target.Scope;
        var members=group!=null?group.Members:ids.Select(x=>M.Index[x]).ToArray();
        var plan=existing==null?new Entry{Title=group!=null?group.Name:target.Name,Category=members[0].Area,
            Topics=ids,Level=target!=null?target.Level:members.Max(t=>t.Level)}:existing.CopyForEdit();
        bool direction=target!=null&&target.Scope!=null,managing=plan.IsReadingPlan;
        var selected=managing?M.BooksFor(existing).Select(b=>b.CopyForEdit()).ToList():new List<Entry>();
        var options=target!=null?ReadingList.GuidesFor(M,target):members.SelectMany(t=>ReadingList.For(M,t)).Distinct().ToList();
        var source=M.Data.Entries.Where(e=>!e.IsReadingPlan&&e.Kind=="书籍"&&e.Id!=plan.Id&&!Placeholder(e)).ToList();
        Action<Textbook> add=b=>{
            var saved=b.Record(M);
            if(saved!=null){selected.Add(saved.CopyForEdit());return;}
            var next=b.NewEntry(M,0);next.Schedule=new PageSchedule();
            var direct=next.Topics.Where(id=>M.Index[id].Scope==null).ToList();
            var overlap=direct.Intersect(members.Select(x=>x.Id)).ToList();
            M.SetScope(next,group!=null&&overlap.Count>0?overlap:direct);
            selected.Add(next);
        };
        Open(managing?"管理书单":"选择阅读书籍",()=>{
            Header(plan.Title,Tag("已选 "+selected.Count+" 本",140),Switch("立即开始","start"),
                B("自定义书籍",()=>{
                    var item=new Entry{Category=plan.Category,Level=plan.Level,Schedule=new PageSchedule()};
                    M.SetScope(item,members.Select(x=>x.Id));selected.Add(item);reset=true;
                }));
            if(direction)Row(Switch("整方向同步","sync"),Small("全部书籍读完并确认覆盖后，将同步该方向 "+members.Length+" 项。仅学习部分内容时请关闭。"));
            foreach(var e in selected){
                string key=e.Id;var old=source.FirstOrDefault(x=>x.Id==key);
                Row(old==null&&!e.IsTextbook?Input("name"+key,e.Title,"自定义书名"):T(e.Title),
                    old!=null&&old.Total>0?Tag(old.Page+" / "+old.Total+" 页",135):Input("total"+key,e.Total==0?"":e.Total.ToString(),"总页数",135),
                    B("调整范围  "+e.Topics.Count,()=>Scope("调整本书范围",e.Topics)),B("移出",()=>selected.Remove(e),"warn"));
            }
            Field("计划","note",plan.Plan,"可选，记录阅读顺序和学习安排");
            Row(B("保存书单",()=>{
                Require(selected.Count>0,"请选择推荐书籍、已有书籍，或添加自定义书籍");
                foreach(var draft in selected){
                    var old=source.FirstOrDefault(e=>e.Id==draft.Id);
                    if(old==null&&!draft.IsTextbook)draft.Title=Need("name"+draft.Id,"自定义书名");
                    if(old==null||old.Total==0)draft.Total=Num("total"+draft.Id);
                    Require(draft.Total>0,"请核对每本书的总页数");
                    Require(draft.Topics.Count>0,"请在「调整范围」确认每本书的知识点");
                    Require(!draft.Topics.Any(id=>M.Index[id].Scope!=null&&(old==null||!old.Topics.Contains(id))),"请为每本书选择具体知识点，整方向同步由书单统一设置");
                }
                Require(selected.Sum(x=>(long)x.Total)<=int.MaxValue,"书单总页数过大");
                plan.SyncDirection=direction&&Flag("sync");
                Require(!plan.SyncDirection||selected.Any(x=>members.Any(t=>x.Topics.Contains(t.Id))||x.Topics.Contains(target.Id)),"本书单未覆盖当前方向");
                plan.BookIds=selected.Select(x=>x.Id).Distinct().ToList();plan.Plan=Get("note");
                Save(data=>{
                    if(goal)data.FocusTopicId=target.Id;
                    foreach(var draft in selected){
                        var b=draft.CopyForEdit();
                        var old=source.FirstOrDefault(e=>e.Id==b.Id);
                        if(old==null||old.State==0||old.Topics.Count==0)if(b.Schedule==null)b.Schedule=new PageSchedule();
                        M.SetScope(b,b.Topics);
                        if(b.State==0&&Flag("start"))b.State=1;
                        if(old!=null&&old.Total==0&&old.Finished)b.Page=b.Total;
                        b.RecordChange(old);
                        if(old==null)data.Entries.Add(b);else data.Entries[data.Entries.IndexOf(old)]=b;
                    }
                    if(existing!=null)data.Entries.Remove(existing);
                    data.Entries.Insert(0,plan.CopyForEdit());
                },"已保存书单，能力与推荐已重算");
                Root();Shelf(M.Data.Entries.First(e=>e.Id==plan.Id).State);
            },"main"),goal?B("仅设目标",()=>{Save(d=>d.FocusTopicId=target.Id,"已更新学习目标");Root();Recommendations();}):null,
                managing?B("解散书单",()=>Confirm("解散书单","保留原有书籍和独立进度，重新计算方向同步。",()=>{
                    Save(d=>Model.RemoveEntry(d,existing),"书单已解散");Root();Shelf(existing.State);
                }),"warn"):null);
            Search("搜索书名或作者",Filter("source","",new[]{"推荐书籍","已有书籍","全部教材"}));
            if(Num("source")==1){
                var list=source.Where(x=>!selected.Any(e=>e.Id==x.Id)&&Has(x.Title,Get("q"))).ToList();
                foreach(var e in Page(list,7))Card(T(e.Title),Small(Model.States[e.State]),B("复用进度",()=>{selected.Add(e.CopyForEdit());reset=true;}));
            }else{
                var pool=Num("source")==0?options:ReadingList.Books.Where(x=>x.TopicIds.Any(M.Index.ContainsKey)).ToList();
                var list=pool.Where(b=>Has(b.SearchText,Get("q"))&&!selected.Any(s=>s.TextbookId==b.Id)).ToList();
                foreach(var b in Page(list,8)){
                    var saved=b.Record(M);
                    bool course=b.Id=="dsmit"||saved!=null&&saved.Kind!="书籍";
                    Card(T(b.Title+"\n"+b.Authors),Small(b.Focus,172),
                        B("信息",()=>BookInfo(b)),course?Tag("课程 · 按节记录",148):B(saved!=null?"复用进度":"选用",()=>{add(b);reset=true;}));
                }
            }
        },0,"READING PLAN    /    只统计书籍页数，课程可从教材库单独记录",true);
        Set("start",!managing&&plan.State!=0?"1":"");Set("sync",!managing||plan.SyncDirection?"1":"");
    }
    void BookInfo(Textbook b){
        Open("教材信息",()=>{Header(b.Title);Row(T(b.Authors+"    /    "+b.Source),B("打开来源",()=>External(b.Link)));
            foreach(var t in b.Coverage(M))Card(T(t.Name),Tag(t.Branch+"    L"+t.Level));
        });
    }
}
}
