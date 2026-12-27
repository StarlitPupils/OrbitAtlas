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
// Wilson score limits per practice mode, using the daily capped counts.
// This is an approximate range for self-reported accuracy, not a confidence
// interval for the composite score or for any calibrated benchmark.
public sealed class PracticeInterval {
    public int Mode;
    public double Count,Correct,Low,High;
    public double Accuracy {get{return Math.Min(1,Correct/Count);}}
    internal void Compute(){
        const double z=1.959963984540054;
        double p=Accuracy,denominator=1+z*z/Count;
        double center=(p+z*z/(2*Count))/denominator;
        double margin=z*Math.Sqrt((p*(1-p)+z*z/(4*Count))/Count)/denominator;
        Low=Math.Max(0,Math.Min(p,center-margin));
        High=Math.Min(1,Math.Max(p,center+margin));
    }
}
public sealed class KnowledgeEvidence {
    public double Reading, Estimate, Value, LastAccuracy, EffectiveCount;
    public int Days, BookCount;
    public double BookGain, BeforeGaps, GapDiscount, Importance;
    public string GapTopicId;
    internal double WorstGap;
    public PracticeInterval[] Intervals=NoIntervals;
    static readonly PracticeInterval[] NoIntervals=new PracticeInterval[0];
    public DateTime LastDay, ReviewDay;
    public bool Calibrated, Shared;
    public bool Due {get{return Days>0&&DateTime.Today>=ReviewDay;}}
}
public partial class Model {
    static readonly double[] Weights={.28,.43,.62,.78};
    static readonly double[] PracticeWeights={.55,.80,.95};
    readonly ILookup<string,Practice> practiceLog;
    double evidencePeak=1;
    readonly Dictionary<string,KnowledgeEvidence> evidenceCache=new Dictionary<string,KnowledgeEvidence>();
    public IEnumerable<Practice> PracticesFor(Topic t){return practiceLog[t.Id].OrderByDescending(p=>p.Utc);}
    public KnowledgeEvidence EvidenceFor(Topic t){
        if(evidenceCache.Count==0){
            evidencePeak=1;
            // One pass per snapshot. Use the source evidence of prerequisites,
            // never a dependent's discounted score as another input penalty.
            foreach(var topic in Graph.Order){
                var current=EstimateEvidence(topic,Shared(topic).Evidence);
                current.Importance=DifficultyWeight(topic);
                ApplyGaps(topic,current);
                // Weighted means cannot exceed the largest contributing value.
                // Keep a subject-wide scale, never a different peak per chart.
                double peak=Math.Max(current.Value,current.Estimate);
                if(peak>evidencePeak&&!double.IsInfinity(peak))evidencePeak=peak;
                evidenceCache[topic.Id]=current;
            }
        }
        return evidenceCache[t.Id];
    }

    // A secondary source must be a positive, direct book record. The same
    // catalog book may have been renamed, duplicated or entered manually.
    readonly Dictionary<Entry,Tuple<string,string>> sources=new Dictionary<Entry,Tuple<string,string>>();
    Tuple<string,string> SourceName(Entry entry){
        Tuple<string,string> key;
        if(sources.TryGetValue(entry,out key))return key;
        var book=entry.IsTextbook?ReadingList.Find(entry.TextbookId):null;
        string title=book!=null?book.Title:entry.IsTextbook?entry.TextbookId:entry.Title;
        string name=new string((title??"").Normalize(System.Text.NormalizationForm.FormKC)
            .Where(c=>!char.IsWhiteSpace(c)&&"《》〈〉".IndexOf(c)<0).ToArray()).ToUpperInvariant();
        string author=book==null?"":new string(book.Authors.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
        return sources[entry]=Tuple.Create(name,author);
    }
    static IEnumerable<double> DistinctBooks(Dictionary<Tuple<string,string>,double> books){
        foreach(var group in books.GroupBy(pair=>pair.Key.Item1)){
            // Different authors may use the same title. An anonymous manual
            // copy can raise the best match but cannot create another book.
            double best=0,unnamed=0;
            foreach(var pair in group){
                if(pair.Key.Item2.Length==0){unnamed=pair.Value;continue;}
                if(best>0)yield return Math.Min(best,pair.Value);
                best=Math.Max(best,pair.Value);
            }
            yield return Math.Max(unnamed,best);
        }
    }
    // Count a title once even when read in several plans or mapped across
    // several dimensions. Only this subject's own saved pages contribute.
    double BooksRead(){
        var progress=new Dictionary<Tuple<string,string>,double>();
        foreach(var entry in Data.Entries){
            if(entry.IsReadingPlan||entry.Kind!="书籍"||entry.Progress<=0)continue;
            var key=SourceName(entry);
            if(key.Item1.Length==0)continue;
            double previous;
            progress.TryGetValue(key,out previous);
            progress[key]=Math.Max(previous,entry.Progress);
        }
        return DistinctBooks(progress).Sum();
    }
    void ReadEvidence(Topic t,KnowledgeEvidence e,double shared){
        double best=0;
        Dictionary<Tuple<string,string>,double> books=null;
        foreach(var entry in For(t)){
            if(Inherited(entry,t)){best=Math.Max(best,Weights[0]);continue;}
            double progress=entry.TopicProgress(t.Id);
            if(progress<=0)continue;
            bool estimated=entry.Schedule!=null&&!entry.ReadTopics.Contains(t.Id);
            double weight=estimated||entry.IsReadingPlan?Weights[0]:Weights[Math.Min(3,Math.Max(0,entry.Evidence))];
            double credit=progress*weight*(entry.TopicDone(t.Id)?1:.65);
            best=Math.Max(best,credit);
            if(entry.IsReadingPlan||entry.Kind!="书籍")continue;
            var key=SourceName(entry);
            if(key.Item1.Length==0)continue;
            if(books==null)books=new Dictionary<Tuple<string,string>,double>();
            double old;books.TryGetValue(key,out old);
            books[key]=Math.Max(credit,old);
        }
        e.BookCount=books==null?0:books.Count;
        if(e.BookCount>1){
            // Even unlimited reading alone stays below the recall tier.
            double residual=1;
            e.BookCount=0;
            foreach(double strength in DistinctBooks(books).OrderByDescending(x=>x)){
                e.BookCount++;
                if(e.BookCount>1)residual*=1-strength;
            }
            e.BookGain=.18*(1-best)*(1-residual);
        }
        double local=best+e.BookGain;
        e.Shared=shared>local;
        e.Reading=Math.Max(local,shared);
    }

    // Assess in the receiving curriculum. Shared evidence carries neither
    // prerequisite penalties from another graph nor local self-test samples.
    internal KnowledgeEvidence EstimateEvidence(Topic t,double shared){
        var e=new KnowledgeEvidence();
        ReadEvidence(t,e,shared);
        double credit=4*e.Reading;
        int strongDays=0;
        PracticeInterval[] modes=null;
        if(practiceLog.Contains(t.Id))foreach(var day in practiceLog[t.Id].GroupBy(p=>p.Day).OrderByDescending(g=>g.Key).Take(5)){
            double trials=day.Sum(p=>(double)p.Total),weight=Math.Min(10,trials);
            double accuracy=day.Sum(p=>(double)p.Correct)/trials;
            if(e.Days<2&&accuracy>=.85&&trials>=5)strongDays++;
            if(e.Days==0){
                e.LastDay=day.Key;
                e.LastAccuracy=accuracy;
            }
            if(modes==null)modes=new PracticeInterval[PracticeWeights.Length];
            foreach(var p in day){
                if(modes[p.Mode]==null)modes[p.Mode]=new PracticeInterval{Mode=p.Mode};
                var mode=modes[p.Mode];
                mode.Count+=weight*p.Total/trials;
                mode.Correct+=weight*p.Correct/trials;
            }
            credit+=weight*day.Sum(p=>PracticeWeights[p.Mode]*p.Correct)/trials;
            e.EffectiveCount+=weight;
            e.Days++;
        }
        double denominator=4+e.EffectiveCount;
        e.BeforeGaps=e.Value=e.Estimate=credit/denominator;
        if(e.Days>0){
            int interval=e.LastAccuracy<.70?1:strongDays==2?21:7;
            e.ReviewDay=e.LastDay.AddDays(interval);
            e.Intervals=modes.Where(m=>m!=null).ToArray();
            foreach(var mode in e.Intervals)mode.Compute();
        }
        var test=Data.CurrentMeasure(t.Area);
        if(test!=null&&test.Topics.Contains(t.Id)&&test.Reference>0&&test.Reference<=100&&test.Own>=0&&test.Own<=100){
            e.Calibrated=true;
            e.Value=Math.Min(1,test.Own/test.Reference);
        }
        return e;
    }
    // Geometric levels, with bounded adjustments for depth and breadth.
    // Even the largest structural adjustment cannot invert adjacent levels.
    public double DifficultyWeight(Topic t){
        int depth=Graph.Depth[t.Id],breadth=Math.Max(0,t.Needs.Count-1);
        double level=Math.Max(1,Math.Min(5,t.Level));
        return Math.Pow(3,(level-1)/4)*(1+.15*depth/(depth+3)+.10*breadth/(breadth+2));
    }
    void ApplyGaps(Topic t,KnowledgeEvidence e){
        if(t.Needs.Count==0)return;
        double sum=0;
        foreach(string id in t.Needs){
            var prior=evidenceCache[id];
            double gap=1-Math.Max(Progress(Index[id]),prior.BeforeGaps);
            sum+=gap;
            // A shared ancestor in a diamond appears only at its strongest
            // distance. Optional links do not enter this calculation.
            if(gap>e.WorstGap){e.WorstGap=gap;e.GapTopicId=id;}
            if(.5*prior.WorstGap>e.WorstGap){
                e.WorstGap=.5*prior.WorstGap;e.GapTopicId=prior.GapTopicId;
            }
        }
        e.GapDiscount=.24*(.6*e.WorstGap+.4*sum/t.Needs.Count);
        e.Estimate=e.BeforeGaps*(1-e.GapDiscount);
        if(e.Calibrated)return;
        e.Value=e.Estimate;
    }

    public List<Topic> Reviews(){
        return Topics.Where(t=>EvidenceFor(t).Due).OrderBy(t=>EvidenceFor(t).ReviewDay)
            .ThenBy(t=>EvidenceFor(t).LastAccuracy).ThenBy(t=>t.Id,StringComparer.Ordinal).ToList();
    }
}
}
