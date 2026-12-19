using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Orbit {
public sealed class LearningGraph {
    public readonly Dictionary<string,int> Depth=new Dictionary<string,int>();
    // Each prerequisite precedes its dependents, even for a custom curriculum.
    internal readonly List<Topic> Order=new List<Topic>();
    public readonly HashSet<string> Continuous=new HashSet<string>();
    public LearningGraph(Model model){
        var remaining=model.Topics.ToDictionary(t=>t.Id,t=>t.Needs.Count);
        var next=model.Topics.SelectMany(t=>t.Needs.Select(n=>new {n,t})).ToLookup(x=>x.n,x=>x.t);
        var ready=new Queue<Topic>(model.Topics.Where(t=>remaining[t.Id]==0));
        while(ready.Count>0){
            var t=ready.Dequeue();Order.Add(t);
            Depth[t.Id]=t.Needs.Count==0?0:1+t.Needs.Max(n=>Depth[n]);
            if(model.Done(t)&&t.Needs.All(Continuous.Contains))Continuous.Add(t.Id);
            foreach(var child in next[t.Id])if(--remaining[child.Id]==0)ready.Enqueue(child);
        }
        if(Depth.Count!=model.Topics.Count)throw new InvalidDataException("必要先修关系有循环或缺少知识点。");
    }
}
}
