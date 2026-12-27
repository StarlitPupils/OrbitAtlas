using System;
using System.Linq;
using System.Collections.Generic;

namespace Orbit {
internal sealed partial class Workspace {
    void Shelf(int state){
        Open(Model.States[state],()=>{
            var all=M.Shelf(state);
            if(state==0){
                Row(B("待学知识点",Pool),B("按方向学习",Groups),B("下一步推荐",Recommendations,"main"));
                var featured=M.Groups.Where(g=>g.Root!=null).Select(g=>B(g.Name,()=>Group(g))).ToArray();
                if(featured.Length>0)Header("专业方向",featured);
                if(all.Count>2)Row(Tag("推荐显示",142),RatingChoice(false),RatingChoice(true));
            }
            var due=M.Reviews();
            if(due.Count>0)Card(T("到期复习   "+due.Count+" 项     /     "+due[0].Name),B("查看复习清单",()=>Practices(null,true)));
            var books=M.ExpandBooks(all).Where(x=>x.Kind=="书籍").ToList();
            long done=books.Sum(e=>(long)e.Page),total=books.Sum(e=>(long)e.Total);
            Header(all.Count+" 项记录  /  "+books.Count+" 本书  ·  "+done+" / "+total+"\u00a0页",
                B("教材库",()=>Books(null,state)),B("新建书单",()=>Pick("选择学习主题",t=>ChoosePlan(t,false))),
                B("添加记录",()=>Edit(new Entry{State=state}),"main"));
            if(total>0)Row(Bar((double)done/total),Tag(Model.Percent((double)done/total),88));
            var cats=new[]{"全部分类"}.Concat(all.Select(x=>x.Category).Where(x=>!string.IsNullOrEmpty(x)).Distinct()).ToList();
            Search("搜索书名、笔记、计划",Filter("cat","",cats),Filter("lvl","",new[]{"全部难度"}.Concat(Model.Levels).ToArray()),Filter("order","",new[]{"难度升序","难度降序","最新更新","进度优先"}));
            var q=Get("q");int i=Num("cat"),j=Num("lvl"),sort=Num("order");
            Func<Entry,bool> hit=e=>Has(e.Title+" "+e.Note+" "+e.Plan+" "+e.Category+" "+Names(e.Topics),q);
            var filtered=all.Where(e=>(hit(e)||e.IsReadingPlan&&M.BooksFor(e).Any(hit))&&(i==0||i>=cats.Count||cats[i]==e.Category)&&(j==0||j==e.Level+1))
                .OrderBy(e=>sort==1?-e.Level:sort==2?-(e.History.Count==0?0:e.History.Last().Utc.Ticks):sort==3?-e.Progress:e.Level).ToList();
            Row(Small("匹配 "+filtered.Count+" 项"),B("导出进度图",()=>Export("书架",Charts.Books(M,filtered,state))));
            foreach(var item in Page(filtered,7)){
                BookRow(item,false);
                if(item.IsReadingPlan)foreach(var b in M.BooksFor(item))BookRow(b,true);
            }
            if(state==0){
                Header("建议下一步",RatingChoice(false),RatingChoice(true),B("全部推荐",Recommendations),B("路线图",()=>Route()));
                foreach(var d in M.Planner.Board())Suggestion(d,Relative);
            }
        },state==0?100:state==1?106:101,"LIBRARY     /     书单按总页数汇总，每本书独立更新");
    }
    void Pool(){
        Open("待学知识点",()=>{
            Search("搜索待学知识点、分支和任务",Filter("area","",new[]{"全部维度"}.Concat(M.Areas).ToArray()));
            int area=Num("area");
            var list=M.Topics.Where(t=>!M.Done(t)&&Match(t,Get("q"))&&(area==0||t.Area==M.Areas[area-1])).OrderBy(t=>t.Level).ToList();
            Row(Small("由入门到研究级"),B("导出难度排序图",()=>Export("待学难度排序",Charts.Route(M,list,"待学难度排序"))));
            foreach(var t in Page(list,8)){
                TopicRow(t);
                var needs=t.Needs.Where(id=>!M.Graph.Continuous.Contains(id)).ToList();
                Help(needs.Count>0?"待补先修   "+Names(needs):M.Active(t)?"继续学习   "+Model.Percent(M.Progress(t)):"先修已就绪");
            }
        },100);
    }
    void Start(Entry entry){
        Save(data=>{
            foreach(var b in entry.IsReadingPlan?M.BooksFor(entry):new List<Entry>{entry}){
                if(b.State!=0)continue;
                Require(b.Total>0,"请先编辑记录并填写总量");
                var next=b.CopyForEdit();next.State=1;next.RecordChange(b);data.Entries[data.Entries.IndexOf(b)]=next;
            }
        },"已经开始学习");Root();Shelf(1);
    }
    void BookRow(Entry b,bool child){
        var est=ReadingEstimate.For(b,DateTime.UtcNow);
        string progress=b.Total>0?b.Page+" / "+b.Total+" "+b.Unit+"     "+Model.Percent(b.Progress):Model.States[b.State];
        var command=b.IsReadingPlan?B("管理书单",()=>Plan(null,null,b)):B("编辑",()=>Edit(b));
        Card(child?Tag("·",30):null,T(b.Title+"\n"+b.Category+"   ·   L"+b.Level+"   ·   "+Model.States[b.State]+(b.IsReadingPlan?"   /   书单 "+b.BookIds.Count+" 本":"")),
            Tag(progress,245),b.State==0&&(b.Total>0||b.IsReadingPlan)?B("开始学习",()=>Start(b),"main"):null,
            !b.IsReadingPlan&&b.State!=0?B("更新进度",()=>Edit(b,true),"main"):null,command);
        if(b.Total>0)Row(child?Small("",42):null,Bar(b.Progress),Small(b.IsReadingPlan?"按页数汇总":b.ReadCount+" / "+b.Topics.Count+" 个知识点",180));
        if(!b.IsReadingPlan){
            if(b.Kind=="书籍"&&b.State!=0&&!b.Topics.Any(M.Index.ContainsKey))
                Help("未关联知识点，目前只计阅读分。点击「编辑」选择知识点后，可同时计入对应维度。");
            if(est!=null)Row(Tag(est.Duration,275),T(est.Timing),B("更新历史",()=>History(b)));
            if(est==null&&b.History.Count>0)Row(Small("最近更新   "+b.History.Last().LocalTime),B("更新历史",()=>History(b)));
            if(b.IsTextbook&&ReadingList.Find(b.TextbookId)!=null&&Title!="教材详情")Row(B("教材详情",()=>TextPage(ReadingList.Find(b.TextbookId),b.State)),Small(U.Short(Names(b.Topics),74)));
            if(b.History.Count>0&&est!=null)Help("上次记录   "+b.History.Last().LocalTime+"     "+est.Basis);
            if(!child&&Placeholder(b))Row(T(U.Short(Names(b.Topics),78)),B("选择书籍",()=>Plan(null,null,b)));
        }
        var root=b.Topics.Where(M.Index.ContainsKey).Select(id=>M.Index[id].Scope).FirstOrDefault(g=>g!=null);
        if(root!=null)Row(B("查看方向",()=>Group(root)),Small(b.IsReadingPlan&&!b.SyncDirection?"仅同步实际覆盖":"整方向完成后同步 "+root.Members.Length+" 项"));
        if(b.Evidence>0)Help(Model.Evidence[b.Evidence]+"   "+b.EvidenceNote);
        if(!string.IsNullOrEmpty(b.Plan))Help("计划   "+b.Plan);
        if(!string.IsNullOrEmpty(b.Note))Help("笔记   "+b.Note);
    }
    void History(Entry b){
        Open("更新历史",()=>{
            var current=M.Data.Entries.FirstOrDefault(x=>x.Id==b.Id)??b;
            var est=ReadingEstimate.For(current,DateTime.UtcNow);
            if(est!=null){Header(est.Duration,Tag(est.Timing));Help(est.Basis);}
            foreach(var e in Page(current.History.AsEnumerable().Reverse().ToList(),12))
                Card(T(e.LocalTime),Tag(e.Page+" / "+e.Total+" "+e.Unit),Small(Model.States[e.State]+(e.ReadCount.HasValue?"   读过 "+e.ReadCount+" 项":"")));
        },0,b.Title);
    }
    void Books(Topic focus=null,int state=0){
        Open("教材库",()=>{
            var pool=focus!=null?ReadingList.GuidesFor(M,focus):ReadingList.Books.Where(x=>x.TopicIds.Any(M.Index.ContainsKey)).ToList();
            Search("教材名、作者、缩写、学校或方向",Filter("level","",new[]{"全部难度"}.Concat(Model.Levels.Skip(1)).ToArray()),Filter("src","",new[]{"全部来源","高校课程书目","专业参考资料","专业书目"}));
            int level=Num("level"),src=Num("src");
            Row(Filter("area","",new[]{"全部维度"}.Concat(M.Areas).ToArray()),Small("筛选本学科实际覆盖的知识领域"));
            var list=pool.Where(b=>(Num("area")==0||b.Coverage(M).Any(t=>t.Area==M.Areas[Num("area")-1]))&&(level==0||b.Level==level)&&(src==0||b.Origin==new[]{"","高校课程书目","专业参考资料","专业书目"}[src])
                &&(Has(b.SearchText,Get("q"))||b.Coverage(M).Any(t=>Has(t.Name,Get("q"))))).Distinct().ToList();
            Row(Small("共 "+list.Count+" 本 / 门   ·   实际覆盖以所用版本为准"),B("按方向查找",Groups));
            foreach(var book in Page(list,9))TextRow(book,state);
        },105,focus==null?"TEXTBOOKS    /    权威教材与课程参考资料":focus.Name+"    /    推荐读物");
    }
    void TextRow(Textbook book,int state=0){
        var old=book.Record(M);
        Card(T(book.Title+"\n"+book.Authors),Small(book.Origin+"   /   L"+book.Level+"\n"+book.GuideLabel(M),215),
            B("教材详情",()=>TextPage(book,state)),B(old==null?"选用":"已有记录",()=>Edit(old??book.NewEntry(M,state)),old==null?"main":"button"));
    }
    void TextPage(Textbook b,int state){
        Open("教材详情",()=>{
            Header(b.Title);Row(T(b.Authors+"   /   "+b.Source),B("来源页面",()=>External(b.Link)));
            var old=b.Record(M);
            if(old!=null)BookRow(old,false);
            else Row(B("加入未学习",()=>Edit(b.NewEntry(M,0))),B("加入正在学习",()=>Edit(b.NewEntry(M,1)),"main"),B("记录已学习",()=>Edit(b.NewEntry(M,2))));
            foreach(var p in Profiles.Where(x=>x!=P)){
                var related=b.Coverage(p.M);
                if(related.Count>0)Help(p.Name+"    /    "+U.Join(related.Select(x=>x.Name+" · "+p.M.Status(x))));
            }
            if(b.Id=="mobile")Row(B("Android 官方离线同步指南",()=>External("https://developer.android.com/topic/architecture/data-layer/offline-first")));
            Row(Tag("教材覆盖的知识点    /    "+b.Coverage(M).Count));
            foreach(var t in Page(b.Coverage(M)))TopicRow(t);
        },105,b.Subject);
    }
    // Resolve the same page defaults, bounds and completion state for preview and save.
    string ReadProgress(Entry book,int state,bool nested){
        int total=Get("total").Trim()==""?0:Num("total",-1);
        int page=state==0?0:state==2&&Get("page").Trim()==""?total:Num("page",-1);
        if(total<0||((state==1||nested)&&total==0))return "请填写大于 0 的总"+(book.Unit=="页"?"页数":"量");
        if(page<0||page>total)return "当前进度应为 0 到 "+total+" 之间的整数";
        book.Page=page;book.Total=total;book.State=state==1&&page==total?2:state;
        if(book.Kind=="书籍"&&book.Topics.Count>0&&book.Schedule!=null&&
            book.Schedule.Ends.Any(x=>x.Page<=0||x.Page>total))return "请修正超出总页数的知识点终页";
        return null;
    }
    object ProgressPreview(Entry original,Entry draft,int state,bool nested,bool requested){
        var book=draft.CopyForEdit();
        if(book.Kind!="书籍"||book.Topics.Count==0)book.Schedule=null;
        string issue=ReadProgress(book,state,nested);
        double fraction=issue==null?book.Progress:0;
        string headline,detail;
        if(issue!=null){
            headline=requested?"无法预览   ·   "+issue:"进度预览";
            detail=requested?"修改后重新预览，原记录未更改。":"填写总量和当前进度，再点击「预览进度」。";
        }else{
            string unit=book.Unit;
            headline=(requested?"预览 · 未保存":"当前进度")+"     "+Model.Percent(book.Progress);
            if(book.Total>0)headline+="     "+book.Page+" / "+book.Total+" "+unit+"     剩余 "+(book.Total-book.Page)+" "+unit;
            if(book.TracksTopics&&book.Topics.Count>0)headline+="     知识点 "+book.ReadCount+" / "+book.Topics.Count;
            // Forecast one hypothetical update, anchored at the last saved position.
            int at=book.Page;
            book.Page=original.Page;
            var estimate=ReadingEstimate.For(book,DateTime.UtcNow,at);
            if(state==0)detail="未学习的记录按 0 计算。开始阅读后，请切换到「正在学习」。";
            else if(estimate!=null)detail=estimate.Summary+(estimate.Basis==""?"":"\n"+estimate.Basis);
            else detail=book.Total==at?"已完成":"保存记录后更新学习进度。";
        }
        return new{view=View,page=Get("page"),total=Get("total"),headline,detail,fraction,error=issue!=null&&requested?1:0};
    }
    void Edit(Entry original,bool progress=false){
        var existing=M.Data.Entries.FirstOrDefault(x=>x.Id==original.Id);
        var draft=original.CopyForEdit();bool nested=existing!=null&&M.InPlan(existing);
        string[] kinds={"书籍","课程","专题"};
        Open(progress?"更新进度":existing==null?"添加学习记录":"编辑学习记录",()=>{
            string kind=kinds[Num("kind")];int state=Num("state");
            Field("名称","name",draft.Title,"书名、课程或专题");
            Row(Filter("state","状态",Model.States),nested||draft.IsTextbook?Tag(kind,90):Filter("kind","类型",kinds),
                Filter("level","难度",new[]{"自动评估"}.Concat(Model.Levels.Skip(1)).ToArray()));
            Row(Tag(kind=="书籍"?"总页数":"总量",160),Input("total",original.Total==0?"":original.Total.ToString()),Tag("当前进度",96),
                Input("page",original.State==2&&original.Total==0?"":original.Page.ToString(),"已学习留空表示读完"),
                B("预览进度",()=>previewPatch=ProgressPreview(original,draft,state,nested,true)));
            draft.Kind=kind;
            if(draft.Topics.Count>0&&draft.Schedule!=null)M.SetScope(draft,draft.Topics);
            Card(new{kind="preview",data=ProgressPreview(original,draft,state,nested,false)});
            var proposed=BookAdvisor.Suggest(M,Get("name"));var topics=draft.Topics.Where(M.Index.ContainsKey).Select(x=>M.Index[x]).ToList();
            var grade=topics.Any()?topics:proposed;
            Field("分类","cat",original.ManualCategory?original.Category:"","自动分类 · "+BookAdvisor.Category(grade));
            Row(Tag("关联 "+topics.Count+" 项",160),T(U.Short(Names(draft.Topics),60)),B("选择知识点",()=>Scope("关联范围",draft.Topics)),
                draft.IsTextbook?null:B("按名称建议",()=>{
                    var suggestions=BookAdvisor.Suggest(M,Need("name","名称"));
                    if(suggestions.Count==0){Message="没有匹配项，请手动选择知识点";return;}
                    foreach(var t in suggestions)if(!draft.Topics.Contains(t.Id))draft.Topics.Add(t.Id);
                    Message="已加入建议范围，保存前请检查知识点";
                }));
            if(kind=="书籍"&&topics.Count==0)Help("按页数计入阅读分。选择本书覆盖的知识点后，还会计入相应的能力维度。");
            if(topics.Any(t=>t.Scope!=null))Help("已包含整个方向。完成后将同步其子知识点。仅记录本书实际范围时，请取消方向并保留具体子项。");
            if(draft.Topics.Count>0){
                Row(Small("难度初评  L"+grade.Select(t=>t.Level).DefaultIfEmpty().Max()),
                    kind=="书籍"||draft.IsTextbook?B("终页与手动勾选",()=>{
                    draft.Total=Num("total");draft.Page=state==0?0:Num("page");draft.State=state;
                    Checklist(draft);
                }):null);
            }
            Action save=()=>{
                draft.Title=Need("name","名称");Require(draft.Title.Length<=160,"名称限 160 个字");
                string issue=ReadProgress(draft,state,nested);
                Require(issue==null,issue);
                if(topics.Count==0)grade=BookAdvisor.Suggest(M,draft.Title);
                draft.ManualLevel=Num("level")!=0;draft.Level=draft.ManualLevel?Num("level"):grade.Select(t=>t.Level).DefaultIfEmpty().Max();
                draft.ManualCategory=Get("cat").Trim()!="";draft.Category=draft.ManualCategory?Get("cat").Trim():BookAdvisor.Category(grade);
                draft.Plan=Get("plan");draft.Note=Get("note");draft.Evidence=Num("evidence");draft.EvidenceNote=Get("proof");
                Require(draft.Evidence==0||!string.IsNullOrWhiteSpace(draft.EvidenceNote),"请补充验证记录");
                Require(!(nested||draft.IsTextbook)||topics.Count>0,"教材和书单记录需要关联实际知识点");
                Require(!nested||!topics.Any(t=>t.Scope!=null&&!original.Topics.Contains(t.Id)),"请在管理书单中设置整方向同步");
                if(kind!="书籍"||draft.Topics.Count==0)draft.Schedule=null;
                else if(existing==null&&draft.Schedule==null){draft.Schedule=new PageSchedule();M.SetScope(draft,draft.Topics);}
                if(draft.State==0)draft.ReadTopics.Clear();
                draft.RecordChange(existing);
                Save(data=>{if(existing==null)data.Entries.Add(draft.CopyForEdit());else data.Entries[data.Entries.IndexOf(existing)]=draft.CopyForEdit();},"学习记录已保存");
                Back();
            };
            Row(Go("保存记录",save),existing==null?null:B("更新历史",()=>History(existing)),
                existing==null?null:B("删除记录",()=>Confirm("删除记录",original.Title+" 将从本地书架和关联书单移除。",()=>{
                    Save(d=>Model.RemoveEntry(d,existing),"已删除记录");Root();Shelf(original.State);
                }),"warn"));
            Field("学习计划","plan",original.Plan,"目标、顺序和时间安排",true);
            Field("笔记与总结","note",original.Note,"记录理解和疑问",true);
            Row(Filter("evidence","验证方式",Model.Evidence),Input("proof",original.EvidenceNote,"项目链接或验证记录"));
        },0,"READING   /   页码与日期保存在本机，保存后重算进度、能力和推荐",true);
        Set("kind",Math.Max(0,Array.IndexOf(kinds,draft.Kind)).ToString());
        Set("state",draft.State.ToString());Set("level",draft.ManualLevel?draft.Level.ToString():"0");Set("evidence",draft.Evidence.ToString());
        if(original.Kind=="书籍"&&existing==null){draft.Schedule=new PageSchedule();M.SetScope(draft,draft.Topics);}
    }
    void Checklist(Entry draft){
        var copy=draft.CopyForEdit();
        if(copy.Kind=="书籍"&&copy.Schedule==null){
            copy.Schedule=new PageSchedule();M.SetScope(copy,copy.Topics);
        }
        Open("知识点与终页",()=>{
            bool manual=copy.Schedule==null||copy.Schedule.Manual;
            Row(Tag(manual?"手动勾选":"按页推算"),copy.Schedule==null?null:B(manual?"切换自动":"切换手动",()=>copy.ChangeMode(!manual)),
                copy.Schedule==null?null:B("恢复自动",()=>{copy.Schedule.Manual=false;copy.Schedule.Unread.Clear();copy.ReadTopics.Clear();}),
                Go("确认范围",()=>{
                    if(!manual){
                        var ends=new List<TopicEnd>();
                        foreach(var id in copy.Topics){
                            var old=copy.Schedule.Ends.FirstOrDefault(x=>x.Id==id);
                            string value=Get("end"+id,old==null?"":old.Page.ToString());
                            if(string.IsNullOrWhiteSpace(value))continue;
                            int n;Require(int.TryParse(value,out n)&&n>0&&n<=copy.Total,"请将终页设置在本书页数内");
                            ends.Add(new TopicEnd{Id=id,Page=n});
                        }
                        copy.Schedule.Ends=ends;
                    }
                    draft.Schedule=copy.Schedule;draft.ReadTopics=copy.ReadTopics;Back();
                }));
            Help("自动模式按覆盖顺序等分页数。可填写实际章节终页，或逐项手动修正。整方向须读完且所有子项达标。");
            foreach(string id in Page(copy.Topics,10)){
                bool on=copy.TopicDone(id)||copy.ReadTopics.Contains(id);
                var old=manual?null:copy.Schedule.Ends.FirstOrDefault(x=>x.Id==id);
                Card(T(M.Index[id].Name),manual||copy.Schedule.Direction==id?null:Input("end"+id,old==null?"":old.Page.ToString(),"预计终页 "+copy.EndPage(id),223),
                    B(on?"已选 · 已学":"未学",()=>{
                        if(copy.Schedule!=null)copy.SetCheck(id,!on);
                        else if(on)copy.ReadTopics.Remove(id);else copy.ReadTopics.Add(id);
                    },on?"main":"button"));
            }
        });
    }
}
}
