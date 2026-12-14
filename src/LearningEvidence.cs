using System;
using System.Linq;
using System.Collections.Generic;

namespace Orbit {
// Immutable after insertion. Correcting a result replaces it in a copy of the library.
public sealed class Practice {
    public string TopicId, Note;
    public DateTime Utc;
    public int Mode, Correct, Total;
    public static readonly string[] Modes={"闭卷复述","独立解题","迁移应用"};
    public bool Valid {get{return !string.IsNullOrEmpty(TopicId)&&Utc!=default(DateTime)&&Mode>=0&&Mode<Modes.Length
        &&Total>0&&Total<=1000&&Correct>=0&&Correct<=Total;}}
    public DateTime Day {get{return Utc.ToLocalTime().Date;}}
}
public sealed class KnowledgeEvidence {
    public double Reading, Estimate, Value, LastAccuracy, EffectiveCount;
    public int Days;
    public DateTime LastDay, ReviewDay;
    public bool Calibrated, Shared;
    public bool Due {get{return Days>0&&DateTime.Today>=ReviewDay;}}
}
public partial class Model {
    static readonly double[] Weights={.28,.43,.62,.78};
    static readonly double[] PracticeWeights={.55,.80,.95};
    readonly ILookup<string,Practice> practiceLog;
    readonly Dictionary<string,KnowledgeEvidence> evidenceCache=new Dictionary<string,KnowledgeEvidence>();
    public IEnumerable<Practice> PracticesFor(Topic t){return practiceLog[t.Id].OrderByDescending(p=>p.Utc);}
    public KnowledgeEvidence EvidenceFor(Topic t){
        KnowledgeEvidence e;
        if(!evidenceCache.TryGetValue(t.Id,out e))evidenceCache[t.Id]=e=EstimateEvidence(t,Shared(t).Evidence);
        return e;
    }
    // The transfer is a possible replacement for the reading prior, never extra test attempts.
    internal KnowledgeEvidence EstimateEvidence(Topic t,double shared){
        var e=new KnowledgeEvidence();
        // Whole-direction credit is reading evidence. A project or test on the
        // parent alone does not certify each individual subtopic.
        e.Reading=For(t).Select(entry=>{
            if(Inherited(entry,t))return Weights[0];
            bool estimated=entry.Schedule!=null&&!entry.ReadTopics.Contains(t.Id);
            double weight=estimated||entry.IsReadingPlan?Weights[0]:Weights[Math.Min(3,Math.Max(0,entry.Evidence))];
            return entry.TopicProgress(t.Id)*weight*(entry.TopicDone(t.Id)?1:.65);
        }).DefaultIfEmpty(0).Max();
        e.Shared=shared>e.Reading;
        e.Reading=Math.Max(e.Reading,shared);
        // Shrink small samples toward the reading evidence. A burst on a single
        // day cannot outweigh several days of independent retrieval practice.
        double credit=4*e.Reading;
        int strongDays=0;
        foreach(var day in PracticesFor(t).GroupBy(p=>p.Day).OrderByDescending(g=>g.Key).Take(5)){
            double trials=day.Sum(p=>(double)p.Total),weight=Math.Min(10,trials);
            double accuracy=day.Sum(p=>(double)p.Correct)/trials;
            if(e.Days<2&&accuracy>=.85&&trials>=5)strongDays++;
            if(e.Days==0){
                e.LastDay=day.Key;
                e.LastAccuracy=accuracy;
            }
            credit+=weight*day.Sum(p=>PracticeWeights[p.Mode]*p.Correct)/trials;
            e.EffectiveCount+=weight;
            e.Days++;
        }
        if(e.Days>0){
            int interval=e.LastAccuracy<.70?1:strongDays==2?21:7;
            e.ReviewDay=e.LastDay.AddDays(interval);
        }
        e.Value=e.Estimate=credit/(4+e.EffectiveCount);
        var test=Data.CurrentMeasure(t.Area);
        if(test!=null&&test.Topics.Contains(t.Id)&&test.Reference>0&&test.Reference<=100&&test.Own>=0&&test.Own<=100){e.Calibrated=true;e.Value=Math.Min(1,test.Own/test.Reference);}
        return e;
    }
    public List<Topic> Reviews(){
        return Topics.Where(t=>EvidenceFor(t).Due).OrderBy(t=>EvidenceFor(t).ReviewDay)
            .ThenBy(t=>EvidenceFor(t).LastAccuracy).ThenBy(t=>t.Id,StringComparer.Ordinal).ToList();
    }
}
}
