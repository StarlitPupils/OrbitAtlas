using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Orbit {
// Fit a multinomial Naive Bayes classifier to this subject's labeled
// curriculum. Retrieval then ranks matching topics, keeping prerequisites
// and the learner's existing plan separate from the text similarity score.
internal sealed class LocalGuide {
    sealed class Row {
        internal Topic Topic;
        internal string Title;
        internal HashSet<string> Words;
    }
    sealed class ClassCounts {
        internal int Mass,Count;
        internal readonly Dictionary<string,int> Frequencies=new Dictionary<string,int>();
    }
    readonly Model model;
    readonly List<Row> rows=new List<Row>();
    readonly Dictionary<string,ClassCounts> classes=new Dictionary<string,ClassCounts>();
    readonly Dictionary<string,int> frequency=new Dictionary<string,int>();
    static readonly Regex Parts=new Regex(@"[a-z0-9+#.]+|[\u3400-\u9fff]+",RegexOptions.CultureInvariant);
    static IEnumerable<string> Words(string source){
        foreach(Match part in Parts.Matches(source.ToLowerInvariant())){
            string s=part.Value;
            if(s[0]<128){yield return s;continue;}
            for(int i=0;i+1<s.Length;i++)yield return s.Substring(i,2);
        }
    }
    static int Get(Dictionary<string,int> counts,string word){
        int result;return counts.TryGetValue(word,out result)?result:0;
    }
    internal LocalGuide(Model m){
        model=m;
        var titles=ReadingList.Books.SelectMany(b=>b.TopicIds.Select(id=>new{id,b.Title,b.Subject})).ToLookup(x=>x.id);
        foreach(var t in m.Topics){
            string aliases=string.Join(" ",titles[t.Id].Select(x=>x.Title+" "+x.Subject));
            var words=new HashSet<string>(Words(t.Name+" "+t.Branch+" "+t.Area+" "+t.Outcome+" "+aliases));
            var row=new Row{Topic=t,Title=t.Name.ToLowerInvariant(),Words=words};
            rows.Add(row);
            ClassCounts area;
            if(!classes.TryGetValue(t.Area,out area))classes[t.Area]=area=new ClassCounts();
            area.Count++;
            foreach(string w in words){
                frequency[w]=1+Get(frequency,w);
                area.Frequencies[w]=1+Get(area.Frequencies,w);
                area.Mass++;
            }
        }
    }
    internal Topic[] Find(string input){
        string question=(input??"").Trim().ToLowerInvariant();
        if(question.Length>160)question=question.Substring(0,160);
        if(question.Length==0||question=="下一步学什么")return model.Planner.Board().Select(d=>d.Target).ToArray();
        if(question=="复习薄弱项")return model.Topics.Where(t=>model.Done(t)||model.Active(t)||model.PracticesFor(t).Any())
            .OrderBy(t=>model.EvidenceFor(t).Value).ThenBy(t=>t.Level).Take(6).ToArray();
        var terms=Words(question).Distinct().Where(frequency.ContainsKey).ToArray();
        if(rows.Count==0)return new Topic[0];
        var likelihood=classes.ToDictionary(p=>p.Key,p=>Math.Log((p.Value.Count+1.0)/(rows.Count+classes.Count))+
            terms.Sum(w=>Math.Log((Get(p.Value.Frequencies,w)+1.0)/(p.Value.Mass+frequency.Count))));
        double best=likelihood.Values.Max();
        var scores=model.Planner.Scores.ToDictionary(d=>d.Target.Id);
        var results=rows.Select(row=>{
            var t=row.Topic;
            double direct=question.Contains(row.Title)?8+Math.Min(row.Title.Length,20):row.Title.Contains(question)?7:0;
            double similarity=terms.Where(row.Words.Contains).Sum(w=>Math.Log(1.0+rows.Count/(double)frequency[w]));
            if(direct==0&&similarity==0)return new{topic=t,rank=0.0};
            Direction next;
            double fit=scores.TryGetValue(t.Id,out next)?next.PlanFit/100.0:0;
            double rank=direct+similarity/Math.Sqrt(1+row.Words.Count/60.0)+2*Math.Exp(likelihood[t.Area]-best)+fit;
            return new{topic=t,rank};
        });
        return results.Where(x=>x.rank>0).OrderByDescending(x=>x.rank).ThenBy(x=>x.topic.Level)
            .ThenBy(x=>x.topic.Id,StringComparer.Ordinal).Take(6).Select(x=>x.topic).ToArray();
    }
    internal static object Describe(Model m,Topic t,Direction d){
        var book=ReadingList.For(m,t).FirstOrDefault();
        bool done=m.Done(t);
        return new {
            id=t.Id,name=t.Name,area=t.Area,branch=t.Branch,level=t.Level,task=t.Outcome??"",
            fit=d==null?0:Math.Round(d.PlanFit,1),share=d==null?0:d.AfterTenths/10.0,done,
            book=book==null?"":book.Title,source=book==null?"":book.Authors,
            first=d==null||d.FirstStep==null?t.Id:d.FirstStep.Id,
            advice=done?"已经学过，可用闭卷自测检查掌握情况":
                d!=null&&!d.Ready&&d.FirstStep!=null?"先学「"+d.FirstStep.Name+"」，尚缺 "+d.Missing.Count+" 项先修":
                m.Active(t)?"正在学习，建议继续上次的学习任务":
                t.Needs.Count==0?"没有必修前置，可从本主题直接开始":"必要先修已满足，可以开始学习",
            needs=string.Join("、",t.Needs.Where(m.Index.ContainsKey).Select(id=>m.Index[id].Name))
        };
    }
    internal static object[] Describe(Model m,IEnumerable<Topic> topics){
        var items=topics.ToList();
        var ids=new HashSet<string>(items.Select(t=>t.Id));
        var group=m.Planner.Scores.Where(d=>ids.Contains(d.Target.Id)&&!m.Done(d.Target)).Select(d=>d.Snapshot()).ToList();
        StudyPlanner.Normalize(group,true);
        var scores=group.ToDictionary(d=>d.Target.Id);
        return items.Select(t=>Describe(m,t,scores.ContainsKey(t.Id)?scores[t.Id]:null)).ToArray();
    }
    internal static object Snapshot(Model m,string name,DateTime now){
        var axes=m.AbilityAxes();
        var board=m.Planner.Board();
        var active=m.Data.Entries.Where(e=>!e.IsReadingPlan&&e.State==1).OrderByDescending(e=>
            e.History.Count>0?e.History.Last().Utc:DateTime.MinValue).ToList();
        var perArea=axes.Select(axis=>{
            var names=new HashSet<string>(axis.Leaves().Select(a=>a.Name));
            var pick=m.Planner.Scores.Where(d=>names.Contains(d.Target.Area)).OrderByDescending(d=>d.Ready).ThenByDescending(d=>d.PlanFit).FirstOrDefault();
            return pick==null?null:pick.Snapshot();
        }).ToList();
        StudyPlanner.Normalize(perArea.Where(d=>d!=null).ToList(),true);
        var areas=axes.Select((axis,i)=>{
            var pick=perArea[i];
            return new {name=axis.Name,score=axis.Score,points=Model.Points(axis.Score),done=axis.Completed,total=axis.Total,
                pick=pick==null?null:Describe(m,pick.Target,pick)};
        }).ToArray();
        var books=active.Select(e=>{
            var estimate=ReadingEstimate.For(e,now);
            return new {id=e.Id,name=e.Title,unit=e.Unit,page=e.Page,total=e.Total,progress=Model.Percent(e.Progress),category=e.Category,
                duration=estimate==null?"":estimate.Duration,timing=estimate==null?"":estimate.Timing,
                basis=estimate==null?"":estimate.Basis,
                stamp=e.History.Count==0?"":e.History.Last().LocalTime};
        }).ToArray();
        var overall=m.Overall(axes);
        return new {name,areas,books,planned=m.Shelf(0).Count(),reading=m.Shelf(1).Count(),finished=m.Shelf(2).Count(),total=m.Topics.Count,done=m.Topics.Count(m.Done),active=m.Topics.Count(m.Active),
            score=overall.Score,points=Model.Points(overall.Score),readingPoints=Model.Points(overall.ReadingPoints),
            knowledgePoints=Model.Points(overall.KnowledgePoints),picks=board.Select(d=>Describe(m,d.Target,d)).ToArray()};
    }
}
}
