using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Orbit {
public sealed class Textbook {
    public string Id, Title, Subject, Authors, Source, Url;
    public bool Course;
    public int Level;
    public string[] TopicIds;
    public string Citation {get{return Title+"  ·  "+Authors;}}
    internal string CatalogFocus="";
    public string Focus {
        get{
            switch(Id){
                case "dist":return "系统总览";
                case "dsconcepts":return "入门与设计";
                case "ds":return "数据工程";
                case "dsmit":return "论文与实验";
                case "dsalg":return "算法与证明";
                case "dscompute":return "进阶理论";
                default:return CatalogFocus;
            }
        }
    }
    public string SearchText {get{return Subject+" "+Citation+" "+Source+" "+Focus+
        (CatalogFocus==""&&Focus!=""?" 分布式系统 Distributed Systems":"")+(Id=="ds"?" DDIA 设计数据密集型应用":Id=="dsmit"?" MIT 6.824":Id=="dsconcepts"?" 分布式系统：概念与设计":"")+(Id=="mitcs"?" CLRS":Id=="cmusys"?" CSAPP CS:APP":Id=="notes"?" SICP":"");}}
    internal string GuideLabel(Model model){
        return model.Groups.Any(g=>g.Root!=null&&g.Guides.Contains(Id))?Focus:"";
    }
    public string Origin {get{return Course?"高校课程书目":Url!=null?"专业参考资料":"专业书目";}}
    public string Link {get{return Url??"https://search.worldcat.org/search?q="+Uri.EscapeDataString(Title+" "+Authors.Split(',')[0]);}}
    public Entry Record(Model model){return model.Data.Entries.FirstOrDefault(e=>e.TextbookId==Id);}
    public List<Topic> Coverage(Model model){
        return TopicIds.Where(model.Index.ContainsKey).Select(id=>model.Index[id]).ToList();
    }
    // A survey may be recommended for a whole field without completing every
    // research branch. Users can explicitly include the direction in the editor.
    internal List<Topic> DefaultCoverage(Model model){
        // The pre-1.3.8 Android book also pointed to the broader desktop and
        // cross-platform survey. Keep that link for discovery and saved editions.
        return Coverage(model).Where(t=>(t.Scope==null||!t.Scope.ConfirmBookScope)&&
            !(Id=="mobile"&&t.Id=="mobile")).ToList();
    }
    public Entry NewEntry(Model model,int state){
        var scope=DefaultCoverage(model);
        return new Entry{Title=Title,TextbookId=Id,Kind=Id=="dsmit"?"课程":"书籍",State=state,Topics=scope.Select(t=>t.Id).ToList(),
            Level=Level,ManualLevel=true,Category=BookAdvisor.Category(scope)};
    }
}
public static class ReadingList {
    static readonly Dictionary<string,Textbook> byId=new Dictionary<string,Textbook>();
    static readonly ILookup<string,Textbook> byTopic;
    public static IEnumerable<Textbook> Books {get{return byId.Values;}}
    static IEnumerable<string[]> Rows(string name){
        using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(name))){
            string line;
            while((line=reader.ReadLine())!=null){
                if(line.Length==0||line[0]=='#')continue;
                yield return line.Split('|');
            }
        }
    }
    static ReadingList(){
        foreach(var v in Rows("textbooks")){
            var b=new Textbook{Id=v[0],Level=int.Parse(v[1]),Subject=v[2],Title=v[3],Authors=v[4],TopicIds=v[5].Split(','),CatalogFocus=v.Length>6?v[6]:""};
            byId.Add(b.Id,b);
        }
        foreach(var v in Rows("book-sources")){
            var b=byId[v[0]];
            if(b.Url!=null||new Uri(v[3]).Scheme!="https")throw new InvalidDataException("教材来源无效："+b.Id);
            b.Course=v[1]=="course";b.Source=v[2];b.Url=v[3];
        }
        byTopic=Books.SelectMany(b=>b.TopicIds.Select(id=>new{id,b})).ToLookup(p=>p.id,p=>p.b);
    }
    public static Textbook Find(string id){
        Textbook b;
        return id!=null&&byId.TryGetValue(id,out b)?b:null;
    }
    public static List<Textbook> For(Model m,Topic t){
        var candidates=byTopic[t.Id].ToList();
        if(candidates.Count==0){
            // For custom topics and newly announced papers suggest background,
            // without treating the book as evidence of having read a paper.
            candidates.AddRange(t.Needs.Concat(t.Helpful).SelectMany(id=>byTopic[id]));
            if(candidates.Count==0)candidates.AddRange(m.Topics.Where(n=>n.Branch==t.Branch&&n.Area==t.Area).SelectMany(n=>byTopic[n.Id]));
            if(candidates.Count==0)candidates.Add(byId["method"]);
        }
        var owned=m.For(t).Where(e=>e.IsTextbook&&e.Topics.Contains(t.Id)).Select(e=>Find(e.TextbookId)).Where(b=>b!=null);
        var direction=t.Scope;
        if(direction==null&&t.Parents.Count>1)
            direction=t.Parents.FirstOrDefault(g=>g.Root.Id==m.Planner.FocusId);
        return owned.Concat(candidates).Distinct()
            .OrderByDescending(b=>m.For(t).Any(e=>e.TextbookId==b.Id&&e.State==1))
            .ThenByDescending(b=>m.For(t).Any(e=>e.TextbookId==b.Id))
            .ThenBy(b=>direction==null?0:direction.GuideRank(b.Id))
            .ThenByDescending(b=>b.Course).ThenBy(b=>Math.Abs(b.Level-t.Level))
            .ThenBy(b=>b.Level).ThenBy(b=>b.Id,StringComparer.Ordinal).ToList();
    }
    // Direction guides include specialist texts that cover only part of the
    // direction. Keep these distinct from the book's actual credit scope.
    public static List<Textbook> GuidesFor(Model model,Topic topic){
        if(topic.Scope==null)return For(model,topic);
        return topic.Scope.Guides.Select(Find).Where(b=>b!=null).ToList();
    }
    public static string Label(Textbook b,Topic t){
        if(t.Scope!=null&&b.Focus!="")return b.Focus;
        return !b.TopicIds.Contains(t.Id)||b.Id=="mobile"&&t.Id=="mobile"?"背景读物":t.Level==5?"研究基础":"推荐教材";
    }
}
}
