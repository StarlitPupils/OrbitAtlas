using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace Orbit {
internal sealed partial class Workspace {
    void SwitchTo(int index){Root();Subject=changeSubject=index;}
    void Templates(){
        Open("学科模板",()=>{
            Header("我的学科",B("创建自定义学科",NewSubject,"main"),B("来源与评分口径",Sources));
            foreach(var profile in Profiles){
                int i=Profiles.IndexOf(profile);var m=profile.M;
                Card(T(profile.Name,"title"),Tag(m.Topics.Count(m.Done)+" / "+m.Topics.Count+"  知识点",217),
                    Small(m.Areas.Length+" 个维度   ·   "+m.Shelf(1).Count+" 项在读",204),B("进入学科",()=>SwitchTo(i)));
                if(profile.Problem!=null)Help(profile.Problem);
            }
        },110,"SUBJECTS    /    各学科共享相关知识，书籍与笔记独立保存");
    }
    void NewSubject(){
        Open("创建自定义学科",()=>{
            Field("学科名称","name");Field("能力维度","areas","理论基础，研究方法，实验实践，综合应用","",true);
            Help("设置 3 至 8 个维度，用中文逗号或换行分隔。每个名称最多 12 个字。");
            Row(Go("创建并进入",()=>{
                string name=Need("name","学科名称");
                Require(name.Length<=45&&!Profiles.Any(p=>p.M.Data.Name==name),"学科已存在或名称过长");
                var dims=Get("areas").Split(',','，','、','\r','\n').Select(x=>x.Trim()).Where(x=>x!="").Distinct().ToList();
                Require(dims.Count>=3&&dims.Count<=8&&dims.All(x=>x.Length<=12),"请填写 3 至 8 个不同维度");
                var data=new Library{Custom=true,Name=name,Dimensions=dims};
                var item=new Profile{Path=Path.Combine(Folder,"subject-"+Guid.NewGuid().ToString("N")+".xml"),M=new Model(data)};
                Repository.Save(data,item.Path);Profiles.Add(item);Link();SwitchTo(Profiles.Count-1);
            }));
        },110,"新学科也可使用阅读计划、能力评估和跨学科关联",true);
    }
    bool Match(Topic t,string key){
        return Has(t.Name+" "+t.Area+" "+t.Branch+" "+t.Outcome+" "+t.PaperId+" "+t.Id,key)||
            t.Scope!=null&&t.Scope.Matches(key)||t.Parents.Any(g=>g.Matches(key));
    }
    string Names(IEnumerable<string> ids){return U.Join(ids.Where(M.Index.ContainsKey).Select(id=>M.Index[id].Name));}
    void Pick(string title,Action<Topic> picked,Model source=null){
        var m=source??M;
        Open(title,()=>{
            Search("查找知识点、专业方向或任务",Filter("area","",new[]{"全部维度"}.Concat(m.Areas).ToArray()));
            var q=Get("q");int i=Num("area");
            var list=m.Topics.Where(t=>(i==0||m.Areas[i-1]==t.Area)&&Match(t,q)).OrderByDescending(t=>t.Name==q||t.Scope!=null&&t.Scope.Exact(q)).ThenBy(t=>t.Level).ToList();
            foreach(var t in Page(list))Card(T(t.Name),Small(t.Area+"  /  "+t.Branch),Tag("L"+t.Level,50),B("选择",()=>{Back();picked(t);}));
        });
    }
    void Scope(string title,List<string> selected,string area=null){
        var ids=new List<string>(selected);
        Open(title,()=>{
            Search("输入名称或分支",Switch("仅看已选","chosen"),B("确认范围  ·  "+ids.Count,()=>{selected.Clear();selected.AddRange(ids);Back();},"main"));
            var all=M.Topics.Where(t=>(area==null||t.Area==area)&&(!Flag("chosen")||ids.Contains(t.Id))&&Match(t,Get("q"))).OrderByDescending(t=>t.Name==Get("q")).ToList();
            Row(B("全选匹配",()=>{foreach(var t in all)if(!ids.Contains(t.Id))ids.Add(t.Id);}),
                B("清空匹配",()=>ids.RemoveAll(x=>all.Any(t=>t.Id==x))),Small("选中整个方向会在完成后同步所属子项。请按实际覆盖范围选择。"));
            foreach(var t in Page(all,12)){
                bool yes=ids.Contains(t.Id);
                Card(T(t.Name),Small(t.Branch+"   /   L"+t.Level),B(yes?"已选择":"添加",()=>{
                    if(yes){
                        ids.Remove(t.Id);
                        foreach(var p in t.Parents)if(p.Root!=null)ids.Remove(p.Root.Id);
                    }else ids.Add(t.Id);
                },yes?"main":"button"));
            }
        },0,"勾选后点击确认范围，返回可放弃本次选择");
    }
    void Catalog(){
        Open("知识点",()=>{
            Search("搜索知识点、英文名称或学习任务",B("专业方向",()=>Groups()),B("添加知识点",NewTopic,"main"));
            Row(Filter("area","",new[]{"全部维度"}.Concat(M.Areas).ToArray()),Filter("level","",new[]{"全部难度"}.Concat(Model.Levels.Skip(1)).ToArray()),
                Filter("stage","",new[]{"全部阶段"}.Concat(Model.Stages).Concat(new[]{"研究选读","未分级"}).ToArray()),Filter("state","",new[]{"所有进度","未学","在学","已学"}),
                Filter("sort","",new[]{"难度升序","难度降序","按专业分支","按学习进度","先修层级","最新公告"}),Switch("前沿成果","frontier"));
            if(fetching.ContainsKey(P))poll=Bind(()=>{});
            if(P.Feed!=null)Row(Small(fetching.ContainsKey(P)?"正在同步研究公告…":P.Problem!=""&&P.Problem!=null?P.Problem:
                P.Bulletin.CheckedUtc.Year<2000?"可联网获取研究公告，每 15 分钟自动检查":"上次检查   "+P.Bulletin.CheckedUtc.ToLocalTime()+"   ·   "+P.Papers.Count+" 项"),
                B("刷新前沿",()=>Fetch(P)),B("更新列表",Restart));
            var q=Get("q");int area=Num("area"),level=Num("level"),stage=Num("stage"),state=Num("state"),sort=Num("sort");
            var list=M.Topics.Where(t=>Match(t,q)&&(!Flag("frontier")||t.PaperId!=null)&&(area==0||t.Area==M.Areas[area-1])&&
                (level==0||t.Level==level)&&(stage==0||t.StageName==Model.Stages.Concat(new[]{"研究选读","未分级"}).ElementAt(stage-1))&&
                (state==0||(M.Done(t)?3:M.Active(t)?2:1)==state)).ToList();
            var sorted=list.OrderByDescending(t=>q!=""&&(t.Name==q||t.Scope!=null&&t.Scope.Exact(q)))
                .ThenBy(t=>sort==2?t.Area+" "+t.Branch:"").ThenByDescending(t=>sort==5?t.Announced:"").ThenBy(t=>sort==4?M.Graph.Depth[t.Id]:sort==3?-M.Progress(t):sort==1?-t.Level:t.Level).ToList();
            Row(Tag("匹配 "+list.Count+" 项     /     已学 "+list.Count(M.Done)),B("导出目录",()=>Export("知识点",Charts.Route(M,sorted,"知识点目录"))));
            foreach(var t in Page(sorted,12))TopicRow(t);
        },102,"KNOWLEDGE    /    按专业方向、学习阶段和难度探索");
    }
    void TopicRow(Topic t){
        Card(T(t.Name),Small(t.Branch+"    /    "+t.StageName,238),Tag("L"+t.Level+"   ·   "+M.Status(t),156),B("详情",()=>TopicPage(t)),B("设为下一步",()=>ChoosePlan(t,true)));
    }
    void NewTopic(){
        var needs=new List<string>();var helpers=new List<string>();
        Open("添加知识点",()=>{
            Field("名称","name");Field("专业分支","branch","","例如  图形 / 渲染");
            Row(Filter("area","维度",M.Areas),Filter("level","难度",Model.Levels.Skip(1).ToArray()),Filter("stage","阶段",Model.Stages));
            Field("验证任务","task","","用什么任务检验掌握程度？",true);
            Row(B("必要先修",()=>Scope("选择必要先修",needs)),T(Names(needs)));
            Row(B("辅助知识",()=>Scope("选择辅助知识",helpers)),T(Names(helpers)));
            Row(Go("保存知识点",()=>{
                var t=new Topic{Id="u"+Guid.NewGuid().ToString("N"),Name=Need("name","知识点名称"),Area=M.Areas[Num("area")],
                    Branch=Need("branch","分支"),Level=Num("level")+1,Stage=Model.Stages[Num("stage")],Outcome=Need("task","验证任务"),
                    Needs=needs,Helpful=helpers.Except(needs).ToList()};
                Require(!M.Topics.Any(x=>x.Name==t.Name&&x.Branch==t.Branch&&x.Area==t.Area),"本分支已有同名知识点");
                Save(d=>d.Extra.Add(t),"知识点已加入路线图");Back();
            }));
        },102,"新的知识点将参与路线规划、学科推荐与评估",true);
    }
    void Groups(){
        Open("专业方向",()=>{
            Search("查找分布式系统、概率与统计、Android 等方向");
            var groups=M.Groups.Where(g=>g.Matches(Get("q"))||g.Members.Any(t=>Has(t.Name,Get("q")))).OrderByDescending(g=>g.Root!=null).ToList();
            foreach(var g in Page(groups))Card(T(g.Name),Small(g.Area),Tag(g.Members.Count(M.Done)+" / "+g.Members.Length+" 项",142),
                B("展开方向",()=>Group(g)),B("新建书单",()=>Plan(g.Root,g)));
        },102);
    }
    void Group(StudyGroup g){
        Open(g.Name,()=>{
            Header(g.Area,B("新建书单",()=>Plan(g.Root,g),"main"),B("添加学习记录",()=>Edit(new Entry{Title=g.Name,State=1,
                Topics=g.Root!=null?new List<string>{g.Root.Id}:g.Members.Select(t=>t.Id).ToList(),Category=g.Area})));
            if(g.Root!=null){
                Row(B("方向详情",()=>TopicPage(g.Root)),B("权威教材",()=>Books(g.Root)),B("整方向学习计划",()=>ChoosePlan(g.Root,true)),
                    M.Done(g.Root)?null:B("记录整方向已学",()=>Edit(new Entry{Title=g.Name,Kind="专题",State=2,
                        Topics=new List<string>{g.Root.Id},Category=g.Area,Level=g.Root.Level})));
                if(g.Root.Id==Model.AndroidDirectionId)Row(B("Android 官方入门课",()=>External("https://developer.android.com/courses/android-basics-compose/course")),
                    B("离线同步指南",()=>External("https://developer.android.com/topic/architecture/data-layer/offline-first")));
                Help("完成整个方向后，所属子知识点会同步更新。调整或撤销来源记录可重新计算。");
            }
            foreach(var section in g.Sections)Card(T(section.Name),Tag(section.Members.Count(M.Done)+" / "+section.Members.Length),B("查看子方向",()=>Group(section)));
            foreach(var t in Page(g.Members.ToList()))TopicRow(t);
        });
    }
    void TopicPage(Topic original){
        Open(original.Name,()=>{
            var t=M.Index[original.Id];var ev=M.EvidenceFor(t);
            Header(t.Area+"   /   "+t.Branch,Tag(t.StageName+"     L"+t.Level+"    "+M.Status(t),268));
            Row(T(t.Outcome));
            Row(B("设为下一步",()=>ChoosePlan(t,true),"main"),B("推荐教材",()=>Books(t)),
                B("添加记录",()=>Edit(new Entry{Title=t.Name,State=1,Category=t.Area,Level=t.Level,Topics=new List<string>{t.Id}})),
                B("自测与复习",()=>PracticeForm(t)),B("思维导图",()=>Map(null,null,t.Id)),t.Scope==null?null:B("子方向",()=>Group(t.Scope)));
            if(t.PaperId!=null)Row(T(t.Announced+"    /    v"+t.Revision),B("打开论文",()=>External(Frontier.ArticleUrl(t))));
            var d=M.Planner.Get(t);
            if(d!=null)Card(T(d.Ready?"必要先修已满足":"尚缺 "+d.Missing.Count+" 项先修"),Tag("推荐度  "+d.Percent(false,true),202),B("推荐依据",()=>Explain(d)));
            Row(Tag("先修与辅助知识"));
            foreach(var id in t.Needs.Concat(t.Helpful).Where(M.Index.ContainsKey)){
                var k=M.Index[id];Card(T(k.Name),Small(t.Needs.Contains(id)?"必要先修":"辅助知识"),Tag(M.Status(k),125),B("查看",()=>TopicPage(k)));
            }
            if(t.Needs.Count+t.Helpful.Count==0)Help("可直接开始。");
            Card(T("知识证据   "+Model.Percent(ev.Value)+"    ·    难度权重 "+ev.Importance.ToString("0.00")),B("评分详情",()=>Evidence(t)),B("跨学科来源",()=>Sharing(t)));
            foreach(var entry in M.For(t))BookRow(entry,false);
            foreach(var g in t.Parents)Row(B("所属方向   "+g.Name,()=>Group(g)));
            foreach(var b in ReadingList.For(M,t).Take(3))TextRow(b);
        });
    }
}
}
