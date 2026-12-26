using System;
using System.Windows;
using System.Linq;
using System.IO;
using System.Collections.Generic;

namespace Orbit {
internal sealed partial class Workspace {
    void Export(string label,Plot plot){
        Directory.CreateDirectory(ChartsPath);
        string stem=label+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
        string file=stem+".svg";
        for(int i=2;File.Exists(Path.Combine(ChartsPath,file));i++)file=stem+"-"+i+".svg";
        plot.Save(Path.Combine(ChartsPath,file));Message="已导出至图片 / OrbitAtlas图表 / "+file;
    }
    object Node(double x,double y,double w,double h,string title,string sub,int style,Action go=null,double score=0){
        return new{x,y,w,h,title,sub,style,id=go==null?0:Bind(go),score};
    }
    object Edge(int style,params Point[] pts){return new{style,points=pts.SelectMany(p=>new[]{p.X,p.Y}).ToArray()};}
    void Route(string area=null,int depth=-1,bool detail=false){
        Open(area==null?"专业路线图":area+"   /   先修路径",()=>{
            int i=Num("area");string a=i>0?M.Areas[i-1]:null;
            bool overview=!Flag("expanded");int layer=Num("layer",-1);
            var data=new RouteDiagram(M,M.Graph,a,layer,!Flag("hide"),overview,Flag("links"));
            Row(B("思维导图",()=>Map()),B("下一步推荐",Recommendations,"main"),B("知识点定位",()=>Pick("定位到路线",t=>Route(t.Area,M.Graph.Depth[t.Id],true))),
                B("添加知识点",NewTopic),B("导出路线",()=>Export("路线图",data.Export(P.Name))),B("知识点全图",()=>Export("路线全图",new RouteDiagram(M,M.Graph,null,-1,true,false,true).Export(P.Name))),B("查看导出",ExternalCharts));
            Row(B(a==null?"全部维度  >":a+"  >",()=>Choose("按维度查看路线",new[]{"全部维度"}.Concat(M.Areas).ToArray(),i,k=>{Set("area",k.ToString());Set("layer","-1");})),
                Switch("逐项展开","expanded"),Switch("全部连线","links"),Switch("隐藏辅助","hide"),
                layer>=0?B("取消层级筛选",()=>Set("layer","-1")):Small("青色贯通   /   金色断点   /   虚线辅助"));
            var nodes=new List<object>();
            foreach(var col in data.Columns)nodes.Add(Node(col.Value,2,RouteDiagram.CardWidth,39,col.Key==0?"起点":"先修层 "+col.Key,"",4));
            foreach(var n in data.Stations){
                var station=n;
                nodes.Add(Node(n.X,n.Y,RouteDiagram.CardWidth,RouteDiagram.CardHeight,n.Title,n.Caption,n.Lit>0?1:n.Done>0?2:0,()=>{
                    if(overview&&station.Topics.Count>1)Route(station.Area,station.Layer,true);
                    else TopicPage(station.Topics.First());
                }));
            }
            chart=new{type="route",width=data.Width,height=data.Height,nodes,
                links=data.Connections.Select(e=>Edge(e.Lit>0?2:e.Helpful?0:1,e.Controls(0))).ToList()};
        },103,"PATHWAYS     /     先修关系由左向右推进，点击节点可展开，滚轮缩放");
        Set("area",(Array.IndexOf(M.Areas,area)+1).ToString());Set("layer",depth.ToString());Set("expanded",detail?"1":"");
    }
    void ExternalCharts(){Directory.CreateDirectory(ChartsPath);External(ChartsPath);}
    void Map(string area=null,string branch=null,string id=null){
        Open(id!=null?M.Index[id].Name:branch??area??"学科思维导图",()=>{
            var map=MindMap.Around(M,area,branch,id);
            map.Arrange(1112,553);
            Row(B("学科全景",()=>Map()),B("搜索定位",()=>Pick("查找知识点",t=>Map(null,null,t.Id))),
                B("导出此图",()=>Export("思维导图",map.Export("思维导图",P.Name))),B("导出全图",()=>Export("完整思维导图",Charts.Tree(M))),
                B("查看导出",ExternalCharts));
            Row(Small("从中心向两侧展开，点击知识点探索先修与后续内容。"),id!=null?B("知识点详情",()=>TopicPage(M.Index[id]),"main"):null);
            var nodes=new List<object>();var paths=new List<object>();
            foreach(var n in map.Nodes){
                var item=n;
                nodes.Add(Node(n.X,n.Y,n.Width,n.Height,n.Title,n.Caption,n.Center?3:n.Id!=null&&M.Done(M.Index[n.Id])?1:0,()=>{
                    if(item.Center&&item.Id!=null)TopicPage(M.Index[item.Id]);
                    else if(item.Center)Back();
                    else Map(item.Area,item.Branch,item.Id);
                }));
            }
            foreach(var e in map.Edges){
                var a=e.Start;var b=e.End;double x=(a.X+b.X)/2;
                paths.Add(Edge(e.Dashed?0:1,a,new Point(x,a.Y),new Point(x,b.Y),b));
            }
            chart=new{type="map",width=map.Width,height=map.Height,nodes,links=paths};
        },103,"MIND MAP     /     "+(area??P.Name)+"    "+branch);
    }
    void Recommendations(){
        Open("下一步推荐",()=>{
            var board=M.Planner.Board();bool relative=Relative;
            Row(RatingChoice(false),RatingChoice(true),B("调整权重",Weights),B("自选目标",()=>Pick("自选目标",t=>ChoosePlan(t,true))),
                B("导出推荐",()=>Export("学习推荐",Charts.Recommendations(M,board,relative))),B("查看导出",ExternalCharts));
            string goal=M.Planner.FocusId;
            var current=board.FirstOrDefault(d=>d.Target.Id==goal);
            Header(goal==null?"尚未指定目标":"目标 · "+M.Index[goal].Name,
                current==null?null:B("目标依据",()=>Explain(current)),
                goal!=null?B("清除目标",()=>Save(d=>d.FocusTopicId="","已清除目标")):null);
            Help(relative?"基础和目标加权分别按照当前推荐列表归一化。":"每项独立计算，100% 表示最推荐。优先检查必要先修，所选目标及其路径单独加权。");
            foreach(var d in board)Suggestion(d,relative);
            if(board.Count==0)Help("本学科没有待学习知识点。可在目录中添加知识点或复习。");
        },103,"RECOMMENDATIONS    /    "+M.Planner.Rhythm.Title);
    }
    void Suggestion(Direction d,bool relative){
        var t=d.Target;var b=ReadingList.For(M,t).FirstOrDefault();
        Card(T(t.Name+"    ·    L"+t.Level+"\n"+(d.Ready?"先修已满足":"先学 "+(d.FirstStep??t).Name+"   ·   尚缺 "+d.Missing.Count+" 项")),
            Tag("基础 "+d.Percent(relative,false)+"    /    目标 "+d.Percent(relative,true),289),B("依据",()=>Explain(d)),B("设为下一步",()=>ChoosePlan(t,true),"main"));
        if(b!=null)Row(Small(b.Title+"    /    "+b.Authors),B("教材详情",()=>TextPage(b,0)));
    }
    void Explain(Direction d){
        Open(d.Target.Name,()=>{
            Header("独立推荐度    "+d.Percent(false,true),B("知识点详情",()=>TopicPage(d.Target)),B("选择书籍",()=>ChoosePlan(d.Target,true),"main"));
            var shared=M.Shared(d.Target);
            Row(T("相关先修   "+d.RequiredCount+" 项    /    目标关联   "+Model.Percent(d.Affinity)),
                B("跨学科依据",()=>Sharing(d.Target)));
            if(shared.Goal!=null)Card(T("可支持 "+Owner(shared.Goal.Destination).Name+"   ·   "+shared.Goal.Target.Name),
                B("查看贡献",()=>ConnectionDetails(shared.Goal)));
            Row(T("必要先修    "+(d.Target.Needs.Count==0?"无":Names(d.Target.Needs))));
            Row(T("辅助知识    "+Names(d.Target.Helpful)));
            Row(Tag("待补齐    "+(d.Ready?"先修已满足":U.Join(d.Missing.Select(x=>x.Name)))),!d.Ready&&d.FirstStep!=null?B("第一步",()=>TopicPage(d.FirstStep)):null);
            foreach(var missed in d.Missing.OrderBy(t=>M.Graph.Depth[t.Id]).Take(12))
                Row(Tag("先修层 "+M.Graph.Depth[missed.Id],139),T(missed.Name),B("查看先修",()=>TopicPage(missed)));
            for(int i=0;i<d.Factors.Length;i++){
                Row(T(StudyRhythm.Labels[i],"text",170),Bar(d.Factors[i]),Tag(StudyRhythm.Percent(d.Factors[i]),102),Small("权重 "+d.Rhythm.Weights[i]+"%",114));
            }
            Help(d.Rhythm.Timing+"   "+d.Rhythm.Advice);
            foreach(var b in ReadingList.GuidesFor(M,d.Target))TextRow(b);
        },103,"RECOMMENDATION    /    先修约束与目标关联会进一步调整加权结果");
    }
    void Weights(){
        Open("学科推荐权重",()=>{
            var r=M.Planner.Rhythm;Help(r.Timing+"   "+r.Advice);
            for(int i=0;i<r.Weights.Count;i++)Row(Tag(StudyRhythm.Labels[i],206),Input("w"+i,r.Weights[i].ToString()),Small("默认   "+r.Defaults[i]+"%",169));
            Row(Go("保存权重",()=>{
                var nums=Enumerable.Range(0,r.Weights.Count).Select(i=>Num("w"+i,-1)).ToList();
                Require(StudyRhythm.Valid(nums),"各项为 0 到 100 的整数，合计须为 100");
                Save(x=>x.RecommendationWeights=nums,"权重已保存");Back();
            }),B("恢复学科默认值",()=>{Save(x=>x.RecommendationWeights.Clear(),"已恢复默认权重");Back();}));
        },103,"各项合计 100%，先修约束始终有效",true);
    }
}
}
