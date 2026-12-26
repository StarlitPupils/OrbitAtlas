using System;
using System.Linq;
using System.Collections.Generic;

namespace Orbit {
public class Direction {
    public Topic Target, FirstStep, Weakest;
    public int RequiredCount;
    public double WeakestCredit;
    public StudyRhythm Rhythm {get;internal set;}
    public double[] Factors {get{return new[]{Readiness,LevelFit,Momentum,Relatedness,Compactness,Support,Unlock};}}
    public double RawFit {get{return Factors.Select((v,i)=>v*Rhythm.Weights[i]).Sum();}}
    public string Percent(bool normalized,bool withGoal){
        if(normalized)return withGoal?After:Before;
        return (withGoal?PlanFit:BaseFit).ToString("0.0")+"%";
    }
    internal Direction Snapshot(){return (Direction)MemberwiseClone();}
    public List<Topic> Missing;
    public double Readiness, LevelFit, Momentum, Relatedness, Compactness, Support, Unlock;
    public double BaseFit, PlanFit, Affinity;
    public int BeforeTenths, AfterTenths;
    public bool Ready { get { return Missing.Count==0; } }
    public string Before { get { return (BeforeTenths/10.0).ToString("0.0")+"%"; } }
    public string After { get { return (AfterTenths/10.0).ToString("0.0")+"%"; } }
}

// A deterministic graph heuristic. Cross-subject links never bypass required prerequisites.
public sealed class StudyPlanner {
    readonly Model model;
    public readonly StudyRhythm Rhythm;
    internal readonly DateTime Day=DateTime.Today;
    readonly Dictionary<string,double> progress, familiarity;
    readonly Dictionary<string,List<string>> neighbors;
    readonly Dictionary<string,int> distanceFromLearning;
    readonly ILookup<string,Topic> children;
    readonly Dictionary<string,Direction> scores=new Dictionary<string,Direction>();
    readonly Dictionary<string,int> focusPath;
    public readonly string FocusId;
    public IEnumerable<Direction> Scores { get { return scores.Values; } }

    public StudyPlanner(Model m) {
        model=m;Rhythm=new StudyRhythm(m.Data);
        progress=m.Topics.ToDictionary(t=>t.Id,m.Progress);
        familiarity=m.Topics.ToDictionary(t=>t.Id,t=>.45*progress[t.Id]+.55*m.EvidenceFor(t).Value);
        children=m.Topics.SelectMany(t=>t.Needs.Select(id=>new {id,t})).ToLookup(p=>p.id,p=>p.t);
        neighbors=m.Topics.ToDictionary(t=>t.Id,t=>new List<string>());
        foreach(var t in m.Topics){
            foreach(var id in t.Needs.Concat(t.Helpful).Distinct()){
                if(!neighbors.ContainsKey(id))continue;
                neighbors[t.Id].Add(id);
                neighbors[id].Add(t.Id);
            }
        }
        distanceFromLearning=Distances(familiarity.Where(p=>p.Value>0).Select(p=>p.Key),id=>neighbors[id]);
        Topic goal;
        FocusId=m.Data.FocusTopicId!=null&&m.Index.TryGetValue(m.Data.FocusTopicId,out goal)&&!m.Done(goal)?goal.Id:null;
        focusPath=FocusId==null?new Dictionary<string,int>():UnmetChain(FocusId);
        var dates=DateTime.UtcNow;
        foreach(var t in m.Topics.Where(t=>!m.Done(t))){
            var d=Evaluate(t,dates);
            scores.Add(t.Id,d);
        }
        foreach(var d in scores.Values){
            d.FirstStep=d.Ready?d.Target:d.Missing.Select(t=>scores[t.Id]).Where(a=>a.Ready)
                .OrderByDescending(a=>a.PlanFit).ThenBy(a=>a.Target.Level).ThenBy(a=>a.Target.Id,StringComparer.Ordinal)
                .Select(a=>a.Target).FirstOrDefault();
        }
    }

    static Dictionary<string,int> Distances(IEnumerable<string> starts,Func<string,IEnumerable<string>> edges){
        var result=new Dictionary<string,int>();
        var queue=new Queue<string>();
        foreach(var id in starts.Distinct()){queue.Enqueue(id);result[id]=0;}
        while(queue.Count>0){
            string current=queue.Dequeue();
            foreach(var next in edges(current)){
                if(result.ContainsKey(next))continue;
                result[next]=result[current]+1;queue.Enqueue(next);
            }
        }
        return result;
    }

    Dictionary<string,int> UnmetChain(string id){
        return Distances(new[]{id},v=>model.Index[v].Needs.Where(p=>!model.Graph.Continuous.Contains(p)));
    }
    double TypicalLevel(Topic target){
        double numerator=1, denominator=1;
        foreach(var other in model.Topics.Where(t=>t.Id!=target.Id&&familiarity[t.Id]>0&&
            (t.Area==target.Area||neighbors[target.Id].Contains(t.Id)))){
            double weight=familiarity[other.Id]*(other.Area==target.Area?(other.Branch==target.Branch?3:1):.5);
            numerator+=weight*other.Level;denominator+=weight;
        }
        return Math.Min(5,numerator/denominator+(denominator>1?Rhythm.Step:0));
    }
    static double Gated(double fit, Direction d){
        return d.Ready?fit:Math.Min(56,fit*(.48+.27*d.Readiness));
    }
    void Prerequisites(Direction d){
        if(d.Target.Needs.Count==0){d.Readiness=1;return;}
        // Breadth-first depth deduplicates shared ancestors in a diamond.
        var depths=Distances(d.Target.Needs,id=>model.Index[id].Needs);
        double total=0,sum=0;
        d.RequiredCount=depths.Count;d.WeakestCredit=1;
        foreach(var pair in depths){
            var topic=model.Index[pair.Key];var e=model.EvidenceFor(topic);
            double completion=model.Graph.Continuous.Contains(topic.Id)?1:.6*progress[topic.Id];
            double credit=completion*(.55+.45*e.Value);
            double weight=1.0/(1+pair.Value);
            sum+=weight*credit;total+=weight;
            if(pair.Value==0&&(d.Weakest==null||credit<d.WeakestCredit)){
                d.Weakest=topic;d.WeakestCredit=credit;
            }
        }
        d.Readiness=(1-Rhythm.Weakest)*sum/total+Rhythm.Weakest*d.WeakestCredit;
    }
    Direction Evaluate(Topic t,DateTime now){
        var chain=UnmetChain(t.Id);
        var missing=chain.Keys.Where(id=>id!=t.Id&&!model.Done(model.Index[id])).Select(id=>model.Index[id])
            .OrderBy(n=>model.Graph.Depth[n.Id]).ThenBy(n=>n.Level).ThenBy(n=>n.Name).ToList();
        var d=new Direction{Target=t,Missing=missing,Rhythm=Rhythm};
        Prerequisites(d);
        double diff=t.Level-TypicalLevel(t);
        d.LevelFit=Math.Exp(-Math.Abs(diff)*(diff>0?.66:.22));
        DateTime last=model.For(t).Where(e=>(!e.TracksTopics&&!e.IsReadingPlan)||Model.LocalContribution(e,t)>0).SelectMany(e=>e.History).Where(h=>h.State!=0&&(h.Page>0||h.State==2)&&h.Utc<=now).Select(h=>h.Utc).DefaultIfEmpty(DateTime.MinValue).Max();
        var practice=model.PracticesFor(t).FirstOrDefault(p=>p.Utc<=now);
        if(practice!=null&&practice.Utc>last)last=practice.Utc;
        double recency=last==DateTime.MinValue?0:Math.Pow(.5,Math.Max(0,(now-last.ToUniversalTime()).TotalDays)/Rhythm.HalfLife);
        d.Momentum=(.9-Rhythm.Recent)*progress[t.Id]+Rhythm.Recent*recency+.1*(model.For(t).Any()||practice!=null?1:0);
        var near=neighbors[t.Id].Distinct().ToList();
        double edges=near.Count==0?0:near.Average(id=>familiarity[id]);
        double branch=model.Topics.Where(n=>n.Branch==t.Branch&&n.Area==t.Area&&n.Id!=t.Id).Select(n=>familiarity[n.Id]).DefaultIfEmpty(0).Average();
        d.Relatedness=.7*edges+.3*branch;
        int distance;
        double proximity=distanceFromLearning.TryGetValue(t.Id,out distance)?1.0/(1+distance*.55):0;
        d.Compactness=.55*proximity+.45/(1+missing.Count);
        d.Support=t.Helpful.Count==0?.5:t.Helpful.Average(id=>familiarity[id]);
        if(Rhythm.BalanceTools&&t.Helpful.Count>1)
            d.Support=.65*d.Support+.35*t.Helpful.Min(id=>familiarity[id]);
        // Use a fixed saturation scale, never the maximum degree of another candidate.
        double unlock=children[t.Id].Where(n=>!model.Done(n)).Sum(n=>
            1.0/(1+n.Needs.Count(id=>id!=t.Id&&!model.Graph.Continuous.Contains(id))));
        d.Unlock=unlock/(unlock+3);
        // Transfer fills part of the unused factor range, leaving its weight unchanged.
        var shared=model.Shared(t);
        d.Support+=(1-d.Support)*.50*shared.Foundation;
        d.Unlock+=(1-d.Unlock)*.35*shared.Demand;
        double raw=d.RawFit;
        d.BaseFit=Gated(raw,d);
        d.PlanFit=d.BaseFit;
        if(FocusId!=null){
            var focus=model.Index[FocusId];
            int steps;
            if(focusPath.TryGetValue(t.Id,out steps))d.Affinity=1.0/(1+.10*steps);
            else if(focus.Helpful.Contains(t.Id)||focus.Scope!=null&&t.Parents.Contains(focus.Scope))d.Affinity=.7;
            else if(t.Area==focus.Area)d.Affinity=t.Branch==focus.Branch?.45:.18;
            d.PlanFit=Gated(.76*raw+24*d.Affinity,d);
        }
        return d;
    }
    public Direction Get(Topic t){Direction d;return scores.TryGetValue(t.Id,out d)?d:null;}
    public bool OnFocusPath(Topic t){return focusPath.ContainsKey(t.Id);}
    public List<Direction> Board(int limit=6){
        if(limit<=0)return new List<Direction>();
        var pool=scores.Values.OrderByDescending(d=>d.Ready).ThenByDescending(d=>d.PlanFit)
            .ThenBy(d=>d.Target.Id,StringComparer.Ordinal).ToList();
        var result=new List<Direction>();
        if(FocusId!=null){
            var focus=scores[FocusId];result.Add(focus);
            if(!focus.Ready&&focus.FirstStep!=null&&limit>1)result.Add(scores[focus.FirstStep.Id]);
            // Include a concrete, ready starting point when the goal is a
            // broad direction. Its eligibility still uses its own prerequisites.
            if(focus.Target.Scope!=null&&result.Count<limit){
                var child=pool.FirstOrDefault(d=>d.Ready&&d.Target.Parents.Contains(focus.Target.Scope)&&!result.Contains(d));
                if(child!=null)result.Add(child);
            }
        }
        // Give an actionable bridge to another subject's goal a place on the board.
        var bridge=pool.Where(d=>d.Ready&&model.Shared(d.Target).Demand>0)
            .OrderByDescending(d=>model.Shared(d.Target).Demand).FirstOrDefault();
        if(bridge!=null&&result.Count<limit&&!result.Contains(bridge))result.Add(bridge);
        // Fill with actionable topics first. Within each tier, spread options across fields and branches.
        foreach(var tier in new[]{true,false}){
            var eligible=pool.Where(d=>d.Ready==tier).ToList();
            foreach(var d in eligible){
                if(result.Count>=limit)break;
                if(result.All(r=>r.Target.Area!=d.Target.Area))result.Add(d);
            }
            foreach(var d in eligible){
                if(result.Count>=limit)break;
                if(result.All(r=>r.Target.Area!=d.Target.Area||r.Target.Branch!=d.Target.Branch))result.Add(d);
            }
            foreach(var d in eligible){
                if(result.Count>=limit)break;
                if(!result.Contains(d))result.Add(d);
            }
        }
        // A later comparison with a different candidate count must not rewrite an earlier board.
        result=result.Select(d=>d.Snapshot()).ToList();
        Normalize(result,false);Normalize(result,true);
        return result.OrderByDescending(d=>d.PlanFit).ThenBy(d=>d.Target.Id,StringComparer.Ordinal).ToList();
    }
    // Largest-remainder allocation keeps each displayed column at exactly 100.0%.
    internal static void Normalize(List<Direction> board,bool selected){
        if(board.Count==0)return;
        var weights=board.Select(d=>Math.Exp((selected?d.PlanFit:d.BaseFit)/16.0)).ToArray();
        double sum=weights.Sum();
        var exact=weights.Select(x=>1000*x/sum).ToArray();
        var rounded=exact.Select(x=>(int)Math.Floor(x)).ToArray();
        foreach(var i in Enumerable.Range(0,rounded.Length).OrderByDescending(i=>exact[i]-rounded[i]).Take(1000-rounded.Sum()))rounded[i]++;
        for(int i=0;i<board.Count;i++){
            if(selected)board[i].AfterTenths=rounded[i];else board[i].BeforeTenths=rounded[i];
        }
    }
}
}
