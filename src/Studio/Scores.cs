using System;
using System.Collections.Generic;
using System.Linq;

namespace Orbit {
internal sealed partial class Workspace {
    void Assessment(string area=null,string[] path=null){
        var group=path??new string[0];
        Open(group.LastOrDefault()??area??"能力评估",()=>{
            var axes=M.AbilityAxes(area);
            var summary=area==null?M.Overall(axes):M.Assess(M.Topics.Where(t=>t.Area==area));
            foreach(string key in group){
                var root=axes.FirstOrDefault(x=>x.Name==key);
                if(root!=null&&root.IsGroup){summary=root;axes=root.Children;}
            }
            var nodes=new List<object>();
            for(int i=0;i<axes.Count;i++){
                var a=axes[i];double angle=2*Math.PI*i/axes.Count-Math.PI/2;
                double x=axes.Count<3?210:Math.Abs(Math.Cos(angle))<.1?430:Math.Cos(angle)<0?83:778;
                double y=axes.Count<3?142+i*137:240+Math.Sin(angle)*229;
                nodes.Add(Node(x,y,axes.Count<3?680:239,axes.Count<3?94:60,a.Name,Model.Points(a.Score)+"   /   100",a.IsGroup?3:0,
                    ()=>VisitAxis(area,group,a),a.Score));
            }
            chart=new{type="radar",nodes,width=1100,height=540};
            Row(B("维度明细",()=>AxisDetails(area,group,axes),"main"),B("自测记录",()=>Practices(area)),
                B("到期复习  "+M.Reviews().Count,()=>Practices(area,true)),B("同题校准",()=>Calibration(area)),B("校准历史",CalibrationHistory),
                B("导出能力图",()=>Export("能力图",Charts.Assessment(M,area))),B("打开目录",ExternalCharts));
            Row(Tag((group.LastOrDefault()??area??"综合能力")+"   "+Model.Points(summary.Score)+" / 100",304),
                Small((area==null&&group.Length==0?"阅读 "+Model.Points(summary.ReadingPoints)+" + 知识 "+Model.Points(summary.KnowledgePoints)+"    ":"")+"已学 "+summary.Completed+" / "+summary.Total+"      自测计分覆盖 "+Model.Percent(summary.SampleCoverage)+"      先修缺口 "+summary.Gaps),
                B("评分依据",Sources));
        },108,"ASSESSMENT    /    "+P.Name+"    /    点击维度展开子图和明细");
    }
    void VisitAxis(string area,string[] path,AbilityAxis axis){
        if(axis.IsGroup)Assessment(area,path.Concat(new[]{axis.Name}).ToArray());
        else if(area==null)Assessment(axis.Name);
        else Map(area,axis.Name);
    }
    void AxisDetails(string area,string[] path,List<AbilityAxis> axes){
        Open("维度明细",()=>{
            foreach(var axis in axes){
                Card(T(axis.Name),Tag(Model.Points(axis.Score)+" 分",103),
                    Small("已学 "+axis.Completed+"/"+axis.Total+"   ·   自测覆盖 "+Model.Percent(axis.SampleCoverage)),
                    B(axis.IsGroup||area==null?"打开子图":"思维导图",()=>VisitAxis(area,path,axis)),
                    axis.Next!=null?B("下一步",()=>TopicPage(axis.Next)):null);
                if(area==null&&!axis.IsGroup){
                    foreach(var child in M.AbilityAxes(axis.Name).Where(c=>c.IsGroup))
                        Row(Small("      ·   "+child.Name+"    "+Model.Points(child.Score)+" / 100"),B("查看第三级",()=>Assessment(axis.Name,new[]{child.Name})));
                }
            }
            Header("逐项评分");
            Search("按知识点查找证据",Filter("scoreFilter","",new[]{"全部证据","多教材增益","先修折减","有自测","同题校准"}));
            int filter=Num("scoreFilter");
            var list=M.Topics.Where(t=>{
                if((area!=null&&t.Area!=area)||!Match(t,Get("q")))return false;
                var e=M.EvidenceFor(t);
                return filter==0||filter==1&&!e.Shared&&!e.Calibrated&&e.BookGain>0||
                    filter==2&&!e.Calibrated&&e.BeforeGaps>0&&e.GapDiscount>0||filter==3&&e.Days>0||filter==4&&e.Calibrated;
            }).OrderByDescending(t=>M.EvidenceFor(t).Value).ThenBy(t=>t.Level).ToList();
            foreach(var t in Page(list,10))Card(T(t.Name),Tag("证据  "+Model.Percent(M.EvidenceFor(t).Value),207),B("评分细节",()=>Evidence(t)),B("记录自测",()=>PracticeForm(t)));
        });
    }
    void Evidence(Topic t){
        Open(t.Name,()=>{
            var x=M.EvidenceFor(t);
            Header("知识证据    "+Model.Percent(x.Value),B("自测",()=>PracticeForm(t)),B("查看知识点",()=>TopicPage(t)));
            Row(Tag("计分  "+Model.Points(M.AbilityPoints(x.Value))+" / 100"),
                Small("L"+t.Level+"    /    先修深度 "+M.Graph.Depth[t.Id]+"    /    必要先修 "+t.Needs.Count+" 项"),
                B("跨学科来源",()=>Sharing(t)));
            if(x.Calibrated)Help("同题成绩用于本项计分。下列阅读和自测估分供对照。");
            else if(M.FromDirection(t))Help("整方向同步提供阅读证据。");
            Card(T("阅读证据    "+Model.Percent(x.Reading)+"    /    "+x.BookCount+" 本教材"),Tag("多书增益    "+Model.Percent(x.BookGain)));
            Card(T("难度权重    "+x.Importance.ToString("0.00")+"    /    先修折减    "+Model.Percent(x.GapDiscount)),
                x.GapTopicId!=null&&M.Index.ContainsKey(x.GapTopicId)?B("补足 "+U.Short(M.Index[x.GapTopicId].Name,22),()=>TopicPage(M.Index[x.GapTopicId])):null);
            Row(T("先修折减前   "+Model.Percent(x.BeforeGaps)+"    /    估计   "+Model.Percent(x.Estimate)+(x.Shared?"    ·    含跨学科贡献":"")+(x.Calibrated?"    ·    已同题校准":"")));
            Row(T("有效自测量  "+x.EffectiveCount.ToString("0.0")+"    ·    "+x.Days+" 个自测日"+(x.Days>0?"     建议复习  "+x.ReviewDay.ToString("yyyy-MM-dd"):"")));
            foreach(var m in x.Intervals)Card(T(AssessmentFormat.Modes(m)));
            Help("维度得分 = 100 × 加权平均证据的 0.35 次方。综合分由阅读进度和各维度的知识掌握情况共同决定。");
        });
    }
    void Practices(string area=null,bool due=false){
        Open(due?"到期复习":"自测与复习",()=>{
            Search("查找练习任务",Filter("mode","",new[]{"全部知识点","有自测记录","待初测"}));
            var all=due?M.Reviews():M.Topics.OrderByDescending(t=>M.EvidenceFor(t).Due).ThenByDescending(t=>M.Done(t)).ThenByDescending(t=>M.Active(t)).ToList();
            var list=all.Where(t=>(area==null||t.Area==area)&&Match(t,Get("q"))&&(Num("mode")==0||M.PracticesFor(t).Any()==(Num("mode")==1))).ToList();
            foreach(var t in Page(list,10)){
                var x=M.EvidenceFor(t);
                Card(T(t.Name),Small(x.Days==0?"待自测":x.Days+" 个自测日    ·    "+x.ReviewDay.ToString("yyyy-MM-dd")+" 复习"),B("评分",()=>Evidence(t)),B("记录自测",()=>PracticeForm(t),"main"));
            }
        });
    }
    void PracticeForm(Topic t,Practice previous=null){
        Open(previous==null?"记录自测":"修正自测",()=>{
            Header(t.Name);Row(T(t.Outcome));
            Row(Filter("mode","方式",Practice.Modes),Tag("答对",76),Input("right",previous==null?"":previous.Correct.ToString()),
                Tag("总题数",88),Input("count",previous==null?"":previous.Total.ToString()));
            Field("复盘","note",previous==null?"":previous.Note,"题目来源、核对结果与错因",true);
            Row(Go("保存自测",()=>{
                var x=new Practice{TopicId=t.Id,Note=Get("note"),Mode=Num("mode"),Correct=Num("right",-1),Total=Num("count"),
                    Utc=previous==null?DateTime.UtcNow:previous.Utc};
                Require(!string.IsNullOrWhiteSpace(x.Note),"请写明题目来源与核对结果");
                Require(x.Valid,"请填写有效的答对数和总题数（1–1000 题）");
                Save(d=>{if(previous==null)d.Practices.Add(x);else d.Practices[d.Practices.IndexOf(previous)]=x;},"已更新自测与复习日");Back();
            }));
            if(previous==null){
                foreach(var p in M.PracticesFor(t).OrderByDescending(x=>x.Utc))Card(T(p.Utc.ToLocalTime()+"   ·   "+Practice.Modes[p.Mode]+"   "+p.Correct+" / "+p.Total+"\n"+p.Note),B("修正",()=>PracticeForm(t,p)));
            }
        },108,"PRACTICE     /     请自行核对答案并记录真实结果",true);
        if(previous!=null)Set("mode",previous.Mode.ToString());
    }
    void Calibration(string area){
        if(area==null){Choose("选择校准维度",M.Areas,-1,i=>Calibration(M.Areas[i]));return;}
        var old=M.Data.CurrentMeasure(area);
        var scope=old==null?new List<string>():old.Topics.ToList();
        var prior=M.Data.Measures.LastOrDefault(v=>v.Area==area&&!v.Current);
        var members=M.Topics.Where(t=>t.Area==area).Select(t=>t.Id).ToList();
        Open("同题校准",()=>{
            Header(area,Tag(Measure.Standard,236));
            Field("题集及条件","test",old==null?"":old.Test,"相同题目、相同时间和评分规则");
            Field("个人成绩","own",old==null?"":old.Own.ToString(),"百分制");
            Field("参照成绩","ref",old==null?"":old.Reference.ToString(),"填写可核对的参照成绩");
            Row(B("选择考查范围",()=>Scope("题集范围",scope,area)),B("覆盖整个维度",()=>{scope.Clear();scope.AddRange(members);}),
                prior!=null&&old==null?B("沿用旧题集范围",()=>{scope.Clear();scope.AddRange(prior.Topics.Intersect(members));}):null,
                T("已选 "+scope.Count+" / "+members.Count+" 项"));
            if(scope.Count>0)Help(U.Short(Names(scope),100));
            Row(Go("保存校准",()=>{
                double x,y;Require(scope.Count>0,"请选出实际考查的知识点");
                Require(double.TryParse(Get("own"),out x)&&x>=0&&x<=100,"个人成绩应为 0–100");
                Require(double.TryParse(Get("ref"),out y)&&y>0&&y<=100,"参照成绩应大于 0 且不超过 100");
                var c=new Measure{Own=x,Reference=y,Test=Need("test","题集条件"),Topics=scope};
                Save(d=>d.SetCalibration(area,c),"已校准");Back();
            }),old==null?null:B("清除校准",()=>Confirm("移除校准","保留自测和阅读记录。",()=>{Save(d=>d.SetCalibration(area,null),"已移除");Back();}),"warn"));
        },108,"只有范围内的知识点采用同题结果",true);
    }
    void CalibrationHistory(){
        Open("校准历史",()=>{
            foreach(var v in Page(M.Data.Measures.ToList())){
                Card(T(v.Area+"   /   "+v.Test),Tag(v.Own+" / "+v.Reference),Small(v.Benchmark+(v.Current?"   现行":"   不参与评分")));
                Help("考查 "+v.Topics.Count+" 项   ·   "+U.Join(v.Topics.Select(id=>M.Index.ContainsKey(id)?M.Index[id].Name:id)));
            }
        });
    }
}
}
