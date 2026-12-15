using System;
using System.Collections.Generic;
using System.Linq;

namespace Orbit {
// A group is a scope of study, not a prerequisite edge. The same topic may
// belong to a track and retain its original branch in the curriculum.
internal sealed class StudyGroup {
    public string Name,Area;
    public string[] Aliases=new string[0];
    public bool ConfirmBookScope;
    public Topic Root;
    public Topic[] Members;
    public StudyGroup[] Sections=new StudyGroup[0];
    public string[] Guides=new string[0];
    public int GuideRank(string id){
        int rank=Array.IndexOf(Guides,id);
        return rank<0?int.MaxValue:rank;
    }
    public bool Matches(string key){
        return Name.IndexOf(key,StringComparison.OrdinalIgnoreCase)>=0||
            Aliases.Any(a=>a.IndexOf(key,StringComparison.OrdinalIgnoreCase)>=0);
    }
    public bool Exact(string key){
        return string.Equals(Name,key,StringComparison.OrdinalIgnoreCase)||
            Aliases.Contains(key,StringComparer.OrdinalIgnoreCase);
    }
}
public partial class Model {
    internal const string ProbabilityDirectionId="m_probstat";
    internal List<StudyGroup> Groups {get;private set;}
    // Pin the IDs. Papers, custom topics and related applications in other
    // areas must not inherit completion just because their labels match.
    StudyGroup Section(string name,string csv){
        var members=Ids(csv).Select(id=>Index[id]).ToArray();
        return new StudyGroup{Name=name??members[0].Branch,Area=members[0].Area,Members=members};
    }
    void AddDirection(Topic root,StudyGroup[] parts,string[] guides,string[] aliases,bool confirmBookScope=false){
        var group=new StudyGroup{Root=root,Name=root.Name,Area=root.Area,Aliases=aliases,
            Members=parts.SelectMany(p=>p.Members).ToArray(),Sections=parts,Guides=guides,ConfirmBookScope=confirmBookScope};
        root.Scope=group;
        foreach(var member in group.Members)member.Parent=group;
        Groups.Add(group);
    }
    void BuildGroups(){
        Groups=new List<StudyGroup>();
        if(!Data.Custom&&Data.Curriculum==CurriculumKind.Computing){
            AddDirection(Index["distributed"],new[]{
                Section("通信、时间与寻址","dist,d_rpc,events,p2p"),
                Section("复制与一致性","d_models,cons,d_raft,crdt"),
                Section("存储、事务与计算","dstore,ddb,d_batch,transactions"),
                Section("协调、容错与验证","d_leader,d_limits,ledger,georep")
            },new[]{"dist","dsconcepts","ds","dsmit","dsalg","dscompute"},new[]{"Distributed Systems"});
        }
        if(Data.IsMath){
            AddDirection(Index[ProbabilityDirectionId],new[]{
                Section(null,"m_events,m_conditional,m_variable,m_moment,m_joint,m_signature"),
                Section(null,"m_probmeasure,m_convergence,m_clt,m_markov,m_martingale,m_deviation"),
                Section(null,"m_poisson,m_brownian,m_ito,m_sde,m_spde,m_rough"),
                Section(null,"m_sample,m_sampling,m_estimation,m_testing,m_design,m_asymstat"),
                Section(null,"m_regress,m_glm,m_multistat,m_causal,m_highdim,m_causalrep"),
                Section(null,"m_bayes,m_mcmc,m_hierarchy,m_nonparam,m_empirical,m_bayescheck"),
                Section(null,"m_times,m_arma,m_kalman,m_spatial,m_extreme,m_uncertainty")
            },new[]{
                "zjuprob","degroot","stat110","prob2","allstats","statinf","durrett","statistics",
                "design","multiStat","caus","high","bayes","nonpar","times","spatial","extreme","uq",
                "large","sde","spde","rough","mc","dis"
            },new[]{"概率统计","概率和统计","概率论与统计","概率论与数理统计","概率与数理统计","概率论和数理统计",
                "Probability and Statistics","Probability & Statistics","Probability Statistics","Probability and Mathematical Statistics"},
                confirmBookScope:true);
        }
        foreach(var group in Topics.Where(t=>t.PaperId==null).GroupBy(t=>new{t.Area,t.Branch})){
            if(group.Any(t=>t.Scope!=null))continue;
            Groups.Add(new StudyGroup{Name=group.Key.Branch??"未分支",Area=group.Key.Area,Members=group.ToArray()});
        }
    }
    public IEnumerable<Topic> Subtopics(Topic root){
        return root.Scope==null?Enumerable.Empty<Topic>():root.Scope.Members;
    }
    // Project a completed direction into the local index, never write synthetic
    // records. Rebuilding the model on edit or deletion revokes only its credit.
    internal IEnumerable<string> EffectiveTopics(Entry entry){
        foreach(string id in entry.Topics){
            yield return id;
            Topic root;
            if(Index.TryGetValue(id,out root)&&root.Scope!=null&&entry.TopicDone(id))
                foreach(var child in root.Scope.Members)yield return child.Id;
        }
    }
    public static bool Inherited(Entry entry,Topic topic){
        return topic.Parent!=null&&entry.TopicDone(topic.Parent.Root.Id)&&!entry.TopicDone(topic.Id);
    }
    public bool FromDirection(Topic t){
        return t.Parent!=null&&!For(t).Any(e=>e.TopicDone(t.Id))&&For(t).Any(e=>Inherited(e,t));
    }
    internal static double LocalContribution(Entry entry,Topic topic){
        return Inherited(entry,topic)?1:entry.TopicProgress(topic.Id);
    }
}
}
