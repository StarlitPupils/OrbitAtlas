using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Xml.Serialization;
using System.Xml;

namespace Orbit {
public class Topic {
    internal StudyGroup Scope;
    // A shared topic keeps one ID, one body of evidence and multiple direction links.
    internal readonly List<StudyGroup> Parents=new List<StudyGroup>();
    public string Id, Area, Branch, Name, Outcome, Stage;
    public string PaperId, Announced;
    public int Revision;
    public string StageName { get { return string.IsNullOrEmpty(Stage) ? "未分级" : Stage; } }
    public int Level;
    public List<string> Needs = new List<string>();
    public List<string> Helpful = new List<string>();
    public override string ToString() { return Name; }
}
public class ProgressUpdate {
    public DateTime Utc;
    public int Page, Total, State;
    public int? ReadCount;
    public bool ShouldSerializeReadCount(){return ReadCount.HasValue;}
    public string Unit;
    public string LocalTime { get { return Utc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"); } }
}
public partial class Entry {
    public string Id = Guid.NewGuid().ToString("N");
    public string Title="", Kind="书籍", Category="", Note="", Plan="", EvidenceNote="";
    public int State, Total, Page, Level=1, Evidence;
    public bool ManualLevel;
    public bool ManualCategory;
    public List<string> Topics = new List<string>();
    // Keep the confirmed edition scope on the record. Revisions of the catalog
    // must never grant additional learning retroactively.
    public string TextbookId;
    public List<string> ReadTopics = new List<string>();
    public bool ShouldSerializeReadTopics(){return TracksTopics;}
    public bool IsTextbook {get{return !string.IsNullOrEmpty(TextbookId);}}
    public bool Finished {get{return State==2 && Progress>=1;}}
    public bool TopicDone(string id){
        if(State==0||!Topics.Contains(id))return false;
        if(IsReadingPlan)return SyncDirection&&Finished&&AllCovered;
        if(Schedule!=null)return ScheduledDone(id);
        return Finished || (IsTextbook && ReadTopics.Contains(id));
    }
    public double TopicProgress(string id){
        if(IsReadingPlan&&(!SyncDirection||Finished&&!AllCovered))return 0;
        if(!TracksTopics)return Progress;
        if(TopicDone(id))return 1;
        return Schedule==null?0:SegmentProgress(id);
    }
    public int ReadCount {get{return Topics.Count(TopicDone);}}
    public List<ProgressUpdate> History = new List<ProgressUpdate>();
    public string Unit { get { return (IsReadingPlan||Kind=="书籍") ? "页" : Kind=="课程" ? "节" : "项"; } }
    public double Progress { get { return State==0 ? 0 : Total>0 ? Math.Min(1,(double)Page/Total) : State==2 ? 1 : 0; } }
    public void RecordChange(Entry previous) {
        History=previous==null?new List<ProgressUpdate>():new List<ProgressUpdate>(previous.History);
        if(previous!=null && previous.Page==Page && previous.Total==Total && previous.State==State && previous.Unit==Unit &&
            (!TracksTopics&&!previous.TracksTopics || SameChecks(previous)))return;
        if(State==0 && (previous==null || previous.State==0))return;
        History.Add(new ProgressUpdate{Utc=DateTime.UtcNow,Page=Page,Total=Total,State=State,Unit=Unit,ReadCount=TracksTopics?(int?)ReadCount:null});
    }
    public Entry WithProgress(int page,IEnumerable<string> learned=null) {
        if(IsReadingPlan)throw new InvalidOperationException("请逐本更新阅读进度。");
        if(Total<=0||page<0||page>Total)throw new ArgumentOutOfRangeException("page");
        var copy=(Entry)MemberwiseClone();
        copy.Page=page;copy.State=page==Total||(!TracksTopics&&State==2)?2:1;
        if(TracksTopics&&learned!=null){
            if(Schedule!=null){copy.Schedule=Schedule.Copy();copy.Schedule.Manual=true;copy.Schedule.Unread.Clear();}
            copy.ReadTopics=Topics.Intersect(learned).ToList();
        }
        copy.RecordChange(this);
        return copy;
    }
}
public class Measure {
    public const string Standard="GPT-6.3 Astra";
    public string Area, Test, ReferenceModel;
    // Through v1.1.0 every calibration used 6.2 and the XML had no model field.
    public string Benchmark {get{return string.IsNullOrWhiteSpace(ReferenceModel)?"GPT-6.2 Astra":ReferenceModel;}}
    public bool Current {get{return Benchmark==Standard;}}
    public double Own, Reference;
    public List<string> Topics=new List<string>();
}
// The zero value keeps files created before multiple built-in subjects on the original curriculum.
public enum CurriculumKind { Computing, Mathematics, Physics }
public class Library {
    public CurriculumKind Curriculum;
    public bool IsMath {get{return !Custom&&Curriculum==CurriculumKind.Mathematics;}}
    public bool IsPhysics {get{return !Custom&&Curriculum==CurriculumKind.Physics;}}
    public static Library Physics(){return new Library{Name="物理学",Curriculum=CurriculumKind.Physics};}
    public static Library Mathematics(){return new Library{Name="数学",Curriculum=CurriculumKind.Mathematics};}
    public string Name = "计算机科学与人工智能";
    public bool Custom;
    public string FocusTopicId="";
    public List<int> RecommendationWeights=new List<int>();
    public List<string> Dimensions = new List<string>();
    public List<Entry> Entries = new List<Entry>();
    public List<Topic> Extra = new List<Topic>();
    public List<Measure> Measures = new List<Measure>();
    public List<Practice> Practices = new List<Practice>();
    public Measure CurrentMeasure(string area){return Measures.FirstOrDefault(m=>m.Area==area&&m.Current);}
    public void SetCalibration(string area,Measure replacement){
        Measures.RemoveAll(m=>m.Area==area&&m.Current);
        if(replacement!=null){
            replacement.ReferenceModel=Measure.Standard;replacement.Area=area;
            Measures.Add(replacement);
        }
    }
    public Library Copy() {
        return new Library { Name=Name, Custom=Custom, Curriculum=Curriculum, FocusTopicId=FocusTopicId,
            RecommendationWeights=new List<int>(RecommendationWeights), Dimensions=new List<string>(Dimensions),
            Entries=new List<Entry>(Entries), Extra=new List<Topic>(Extra), Measures=new List<Measure>(Measures), Practices=new List<Practice>(Practices) };
    }
}
public class Repository {
    // Preserve all pre-rename libraries without migration or duplicate copies.
    public static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SCIpower");
    public static readonly string PathName = Path.Combine(Folder,"library.xml");
    static readonly XmlSerializer Codec = new XmlSerializer(typeof(Library));
    public static Library Load(string path) {
        if(!File.Exists(path)) return new Library();
        using(var r=XmlReader.Create(path,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null}))
            return (Library)Codec.Deserialize(r);
    }
    public static void Save(Library data,string path) { WriteXml(Codec,data,path); }
    internal static void WriteXml(XmlSerializer serializer,object data,string path) {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            using(var s=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                serializer.Serialize(s,data); s.Flush(true);
            }
            if(File.Exists(path)) File.Replace(temp,path,path+".bak"); else File.Move(temp,path);
        } finally { if(File.Exists(temp)) File.Delete(temp); }
    }
}
public sealed class AbilityAxis {
    public string Name;
    public double Score, Estimate, SampleCoverage;
    public double ReadingPoints, KnowledgePoints;
    public int Sampled, Supplemented, Discounted;
    public int Completed, Total, Calibrated, Practiced, Repeated, Gaps, Due, Shared;
    public Topic Next;
    public readonly List<AbilityAxis> Children=new List<AbilityAxis>();
    public bool IsGroup {get{return Children.Count>0;}}
    public IEnumerable<AbilityAxis> Leaves(){
        if(!IsGroup)yield return this;
        else foreach(var child in Children)foreach(var leaf in child.Leaves())yield return leaf;
    }
}
public partial class Model {
    public static readonly string[] States={"未学习","正在学习","已学习"};
    public static readonly string[] Levels={"待评估","入门","基础","进阶","高级","研究级"};
    public static readonly string[] Evidence={"阅读记录","闭卷复述","独立解题","项目验证"};
    public Library Data;
    public List<Topic> Topics=new List<Topic>();
    public Dictionary<string,Topic> Index;
    public string[] Areas;
    ILookup<string,Entry> links;
    LearningGraph graph;
    public LearningGraph Graph {get{return graph??(graph=new LearningGraph(this));}}
    StudyPlanner planner;
    public StudyPlanner Planner {get{if(planner==null||planner.Day!=DateTime.Today)planner=new StudyPlanner(this);return planner;}}
    public static readonly string[] Stages={"本科","硕士","博士","博士后研究"};
    public Model(Library data):this(data,Enumerable.Empty<Topic>()) {}
    public Model(Library data,IEnumerable<Topic> papers) {
        Data=data;
        practiceLog=data.Practices.Where(p=>p.Valid).ToLookup(p=>p.TopicId);
        if(!data.Custom)Topics.AddRange(ReadTopics(data.IsPhysics?"physics":data.IsMath?"mathematics":"curriculum"));
        // Unscoped measurements in older files covered only the catalog available then.
        foreach(var measurement in data.Measures.Where(v=>v.Topics.Count==0))
            measurement.Topics=Topics.Concat(data.Extra).Where(t=>t.Area==measurement.Area&&(!data.IsMath||t.Id!=ProbabilityDirectionId)).Select(t=>t.Id).Distinct().ToList();
        if(!data.Custom&&data.Curriculum==CurriculumKind.Computing)Topics.AddRange(ReadTopics("research"));
        Topics.AddRange(data.Extra);
        if(!data.Custom){
            var known=Topics.ToDictionary(t=>t.Id);
            foreach(var paper in papers){
                if(!paper.Needs.All(known.ContainsKey))continue;
                Topic saved;
                if(!known.TryGetValue(paper.Id,out saved))Topics.Add(paper);
                else if(saved.PaperId==paper.PaperId && paper.Revision>=saved.Revision){
                    // Keep a pinned study's prerequisites stable while updating its citation.
                    var current=new Topic{Id=saved.Id,Area=saved.Area,Branch=saved.Branch,Level=saved.Level,
                        Outcome=saved.Outcome,Needs=saved.Needs,Helpful=saved.Helpful,Stage=saved.Stage,
                        PaperId=paper.PaperId,Name=paper.Name,Announced=paper.Announced,Revision=paper.Revision};
                    Topics[Topics.IndexOf(saved)]=current;
                }
            }
        }
        Index=Topics.ToDictionary(t=>t.Id);
        Areas=data.Custom ? data.Dimensions.ToArray() : Topics.Select(t=>t.Area).Distinct().ToArray();
        BuildGroups();
        BindReadingPlans();
        links=data.Entries.SelectMany(e=>EffectiveTopics(e).Distinct().Select(id=>new {id,e})).ToLookup(x=>x.id,x=>x.e);
    }
    static IEnumerable<Topic> ReadTopics(string resource){
        string area="",branch="",line;
        using(var r=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(resource),System.Text.Encoding.UTF8))
            while((line=r.ReadLine())!=null){
                if(string.IsNullOrWhiteSpace(line))continue;
                if(line.StartsWith("# ")){var p=line.Substring(2).Split('|');area=p[0];branch=p[1];continue;}
                var v=line.Split('|');
                yield return new Topic{Id=v[0],Area=area,Branch=branch,Name=v[1],Level=int.Parse(v[2]),
                    Outcome=v[4],Needs=Ids(v[3]),Helpful=Ids(v[5]),Stage=v[6]};
            }
    }
    static List<string> Ids(string csv){return csv.Split(new[]{','},StringSplitOptions.RemoveEmptyEntries).ToList();}
    public void KeepReferencedPapers(Library next){
        var used=new HashSet<string>(next.Entries.SelectMany(e=>e.Topics).Concat(next.Measures.SelectMany(m=>m.Topics))
            .Concat(next.Extra.SelectMany(t=>t.Needs.Concat(t.Helpful))));
        used.UnionWith(next.Practices.Select(p=>p.TopicId));
        used.Add(next.FocusTopicId);
        foreach(var t in Topics.Where(n=>n.PaperId!=null&&used.Contains(n.Id))){
            int i=next.Extra.FindIndex(x=>x.Id==t.Id);
            if(i<0)next.Extra.Add(t);else next.Extra[i]=t;
        }
    }
    public IEnumerable<Entry> For(Topic t) {return links[t.Id];}
    public double LocalProgress(Topic t) {return For(t).Select(e=>LocalContribution(e,t)).DefaultIfEmpty(0).Max();}
    public bool LocalDone(Topic t) {return For(t).Any(e=>e.TopicDone(t.Id)||Inherited(e,t));}
    public double Progress(Topic t) {return Math.Max(LocalProgress(t),Shared(t).Progress);}
    public bool Done(Topic t) {return LocalDone(t)||Shared(t).Completed;}
    public bool Active(Topic t) {
        return !Done(t)&&(Shared(t).Progress>0||For(t).Any(e=>e.Schedule!=null?e.TopicProgress(t.Id)>0:
            !e.IsTextbook&&(!e.IsReadingPlan||e.SyncDirection&&!e.Finished)&&(e.State==1||e.State==2&&e.Progress>0)));
    }
    public List<Topic> Missing(Topic t) {return t.Needs.Select(id=>Index[id]).Where(n=>!Done(n)).ToList();}
    public static string Percent(double v) {return (Math.Floor(Math.Min(1,Math.Max(0,v))*1000+1e-9)/10).ToString("0.#")+"%";}
    // Score the weighted mean once. Keep the complete 0..1 range anchored,
    // including small positive means from narrow books in a large curriculum.
    const double EvidenceExponent=.35;
    public static double Compress(double value){return Compress(value,1);}
    public static double Compress(double value,double peak){
        if(!(value>0)||double.IsInfinity(value))return 0;
        double capacity=peak>1&&!double.IsInfinity(peak)?peak:1;
        return 100*Math.Pow(Math.Min(1,value/capacity),EvidenceExponent);
    }
    internal double AbilityPoints(double value){return Compress(value,evidencePeak);}
    public static string Points(double v) {
        if(v>0&&v<1)return v<.01?"< 0.01":v.ToString("0.00");
        return v>99.9&&v<100?"99.9":v.ToString("0.0");
    }
    public string Status(Topic t) {
        if(Done(t))return FromDirection(t)?"方向已学":LocalDone(t)?"已学习":"同步已学";
        if(Active(t))return (Shared(t).Progress>LocalProgress(t)?"同步在学 ":"在学 ")+Percent(Progress(t));
        return For(t).Any()?"已列计划":"待探索";
    }
    public List<Topic> Route() {
        var left=Topics.Where(t=>!Done(t)).ToList();
        var urgency=left.ToDictionary(t=>t.Id,t=>0);
        foreach(var goal in left.Where(t=>For(t).Any())) {
            int rank=Active(goal)?2:1;
            var pending=new Stack<Topic>();
            pending.Push(goal);
            while(pending.Count>0){
                var t=pending.Pop();
                if(Done(t)||urgency[t.Id]>=rank)continue;
                urgency[t.Id]=rank;
                foreach(string id in t.Needs)pending.Push(Index[id]);
            }
        }
        var incoming=left.ToDictionary(t=>t.Id,t=>Missing(t).Count);
        var next=left.SelectMany(t=>t.Needs.Select(id=>new {id,t})).ToLookup(x=>x.id,x=>x.t);
        var ready=left.Where(t=>incoming[t.Id]==0).ToList();
        var route=new List<Topic>();
        while(ready.Count>0) {
            var t=ready.OrderByDescending(n=>Planner.OnFocusPath(n)).ThenByDescending(n=>urgency[n.Id]).ThenByDescending(Active)
                .ThenByDescending(Progress).ThenByDescending(n=>Planner.Get(n).PlanFit).ThenBy(n=>n.Level)
                .ThenByDescending(n=>next[n.Id].Count()).ThenBy(n=>n.Id,StringComparer.Ordinal).First();
            route.Add(t);ready.Remove(t);
            foreach(var dependent in next[t.Id])if(--incoming[dependent.Id]==0)ready.Add(dependent);
        }
        if(route.Count!=left.Count)throw new InvalidDataException("知识点的先修关系存在循环。");
        return route;
    }
    AbilityAxis Axis(string label,List<Topic> group){
        var axis=Assess(group);
        axis.Name=label;
        axis.Next=group.FirstOrDefault(t=>!Done(t))??group.FirstOrDefault();
        return axis;
    }
    public double Score(string area) {return Assess(Topics.Where(t=>t.Area==area)).Score;}
    public double Estimate(string area) {return Estimate(Topics.Where(t=>t.Area==area));}
    public double Estimate(IEnumerable<Topic> topics) {return Assess(topics).Estimate;}
    public AbilityAxis Assess(IEnumerable<Topic> topics){
        var a=new AbilityAxis();
        double total=0;
        foreach(var t in topics){
            var e=EvidenceFor(t);
            double w=e.Importance;
            total+=w;
            a.Score+=w*e.Value;a.Estimate+=w*e.Estimate;
            a.Total++;
            if(Done(t)){
                a.Completed++;
                if(!Graph.Continuous.Contains(t.Id))a.Gaps++;
            }
            if(e.Days>0)a.Practiced++;
            if(e.Days>1)a.Repeated++;
            if(e.Due)a.Due++;
            if(e.Calibrated){a.Calibrated++;continue;}
            if(e.Shared)a.Shared++;
            if(!e.Shared&&e.BookGain>0)a.Supplemented++;
            if(e.GapDiscount>0&&e.BeforeGaps>0)a.Discounted++;
            if(e.Days>0){a.Sampled++;a.SampleCoverage+=w;}
        }
        if(total>0){
            a.Score=AbilityPoints(a.Score/total);a.Estimate=AbilityPoints(a.Estimate/total);
            a.SampleCoverage/=total;
        }
        return a;
    }
    // Reading contributes once per subject. Use the remaining headroom for
    // the mean of the knowledge axes, without assigning books to empty axes.
    public AbilityAxis Overall(IList<AbilityAxis> axes){
        var summary=CombineAxes(axes);
        double n=BooksRead();
        double reading=30*n/(2+n);
        double remaining=1-reading/100;
        summary.ReadingPoints=reading/Math.Pow(evidencePeak,EvidenceExponent);
        summary.KnowledgePoints=remaining*summary.Score;
        summary.Score=Math.Min(100,summary.ReadingPoints+summary.KnowledgePoints);
        summary.Estimate=Math.Min(100,summary.ReadingPoints+remaining*summary.Estimate);
        return summary;
    }
    static AbilityAxis CombineAxes(IList<AbilityAxis> axes){
        // A display group is not an additional vote in the subject average.
        if(axes.Any(a=>a.IsGroup))axes=axes.SelectMany(a=>a.Leaves()).ToList();
        if(axes.Count==0)return new AbilityAxis();
        return new AbilityAxis{
            Score=axes.Average(a=>a.Score),Estimate=axes.Average(a=>a.Estimate),
            SampleCoverage=axes.Average(a=>a.SampleCoverage),Sampled=axes.Sum(a=>a.Sampled),
            Total=axes.Sum(a=>a.Total),Completed=axes.Sum(a=>a.Completed),
            Shared=axes.Sum(a=>a.Shared),Calibrated=axes.Sum(a=>a.Calibrated),
            Practiced=axes.Sum(a=>a.Practiced),Repeated=axes.Sum(a=>a.Repeated),
            Gaps=axes.Sum(a=>a.Gaps),Due=axes.Sum(a=>a.Due),
            Discounted=axes.Sum(a=>a.Discounted),Supplemented=axes.Sum(a=>a.Supplemented)};
    }
}
}
