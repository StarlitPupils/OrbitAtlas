using System;
using System.Collections.Generic;
using System.Linq;

namespace Orbit {
// A group is a scope of study, not a prerequisite edge. The same topic may
// belong to a track and retain its original branch in the curriculum.
internal sealed class StudyGroup {
    public string Name,Area,Aliases="";
    public Topic Root;
    public Topic[] Members;
    public StudyGroup[] Sections=new StudyGroup[0];
    public string[] Guides=new string[0];
    public bool Matches(string key){
        return Name.IndexOf(key,StringComparison.OrdinalIgnoreCase)>=0||
            Aliases.IndexOf(key,StringComparison.OrdinalIgnoreCase)>=0;
    }
    public bool Exact(string key){
        return string.Equals(Name,key,StringComparison.OrdinalIgnoreCase)||
            Aliases.Length>0&&string.Equals(Aliases,key,StringComparison.OrdinalIgnoreCase);
    }
}
public partial class Model {
    internal List<StudyGroup> Groups {get;private set;}
    void BuildGroups(){
        Groups=new List<StudyGroup>();
        if(!Data.Custom&&Data.Curriculum==CurriculumKind.Computing){
            // Pinned membership excludes papers, custom topics, prerequisites and
            // downstream applications such as distributed neural network training.
            var root=Index["distributed"];
            Func<string,string,StudyGroup> section=(name,csv)=>new StudyGroup{
                Name=name,Area=root.Area,Members=Ids(csv).Select(id=>Index[id]).ToArray()};
            var parts=new[]{
                section("通信、时间与寻址","dist,d_rpc,events,p2p"),
                section("复制与一致性","d_models,cons,d_raft,crdt"),
                section("存储、事务与计算","dstore,ddb,d_batch,transactions"),
                section("协调、容错与验证","d_leader,d_limits,ledger,georep")
            };
            var track=new StudyGroup{Root=root,Name=root.Name,Area=root.Area,Aliases="Distributed Systems",
                Members=parts.SelectMany(p=>p.Members).ToArray(),Sections=parts,
                Guides=new[]{"dist","dsconcepts","ds","dsmit","dsalg","dscompute"}};
            root.Scope=track;
            foreach(var member in track.Members)member.Parent=track;
            Groups.Add(track);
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
