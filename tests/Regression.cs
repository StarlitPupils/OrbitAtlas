using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Orbit;

class Regression {
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
    static void ValidateRoute(Model model){
        var visited=new HashSet<string>(model.Topics.Where(model.Done).Select(t=>t.Id));
        foreach(var t in model.Route()){
            Check(t.Needs.All(visited.Contains),"Route violates prerequisites for "+t.Id);
            Check(visited.Add(t.Id),"Duplicate route topic");
        }
        Check(visited.Count==model.Topics.Count,"Incomplete route");
    }
    static List<Direction> Board(Model model){
        var board=model.Planner.Board();
        Check(board.Count==Math.Min(6,model.Topics.Count(t=>!model.Done(t))),"Candidate count");
        Check(board.Select(d=>d.Target.Id).Distinct().Count()==board.Count,"Duplicate candidates");
        if(board.Count>0)Check(board.Sum(d=>d.BeforeTenths)==1000&&board.Sum(d=>d.AfterTenths)==1000,"Shares must sum to 100%");
        foreach(var d in model.Planner.Scores){
            Check(d.FirstStep!=null&&!model.Done(d.FirstStep)&&model.Missing(d.FirstStep).Count==0,"Unreachable first step");
            Check(d.BaseFit>=0&&d.BaseFit<=100&&d.PlanFit>=0&&d.PlanFit<=100,"Fit range");
            if(!d.Ready)Check(d.PlanFit<=56&&d.Missing.Contains(d.FirstStep),"Unmet prerequisite gate");
        }
        return board;
    }
    static void VerifyLight(){
        var data=new Library{Custom=true,Dimensions=new List<string>{"A","B","C"}};
        Action<string,string[]> add=(id,needs)=>data.Extra.Add(new Topic{Id=id,Area="A",Branch="chain",Level=1,Name=id,Needs=needs.ToList()});
        add("a",new string[0]);add("b",new[]{"a"});add("c",new[]{"b"});add("x",new string[0]);add("y",new[]{"x"});add("join",new[]{"c","y"});
        data.Extra[2].Helpful.Add("y");
        Check(new Model(data).Graph.Continuous.Count==0,"Cold graph");
        var progress=new Entry{State=2,Total=1,Page=1,Topics=new List<string>{"a","c","x","y","join"}};data.Entries.Add(progress);
        var gap=new Model(data);
        Check(gap.Graph.Depth["join"]==3&&gap.Graph.Depth["x"]==0,"Horizontal layers");
        Check(gap.Graph.Continuous.SetEquals(new[]{"a","x","y"}),"Laser crossed a gap, a support link or a missing join input");
        progress.Topics.Remove("join");var missing=new Model(data).Planner.Get(data.Extra.Last());
        Check(!missing.Ready&&missing.FirstStep.Id=="b","Plan cannot cross an out-of-order completion");
        progress.Topics.Add("join");progress.Topics.Add("b");
        Check(new Model(data).Graph.Continuous.Count==6,"Closed gap should illuminate complete paths");
    }
    static FrontierSnapshot Feed(string items,FrontierSnapshot prior,CurriculumKind kind=CurriculumKind.Computing){
        string rss="<rss><channel><lastBuildDate>Thu, 10 Dec 2026 17:55:45 +0000</lastBuildDate>"+items+"</channel></rss>";
        using(var stream=new MemoryStream(Encoding.UTF8.GetBytes(rss)))return Frontier.Parse(stream,prior,DateTime.UtcNow,kind);
    }
    static string Item(string id,string title,string category){
        return "<item><guid>oai:arXiv.org:"+id+"</guid><category>"+category+"</category><title>"+title+"</title><pubDate>Thu, 10 Dec 2026 00:00:00 -0500</pubDate></item>";
    }
    static void VerifyFeed(Model core){
        var f=Feed(Item("2612.00001v1","A &amp; B","cs.DB")+Item("2612.00002v1","Unmapped","misc"),new FrontierSnapshot());
        Check(f.Items.Count==1&&f.Items[0].Title=="A & B","Feed parsing");
        f=Feed(Item("2612.00001v2","Revised","cs.DB"),f);
        Check(f.Items.Single().Version==2&&f.Items[0].DateUtc.Hour==5,"Revision dedupe / source time");
        var t=Frontier.Topics(f,core).Single();var lib=new Library{FocusTopicId=t.Id};var m=new Model(lib,new[]{t});
        Check(m.Graph.Depth[t.Id]>m.Graph.Depth["sql"]&&Frontier.ArticleUrl(t)=="https://arxiv.org/abs/2612.00001v2","Research integration");
        m.KeepReferencedPapers(lib);Check(new Model(lib).Index.ContainsKey(t.Id)&&lib.Extra.Count==1,"Pinned after cache rotation");
        foreach(var other in new[]{new Library{Entries=new List<Entry>{new Entry{Topics=new List<string>{t.Id}}}},
            new Library{Measures=new List<Measure>{new Measure{Topics=new List<string>{t.Id}}}},
            new Library{Extra=new List<Topic>{new Topic{Id="personal",Area=t.Area,Branch="test",Needs=new List<string>{t.Id}}}}}){
            m.KeepReferencedPapers(other);Check(new Model(other).Index.ContainsKey(t.Id),"Linked research survives without a feed file");
        }
        var legacyMeasure=new Measure{Area="人工智能",Own=1,Reference=1};
        var legacyData=new Library{Measures=new List<Measure>{legacyMeasure}};
        new Model(legacyData,new[]{t});Check(legacyMeasure.Topics.Contains("ml")&&!legacyMeasure.Topics.Contains("modelaudit"),"Legacy measurements cannot cover new curriculum automatically");
        var practiced=new Library();practiced.Practices.Add(new Practice{Utc=DateTime.UtcNow,TopicId=t.Id,Correct=1,Total=1});
        m.KeepReferencedPapers(practiced);Check(new Model(practiced).Index.ContainsKey(t.Id),"Self-tested papers remain pinned");
        var userOnly=new Library{Custom=true};Check(new Model(userOnly,new[]{t}).Topics.Count==0,"Isolated subjects");
        var emptyFeed=Feed("",f);Check(emptyFeed.Items.Count==1,"Empty announcement keeps previous readings");
        string dir=Path.Combine(Path.GetTempPath(),"scipower-feed-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
        try{
            string path=Path.Combine(dir,"frontier.xml");Frontier.Save(path,f);Frontier.Save(path,f);
            Check(Frontier.Load(path).Items.Single().Version==2,"Offline cache");
            File.WriteAllText(path,"<broken>");Check(Frontier.Load(path).Items.Count==1,"Cache backup recovery");
        }finally{foreach(var file in Directory.GetFiles(dir))File.Delete(file);Directory.Delete(dir);}
    }
    static void CheckAxisTree(List<AbilityAxis> axes){
        Check(axes.Count<=8,"A chart exceeded eight axes");
        foreach(var a in axes.Where(a=>a.IsGroup)){
            Check(a.Children.Count>=2&&a.Children.Sum(b=>b.Total)==a.Total&&
                a.Children.Sum(b=>b.Completed)==a.Completed&&a.Children.Sum(b=>b.Practiced)==a.Practiced,
                "Invalid group or lost evidence "+a.Name);
            CheckAxisTree(a.Children);
        }
    }
    static void CheckBranchCoverage(Model m,string area){
        var axes=m.AbilityAxes(area);CheckAxisTree(axes);
        var leaves=axes.SelectMany(a=>a.Leaves()).ToList();
        var groups=m.Topics.Where(t=>t.Area==area).ToLookup(t=>t.Branch);
        Check(leaves.Count==groups.Count&&leaves.Select(a=>a.Name).Distinct().Count()==groups.Count,"Missing or repeated branch "+area);
        foreach(var leaf in leaves)
            Check(leaf.Next.Area==area&&leaf.Next.Branch==leaf.Name&&groups[leaf.Name].Count()==leaf.Total&&
                m.Assess(groups[leaf.Name]).Score==leaf.Score,"Leaf changed "+leaf.Name);
        foreach(var axis in axes.Where(a=>a.IsGroup)){
            var direct=m.Assess(axis.Leaves().SelectMany(a=>groups[a.Name]));
            Check(direct.Score==axis.Score&&direct.Estimate==axis.Estimate&&
                  direct.SampleCoverage==axis.SampleCoverage&&direct.Calibrated==axis.Calibrated,"Group must use topic weights");
        }
    }
    static void VerifyChartGroups(){
        var lib=new Library();
        lib.Entries.Add(new Entry{State=2,Total=5,Page=5,Evidence=3,Topics=new List<string>{"app_kotlin","d_rpc"}});
        lib.Measures.Add(new Measure{Area="软件与信息系统",Test="A",Own=8,Reference=10,ReferenceModel=Measure.Standard,Topics=new List<string>{"app_nav"}});
        lib.Practices.Add(new Practice{Utc=DateTime.UtcNow,TopicId="app_http",Mode=1,Correct=7,Total=10});
        var snapshot=Feed(Item("2612.00091v1","Programming","cs.PL"),new FrontierSnapshot());
        var cs=new Model(lib,Frontier.Topics(snapshot,new Model(lib)));
        string area=cs.Index["appdev"].Area;
        var software=cs.AbilityAxes(area);
        Check(software.Count==6&&software.SelectMany(a=>a.Leaves()).Count()==17,"Software and frontier grouping");
        var mobile=software.Single(a=>a.Name=="Android 开发");
        Check(mobile.Children.Count==8&&mobile.Total==28&&mobile.Practiced==1&&mobile.Calibrated==1&&mobile.Completed==1&&
            mobile.Leaves().All(a=>a.Next.Area==area),"Android stays separate from shared RPC");
        Check(mobile.Score!=mobile.Children.Average(a=>a.Score),"Do not average compressed scores");
        Check(cs.AbilityAxes(cs.Index["ml"].Area).Count==7,"AI groups");
        CheckBranchCoverage(cs,area);
        foreach(var data in new[]{new Library(),Library.Mathematics(),Library.Physics()}){
            var initial=new Model(data);int n=0;
            var papers=initial.Areas.Select(a=>new Topic{Area=a,Branch="前沿研读 · "+a,Id="paper"+(++n),
                PaperId="2612.1000"+n,Level=5,Name="研读"}).ToList();
            var live=new Model(data,papers);
            foreach(var a in initial.Areas){
                CheckBranchCoverage(initial,a);CheckBranchCoverage(live,a);
                Check(live.AbilityAxes(a).Sum(axis=>axis.Total)==initial.AbilityAxes(a).Sum(axis=>axis.Total)+1,"New research missing");
            }
        }
        foreach(int n in new[]{0,1,2,8,9,17,64,65,129}){
            var custom=new Library{Custom=true,Dimensions=Enumerable.Range(0,11).Select(i=>"Area"+i).ToList()};
            for(int i=0;i<n;i++)custom.Extra.Add(new Topic{Area="Area0",Branch="Branch "+i,Name="Test",Level=i%5+1,Id="item"+i});
            custom.Entries.Add(new Entry{State=2,Total=10,Page=10,Evidence=3,Topics=new List<string>{"item0"}});
            var m=new Model(custom);
            CheckBranchCoverage(m,"Area0");
            var top=m.AbilityAxes();CheckAxisTree(top);
            Check(top.SelectMany(a=>a.Leaves()).Select(a=>a.Name).SequenceEqual(m.Areas)&&
                m.Overall(top).Score==m.Areas.Average(a=>m.Score(a)),"Equal area weights above the display limit");
            if(n<=8)Check(m.AbilityAxes("Area0").Count==n,"Small charts should not be regrouped");
            if(n>8){
                for(int i=0;i<n-1;i++)custom.Extra[i].Branch="专题 / "+i;
                var named=new Model(custom);CheckBranchCoverage(named,"Area0");
                Check(named.AbilityAxes("Area0").Single(a=>a.Name=="专题").Leaves().Count()==n-1,"Named subgroup and nested overflow");
            }
        }
        Console.WriteLine("PASS eight-axis limit, 17 software branches, live feeds, custom groups, recursive overflow and weighted scores.");
    }
    static void VerifyPointScale(){
        Check(Model.Compress(0)==0&&Model.Compress(1)==100&&Model.Compress(-1)==0&&Model.Compress(2)==100,"Point boundaries");
        Check(Math.Abs(Model.Compress(.01)-19.9526231497)<1e-8,"Low evidence anchor");
        // A hypothetical 120-point peak reduces all points by the same 100/120.
        double high=Math.Pow(1.2,1/.35),mid=Math.Pow(.6,1/.35),low=Math.Pow(.3,1/.35);
        Check(Model.Compress(high,high)==100&&Math.Abs(Model.Compress(mid,high)-50)<1e-9&&
              Math.Abs(Model.Compress(low,high)-25)<1e-9&&Math.Abs(Model.Compress(mid,mid)-60)<1e-9,"Scale only after exceeding the ceiling");
        double last=0;
        for(int i=1;i<10000;i++){
            double input=i/10000.0,old=Math.Pow(input,1.6),score=Model.Compress(input);
            Check(score>last&&score>300*old/(1+2*old)&&score<100,"Score order / unexpected saturation");
            Check(Math.Abs(score-100*Math.Pow(input,.35))<1e-10,"Power scale of weighted evidence");
            last=score;
        }
        Check(Model.Points(.002)=="< 0.01"&&Model.Points(.16)==.16.ToString("0.00")&&Model.Points(99.99)=="99.9","Point display near endpoints");
        Console.WriteLine("PASS normalized scores, 9999 intermediate values, bounds, precision and ordering.");
    }
    static void VerifyBookCredit(){
        var lib=new Library{Custom=true,Dimensions=Enumerable.Range(0,12).Select(i=>"Area "+i).ToList()};
        lib.Extra.Add(new Topic{Id="t",Name="Topic",Area="Area 0",Branch="B",Level=1});
        Func<AbilityAxis> evaluate=()=>{
            var m=new Model(lib.Copy());var axes=m.AbilityAxes();var total=m.Overall(axes);
            Check(Math.Abs(total.Score-total.ReadingPoints-total.KnowledgePoints)<1e-9&&total.Score<=100,"Total components");
            Check(axes.All(a=>a.Score==0||a.Leaves().Any(t=>t.Name=="Area 0")),"Reading points leaked to empty axes");
            return total;
        };
        var e=new Entry{Title="Book",Page=0,Total=100,State=0};
        lib.Entries.Add(e);
        Check(evaluate().Score==0,"Planned book credited");
        e.State=1;e.Page=50;
        Check(evaluate().Score==6,"Half read unlinked book");
        e.State=2;e.Page=100;
        Check(evaluate().Score==10&&evaluate().Completed==0,"Completed unlinked book");
        lib.Entries.Add(new Entry{Title="《 B o o k 》",State=2,Page=100,Total=100});
        lib.Entries.Add(new Entry{Title="Course",Kind="课程",State=2,Page=100,Total=100});
        lib.Entries.Add(new Entry{Title="Plan",BookIds=new List<string>{e.Id}});
        Check(evaluate().Score==10,"Duplicate title, plan, or course counted");
        e.Topics.Add("t");
        var linked=evaluate();
        Check(linked.ReadingPoints==10&&Math.Abs(linked.Score-(10+90*Math.Pow(.28,.35)/12))<1e-9,
            "An overview group counted a book twice");
        lib.Entries.Add(new Entry{Title="Second",State=2,Page=100,Total=100});
        Check(evaluate().ReadingPoints==15&&evaluate().Score>linked.Score,"Second distinct book");
        lib.Entries.Add(new Entry{Title="Third",State=2,Page=100,Total=100});
        Check(evaluate().ReadingPoints==18,"Diminishing third book");
        lib.Entries.Clear();
        Check(evaluate().Score==0,"Deleted books retained");
        lib.Dimensions=new List<string>{"Area 0"};
        lib.Entries.Add(e);
        lib.SetCalibration("Area 0",new Measure{Topics=new List<string>{"t"},Own=90,Reference=90});
        Check(evaluate().Score==100,"Reading should not exceed a fully calibrated subject");
        Console.WriteLine("PASS reading credit, plans, custom books, title aliases, empty axes, multi-level charts, ceiling and deletion.");
    }
    static void VerifySingleBooks(){
        var scores=new List<double>();
        int topicCount=0;
        foreach(var lib in new[]{new Library(),Library.Mathematics(),Library.Physics()}){
            var core=new Model(lib);
            foreach(var book in ReadingList.Books){
                var e=book.NewEntry(core,2);
                if(e.Topics.Count==0||e.Kind!="书籍")continue;
                e.Total=e.Page=300;e.Schedule=new PageSchedule();
                var data=lib.Copy();data.Entries.Add(e);
                var m=new Model(data);var axes=m.AbilityAxes();
                double score=m.Overall(axes).Score;
                Check(score>=10&&score<=20,lib.Name+" single-book score "+book.Id+" "+score);
                Check(axes.All(a=>a.Score>=0&&a.Score<=100),"Single-book axis outside bounds");
                scores.Add(score);
            }
            foreach(var t in core.Topics){
                var data=lib.Copy();
                data.Entries.Add(new Entry{Kind="书籍",Title=t.Name,Total=300,Page=300,State=2,Topics=new List<string>{t.Id}});
                var single=new Model(data);
                Check(single.Overall(single.AbilityAxes()).Score>=10,"Single-topic book invisible: "+t.Id);
                topicCount++;
            }
        }
        scores.Sort();
        Check(scores.Count>=455&&topicCount>=1068,"Missing book / subject test cases");
        Console.WriteLine("PASS {0} single-book subject cases, min {1:F4}, median {2:F4}, max {3:F4}, {4} single-topic books.",
            scores.Count,scores.First(),(scores[(scores.Count-1)/2]+scores[scores.Count/2])/2,scores.Last(),topicCount);
    }
    static void VerifyAbilities(Model core){
        var main=core.AbilityAxes();
        Check(main.Select(a=>a.Name).SequenceEqual(core.Areas),"Overview order");
        foreach(var a in main){
            var children=core.AbilityAxes(a.Name);
            Check(children.Count>=3&&children.Sum(b=>b.Total)==a.Total,"Every topic belongs to a branch");
            Check(children.All(b=>b.Score==0&&b.Estimate==0),"Unstudied branches start at zero");
        }
        var lib=new Library{Custom=true,Dimensions=new List<string>{"A","B","C"}};
        lib.Extra.Add(new Topic{Id="a",Area="A",Branch="shared",Level=1});
        lib.Extra.Add(new Topic{Id="b",Area="A",Branch="shared",Level=3});
        lib.Extra.Add(new Topic{Id="c",Area="A",Branch="partial",Level=5});
        lib.Extra.Add(new Topic{Id="d",Area="B",Branch="shared",Level=1});
        lib.Entries.Add(new Entry{State=2,Total=10,Page=10,Evidence=3,Topics=new List<string>{"b"}});
        lib.Entries.Add(new Entry{State=1,Total=10,Page=5,Topics=new List<string>{"c"}});
        lib.Measures.Add(new Measure{ReferenceModel=Measure.Standard,Area="A",Own=70,Reference=80,Topics=new List<string>{"a"}});
        lib.Measures.Add(new Measure{ReferenceModel=Measure.Standard,Area="B",Own=90,Reference=60,Topics=new List<string>{"d"}});
        var m=new Model(lib);var branches=m.AbilityAxes("A");var first=branches[0];
        Check(first.Calibrated==1&&first.Completed==1&&first.Total==2&&first.Next.Id=="a","Scoped calibration and study counts");
        double level3=Math.Sqrt(3);
        Check(Math.Abs(first.Score-100*Math.Pow((.875+level3*.78)/(1+level3),.35))<1e-8,"Weighted branch score");
        Check(Math.Abs(first.Estimate-100*Math.Pow(level3*.78/(1+level3),.35))<1e-8,"Independent record estimate");
        Check(Math.Abs(branches[1].Score-100*Math.Pow(.5*.28*.65,.35))<1e-8,"Partial evidence in an uncalibrated branch");
        Check(m.AbilityAxes("B").Single().Score==100&&m.AbilityAxes("C").Count==0,"Same names in separate dimensions, cap and empty area");
        Check(m.AbilityAxes().All(a=>a.Score==m.Score(a.Name)),"Overview keeps the original score");
        Check(Math.Abs(m.Overall(m.AbilityAxes()).Score-(m.Score("A")+100)/3)<1e-10,"Overall score was normalized more than once");
    }
    static void VerifyMath(Model computing){
        var data=Library.Mathematics();var math=new Model(data);
        Check(data.Copy().IsMath&&!data.Custom&&math.Areas.Length==8&&math.Topics.Count==343,"Built-in mathematics");
        Check(math.Topics.GroupBy(t=>new{t.Area,t.Branch}).Count()==58,"Math branches");
        Check(math.Topics.All(t=>!computing.Index.ContainsKey(t.Id)&&!string.IsNullOrWhiteSpace(t.Outcome)&&t.Level>=1&&t.Level<=5),"Independent math evidence tasks");
        Check(math.Areas.All(a=>Model.Stages.All(stage=>math.Topics.Any(t=>t.Area==a&&t.Stage==stage))),"Math stages by area");
        Check(math.Topics.Sum(t=>t.Needs.Count)==805&&math.Topics.Sum(t=>t.Helpful.Count)==339,"Math edges");
        foreach(var t in math.Topics){
            var links=t.Needs.Concat(t.Helpful).ToList();
            Check(links.Distinct().Count()==links.Count&&links.All(id=>id!=t.Id&&math.Index.ContainsKey(id)),"Invalid math edge "+t.Id);
        }
        VerifyAbilities(math);ValidateRoute(math);Board(math);
        data.FocusTopicId="m_galois";var focused=new Model(data);
        var focus=Board(focused).Single(d=>d.Target.Id==data.FocusTopicId);
        Check(!focus.Ready&&focus.AfterTenths>focus.BeforeTenths&&focused.Planner.OnFocusPath(focused.Route()[0]),"Math goal and reachable prerequisite");
        var book=new Entry{Title="初等数论",State=1,Total=120,Page=30,Topics=new List<string>{"m_integers","m_prime","m_proof","m_logic"}};
        book.RecordChange(null);data.Entries.Add(book.WithProgress(120));
        Check(!new Model(data).Graph.Continuous.Contains("m_prime"),"Math path stops at gap");
        data.Entries[0].Topics.Add("m_division");
        Check(new Model(data).Graph.Continuous.Contains("m_prime"),"Math path resumes");
        data.Measures.Add(new Measure{ReferenceModel=Measure.Standard,Area=math.Index["m_matrix"].Area,Topics=new List<string>{"m_matrix"},Own=3,Reference=4});
        var categories=new[]{"math.LO","math.RT","math.NT","math.CA","math.DG","math.PR","math.CO","math.NA"};
        string mixed=Item("2612.10000v1","Computing","cs.DB")+string.Concat(categories.Select((c,i)=>Item("2612.1100"+i+"v1",c,c)));
        var csFeed=Feed(mixed,new FrontierSnapshot());var mathFeed=Feed(mixed,csFeed,CurriculumKind.Mathematics);
        var papers=Frontier.Topics(mathFeed,math).ToList();
        Check(csFeed.Items.Count==1&&papers.Count==8&&papers.Select(t=>t.Area).Distinct().Count()==8,"Separate RSS categories");
        Check(papers.All(p=>p.Needs.Contains("m_research")&&p.Needs.All(math.Index.ContainsKey)),"Math paper prerequisites");
        Check(!Frontier.Topics(mathFeed,computing).Any()&&!Frontier.Topics(csFeed,math).Any()&&new Model(data,Frontier.Topics(csFeed,computing)).Topics.Count==343,"No mixed paper topics");
        var live=new Model(data,papers);ValidateRoute(live);Board(live);
        data.FocusTopicId=papers[0].Id;live.KeepReferencedPapers(data);
        var dir=Path.Combine(Path.GetTempPath(),"scipower-math-"+Guid.NewGuid().ToString("N"));
        string path=Path.Combine(dir,"mathematics.xml"),csPath=Path.Combine(dir,"library.xml");
        try{
            Repository.Save(computing.Data,csPath);var before=File.ReadAllBytes(csPath);
            Repository.Save(data.Copy(),path);var loaded=new Model(Repository.Load(path));
            Check(loaded.Data.IsMath&&loaded.Data.Entries.Single().History.Count==2&&loaded.Data.Measures.Single().Own==3,"Math persistence");
            Check(loaded.Index[loaded.Data.FocusTopicId].PaperId==papers[0].PaperId&&loaded.Topics.Count==math.Topics.Count+1,"Offline math reading");
            Check(before.SequenceEqual(File.ReadAllBytes(csPath))&&!Repository.Load(csPath).IsMath,"Computing file remains separate");
            var custom=new Model(new Library{Custom=true,Name="数学"});Check(!custom.Data.IsMath&&custom.Topics.Count==0,"Same-name custom course");
        }finally{File.Delete(path);File.Delete(csPath);Directory.Delete(dir);}
    }
    static void VerifyAssessment(){
        var lib=new Library{Custom=true,Dimensions=new List<string>{"A","B"}};
        Func<string,int,string[],Topic> add=(id,level,needs)=>{
            var t=new Topic{Id=id,Name=id,Area="A",Branch=id,Level=level,Needs=needs.ToList()};
            lib.Extra.Add(t);return t;
        };
        var root=add("root",1,new string[0]);
        var left=add("left",2,new[]{"root"});
        var right=add("right",2,new[]{"root"});
        var join=add("join",3,new[]{"left","right"});
        var peer=add("peer",3,new string[0]);
        var top=add("top",5,new string[0]);
        top.Helpful.Add("root");top.Area="B";
        Func<string,Topic,Entry> book=(name,t)=>new Entry{Title=name,State=2,Total=100,Page=100,Topics=new List<string>{t.Id}};
        lib.Entries.Add(book("Book A",join));
        Func<KnowledgeEvidence> sample=()=>new Model(lib).EvidenceFor(join);
        var first=sample();
        Check(first.Reading==.28&&first.BookCount==1&&first.GapDiscount==.24,"Single book and missing prerequisites");
        lib.Entries.Add(book("《ＢＯＯＫ a》",join));
        var unused=book("Unused",join);unused.State=0;lib.Entries.Add(unused);
        Check(sample().Reading==first.Reading&&sample().BookCount==1,"No gain from a duplicate copy or planned book");
        lib.Entries.Add(book("Book B",join));double second=sample().Reading;
        lib.Entries.Add(book("Book C",join));double third=sample().Reading;
        Check(second>first.Reading&&third>second&&third-second<second-first.Reading,"Diminishing book gains");
        lib.Entries.Reverse();
        Check(sample().Reading==third,"Independent of insertion order");
        lib.Entries.RemoveAll(b=>b.Title=="Book C");
        Check(sample().Reading==second,"Undo secondary book credit");
        for(int i=0;i<48;i++)lib.Entries.Add(book("More "+i,join));
        Check(sample().Reading<.43&&sample().BookCount==50,"Reading alone cannot reach the recall tier");
        lib.Entries.RemoveAll(b=>b.Title.StartsWith("More "));
        var p=book("Part",join);p.State=1;p.Page=50;lib.Entries.Add(p);
        Check(sample().Reading>second&&sample().Reading<third,"Partial secondary book");
        lib.Entries.Remove(p);
        var catalog=book("Custom title",peer);catalog.TextbookId="mitcs";lib.Entries.Add(catalog);
        lib.Entries.Add(book(ReadingList.Find("mitcs").Title,peer));
        var duplicate=book("Renamed",peer);duplicate.TextbookId="mitcs";lib.Entries.Add(duplicate);
        var mech=book("力学一",top);mech.TextbookId="mech";lib.Entries.Add(mech);
        var taylor=book("力学二",top);taylor.TextbookId="taylor";lib.Entries.Add(taylor);
        lib.Entries.Add(book("Classical Mechanics",top));
        var api=book("API",left);api.TextbookId="api";lib.Entries.Add(api);
        var patterns=book("Patterns",left);patterns.TextbookId="apipatterns";lib.Entries.Add(patterns);
        var m=new Model(lib);
        Check(m.EvidenceFor(top).BookCount==2&&m.EvidenceFor(top).Reading==second,"Same title, distinct authors, anonymous copy");
        Check(m.EvidenceFor(left).BookCount==1,"Catalog aliases of the same book");
        var copies=new Library();
        copies.Entries.Add(api);copies.Entries.Add(patterns);
        var aliases=new Model(copies);
        Check(aliases.Overall(aliases.AbilityAxes()).ReadingPoints==10,"One book credited twice through catalog aliases");
        lib.Entries.Remove(api);lib.Entries.Remove(patterns);
        Check(m.EvidenceFor(peer).BookCount==1&&m.EvidenceFor(peer).Reading==.28,"Catalog title, imported copy and a renamed edition");
        Check(m.DifficultyWeight(root)==1&&m.DifficultyWeight(top)==3&&
            m.DifficultyWeight(peer)<m.DifficultyWeight(join)&&m.DifficultyWeight(join)<m.DifficultyWeight(top),"Depth, breadth and level ordering");
        Check(Math.Abs(m.DifficultyWeight(join)-Math.Sqrt(3)*(1+.15*2/5+.1/3))<1e-10,"Structural weight");
        Check(m.EvidenceFor(top).GapDiscount==0,"Helpful topics do not penalize ability");
        lib.Entries.Add(book("L",left));var half=sample();
        Check(half.GapDiscount>0&&half.GapDiscount<first.GapDiscount&&half.GapTopicId=="right","One missing direct input");
        lib.Entries.Add(book("R",right));var distant=sample();
        Check(Math.Abs(distant.GapDiscount-.072)<1e-10&&distant.GapTopicId=="root","Do not count a diamond ancestor twice");
        var prerequisite=book("Partial",root);prerequisite.Page=50;prerequisite.State=1;lib.Entries.Add(prerequisite);
        Check(Math.Abs(sample().GapDiscount-.036)<1e-10,"Partial credit for a distant prerequisite");
        prerequisite.Page=100;prerequisite.State=2;
        Check(sample().GapDiscount==0&&sample().Value==second,"Filling every gap restores full evidence");
        lib.Entries.Remove(prerequisite);
        Check(sample().Value==distant.Value,"Rolling back a prerequisite reopens the right gap");

        var today=DateTime.Today.AddHours(12).ToUniversalTime();
        Func<int,int,int,int,Practice> test=(days,mode,correct,count)=>new Practice{
            Utc=today.AddDays(-days),Mode=mode,Correct=correct,Total=count,TopicId=join.Id};
        lib.Practices.Add(test(0,1,8,10));
        var point=sample();var ci=point.Intervals.Single();
        Check(Math.Abs(ci.Low-.49016247)<1e-6&&Math.Abs(ci.High-.94331785)<1e-6,"Wilson reference limits for 8/10");
        lib.Practices.Add(test(0,1,8,10));
        Check(sample().Intervals.Single().Count==10&&Math.Abs(sample().Value-point.Value)<1e-10,"Same day cap on precision");
        lib.Practices.Add(test(1,1,8,10));var repeat=sample().Intervals.Single();
        Check(repeat.Low>ci.Low&&repeat.High<ci.High,"Cross-day evidence narrows accuracy limits");
        lib.Practices.Add(test(2,0,0,5));lib.Practices.Add(test(2,2,5,5));
        var mixed=sample();
        Check(mixed.Intervals.Length==3&&mixed.Intervals[0].Low==0&&mixed.Intervals[2].High==1&&
            mixed.EffectiveCount==30&&mixed.Value>0&&mixed.Value<1,"Separate modes and extreme outcomes");
        m=new Model(lib);var axes=m.AbilityAxes();var all=m.Overall(axes);
        Check(all.Sampled==1&&axes[1].Sampled==0&&
            all.SampleCoverage>0&&all.SampleCoverage==axes[0].SampleCoverage/2,"Weighted coverage for local self-tests");
        Check(axes[0].Supplemented==1&&axes[0].Discounted>0&&axes[1].Discounted==0,"Count only active adjustments");
        lib.SetCalibration("A",new Measure{Topics=new List<string>{"join"},Own=60,Reference=80});
        var fixedScore=sample();
        Check(fixedScore.Value==.75&&fixedScore.Estimate==mixed.Estimate&&
            new Model(lib).AbilityAxes()[0].Sampled==0,"Benchmark remains fixed independent of the record estimate");
        Console.WriteLine("PASS book deduplication, diminishing returns, structural difficulty, direct and indirect gaps, Wilson intervals and calibration isolation.");
    }
    static void VerifyPractice(){
        var lib=new Library{Custom=true,Dimensions=new List<string>{"A","B","C"}};
        var t=new Topic{Id="q",Area="A",Branch="I",Name="q",Level=2};lib.Extra.Add(t);
        var partial=new Entry{State=2,Page=5,Total=10,Evidence=2,Topics=new List<string>{"q"}};
        lib.Entries.Add(partial);
        double prior=.5*.65*.62;
        var first=new Model(lib);
        Check(Math.Abs(first.EvidenceFor(t).Estimate-prior)<1e-10,"No premium for archiving partial reading");
        var today=DateTime.Today.AddHours(8).ToUniversalTime();
        Func<int,int,int,int,Practice> run=(days,mode,correct,total)=>new Practice{
            TopicId="q",Utc=today.AddDays(-days),Mode=mode,Correct=correct,Total=total,Note="unit test"};
        lib.Practices.Add(run(3,1,9,10));lib.Practices.Add(run(3,1,9,10));
        lib.Practices.Add(run(2,3,5,4));lib.Practices.Add(run(2,0,1,0));
        var sameDay=new Model(lib);
        var e=sameDay.EvidenceFor(t);
        Check(e.Days==1&&e.EffectiveCount==10&&Math.Abs(e.Estimate-(prior*4+7.2)/14)<1e-8,"Same-day cap, mode weight and invalid inputs");
        Check(!e.Due&&e.ReviewDay==DateTime.Today.AddDays(4)&&!sameDay.Done(t),"Practice is independent from completion");
        lib.Practices.Add(run(1,2,9,10));var spaced=new Model(lib);
        var axis=spaced.AbilityAxes("A").Single();
        Check(axis.Practiced==1&&axis.Repeated==1&&axis.Completed==0&&spaced.EvidenceFor(t).ReviewDay==DateTime.Today.AddDays(20),"Spaced evidence");
        Check(axis.Score>sameDay.Score("A")&&axis.Score<100,"Repeated correct practice helps within bounds");
        lib.Practices.Add(run(1,2,0,10));var weak=new Model(lib);
        Check(weak.Reviews().Single()==t&&weak.Score("A")<spaced.Score("A")&&weak.AbilityAxes()[0].Due==1,"Weak daily result and review reminder");
        lib.Practices.Add(run(4,0,1,1));lib.Practices.Add(run(5,0,1,1));lib.Practices.Add(run(6,0,1,1));
        double reference=new Model(lib).Estimate("A");lib.Practices.Add(run(7,1,10,10));
        Check(Math.Abs(reference-new Model(lib).Estimate("A"))<1e-10,"Only latest five distinct dates affect scores");
        lib.Measures.Add(new Measure{ReferenceModel=Measure.Standard,Area="A",Own=100,Reference=80,Topics=new List<string>{"q"}});
        var calibrated=new Model(lib);Check(calibrated.Score("A")==100&&calibrated.Estimate("A")==reference,"Astra takes precedence on its scope");
        var clone=lib.Copy();clone.Practices.RemoveAt(0);Check(clone.Practices.Count+1==lib.Practices.Count,"Practice change isolated to copy");
        var tiny=lib.Copy();tiny.Practices=new List<Practice>{run(2,2,1,1),run(1,2,1,1)};
        Check(new Model(tiny).EvidenceFor(t).ReviewDay==DateTime.Today.AddDays(6),"Two tiny samples cannot trigger long review interval");
        var folder=Path.Combine(Path.GetTempPath(),"practice-"+Guid.NewGuid().ToString("N"));var path=Path.Combine(folder,"subject.xml");
        try{
            Repository.Save(clone,path);var restored=Repository.Load(path);
            Check(restored.Practices.Count==clone.Practices.Count&&restored.Practices.First().Utc==clone.Practices.First().Utc,"Practice XML history");
        }finally{File.Delete(path);Directory.Delete(folder);}
    }
    static void VerifyIndependent(){
        var lib=new Library{Custom=true,Dimensions=new List<string>{"A","B","C"}};
        Action<string,string,string[]> add=(id,area,needs)=>lib.Extra.Add(new Topic{Id=id,Name=id,Level=1,Area=area,Branch=id,Needs=needs.ToList()});
        add("root","A",new string[0]);add("left","A",new[]{"root"});add("right","A",new[]{"root"});add("end","A",new[]{"left","right"});
        add("island","B",new string[0]);
        var cold=new Model(lib);var board=cold.Planner.Board();var before=board.Select(d=>d.AfterTenths).ToArray();
        var single=cold.Planner.Board(1).Single();var match=board.Single(d=>d.Target.Id==single.Target.Id);
        Check(single.AfterTenths==1000&&single.PlanFit<100&&single.PlanFit==match.PlanFit&&single.Percent(false,true)!=single.After,"Single candidate is not automatically a perfect fit");
        Check(before.SequenceEqual(board.Select(d=>d.AfterTenths))&&cold.Planner.Board(0).Count==0,"Stable boards at different limits");
        Check(board.Single(d=>d.Target.Id=="end").RequiredCount==3,"Shared ancestors count only once");
        Check(board.All(d=>d.Factors.All(x=>x>=0&&x<=1)&&d.Percent(true,true)==d.After&&d.Percent(true,false)==d.Before),"Displayed score modes");
        for(int i=0;i<25;i++)add("other"+i,"B",new[]{"island"});
        var expanded=new Model(lib);
        Check(expanded.Planner.Get(expanded.Index["root"]).BaseFit==cold.Planner.Get(cold.Index["root"]).BaseFit,"Unrelated hub cannot rescale independent scores");
        var book=new Entry{State=2,Page=10,Total=10,Evidence=0,Topics=new List<string>{"left","right"}};
        lib.Entries.Add(book);var gap=new Model(lib);var blocked=gap.Planner.Get(gap.Index["end"]);
        Check(!blocked.Ready&&blocked.FirstStep.Id=="root"&&blocked.PlanFit<=56&&gap.AbilityAxes()[0].Gaps==2,"Blocked by transitive gap");
        book.Topics.Add("root");var connected=new Model(lib);var open=connected.Planner.Get(connected.Index["end"]);
        Check(open.Ready&&open.Readiness>blocked.Readiness&&open.BaseFit>blocked.BaseFit,"Completion improves readiness");
        lib.Practices.Add(new Practice{TopicId="right",Mode=1,Total=8,Correct=0,Utc=DateTime.UtcNow});
        var review=new Model(lib);var low=review.Planner.Get(review.Index["end"]);
        Check(low.Weakest.Id=="right"&&low.Readiness<open.Readiness&&low.PlanFit<open.PlanFit,"Assessment affects a dependent recommendation");
        lib.FocusTopicId="end";var focus=new Model(lib);var board2=Board(focus);var chosen=board2.Single(d=>d.Target.Id=="end");
        Check(chosen.PlanFit>chosen.BaseFit&&chosen.Percent(false,false)!=chosen.Percent(false,true),"Chosen goal in independent mode");
        Check(board2.SequenceEqual(board2.OrderByDescending(d=>d.PlanFit)),"Order follows unrounded independent score");
    }
    static void VerifyBenchmark(){
        string dir=Path.Combine(Path.GetTempPath(),"benchmark-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
        var path=Path.Combine(dir,"library.xml");
        try{
            File.WriteAllText(path,"<Library><Measures><Measure><Area>人工智能</Area><Test>older</Test><Own>90</Own><Reference>90</Reference><Topics><string>ml</string></Topics></Measure></Measures></Library>");
            var old=Repository.Load(path);var m=new Model(old);
            Check(old.Measures.Single().Benchmark=="GPT-6.2 Astra"&&old.CurrentMeasure("人工智能")==null,"Identify pre-1.1.1 unversioned calibration");
            Check(m.Score("人工智能")==0&&!m.EvidenceFor(m.Index["ml"]).Calibrated,"Legacy results cannot set current ability");
            var next=old.Copy();
            next.SetCalibration("人工智能",new Measure{Test="latest",Own=60,Reference=80,Topics=new List<string>{"ml"}});
            Repository.Save(next,path);var saved=Repository.Load(path);var active=new Model(saved);
            Check(saved.Measures.Count==2&&saved.CurrentMeasure("人工智能").ReferenceModel=="GPT-6.3 Astra","Persist both calibrations with distinct standards");
            Check(active.EvidenceFor(active.Index["ml"]).Value==.75&&active.AbilityAxes().Sum(a=>a.Calibrated)==1,"Only scoped current calibration affects scores");
            saved.SetCalibration("人工智能",new Measure{Test="repeat",Own=90,Reference=80,Topics=new List<string>{"ml"}});
            Check(saved.Measures.Count==2&&new Model(saved).EvidenceFor(active.Index["ml"]).Value==1,"Cap at 100 and replace only current standard");
            saved.SetCalibration("人工智能",null);
            Check(saved.Measures.Single().Test=="older"&&new Model(saved).Score("人工智能")==0,"Reset preserves legacy history");
        }finally{File.Delete(path);File.Delete(path+".bak");Directory.Delete(dir);}
    }
    static void VerifySharing(){
        var cs=new Model(new Library{FocusTopicId="ml"});var math=Library.Mathematics();
        var settings=new SharingSettings();
        var models=new Dictionary<string,Model>{{"library.xml",cs},{"mathematics.xml",new Model(math)}};
        Func<SubjectSharing> connect=()=>new SubjectSharing(models,settings);
        var ml=cs.Index["ml"];var linear=cs.Index["linear"];var proof=cs.Index["proof"];
        double cold=cs.Planner.Get(ml).BaseFit;
        var network=connect();
        var stats=network.Connections.SelectMany(connection=>connection.Inputs.Select(t=>connection.Source==cs?t.Id+"|"+connection.Target.Id:connection.Target.Id+"|"+t.Id)).ToList();
        Check(stats.Distinct().Count()==316&&stats.Count==stats.Distinct().Count()+network.Connections
            .Where(connection=>connection.Source==cs&&connection.Kind!=TransferKind.Foundation).Count(),"Catalog links and reverse coverage");
        var bundle=network.Connections.Single(connection=>connection.Target==linear);
        Check(network.BuiltInPairs==316&&network.Connections.Select(row=>row.Rule).Distinct().Count()==network.Connections.Count,"Stable built-in rule IDs");
        Check(bundle.Inputs.Length==6&&cs.Planner.Get(ml).BaseFit==cold,"Empty sources must not change independent scores");
        var other=models["mathematics.xml"];
        Check(other.Shared(other.Index["m_linear"]).Demand==1&&other.Shared(other.Index["m_matrix"]).Demand==.5
            &&Board(other).Any(d=>other.Shared(d.Target).Demand>0&&d.Ready),"Cross-subject goals promote an actionable foundation");
        var book=new Entry{Title="Linear textbook",State=1,Total=200,Page=100,Evidence=2,Topics=bundle.Inputs.Select(t=>t.Id).ToList()};
        math.Entries.Add(book);models["mathematics.xml"]=new Model(math);
        connect();
        Check(cs.Active(linear)&&cs.Progress(linear)==.5&&!cs.Done(linear)&&!cs.Graph.Continuous.Contains("linear"),"Partial bundle credit");
        Check(cs.Planner.Get(ml).BaseFit>cold&&!cs.Planner.Get(ml).Ready&&cs.Shared(ml).Foundation>0,"Learning mathematics affects the ML recommendation");
        Check(models["mathematics.xml"].Overall(models["mathematics.xml"].AbilityAxes()).ReadingPoints==6&&
              cs.Overall(cs.AbilityAxes()).ReadingPoints==0&&cs.Score(linear.Area)>0&&cs.Score(ml.Area)==0&&cs.AbilityAxes(linear.Area).Sum(axis=>axis.Shared)==1,"Foundations do not award an application skill");
        Check(cs.For(linear).Count()==0&&cs.Data.Entries.Count==0&&cs.PracticesFor(linear).Count()==0,"Never copy a book to a different subject");
        book=book.WithProgress(200);math.Entries[0]=book;
        math.Entries.Add(new Entry{State=2,Topics=new List<string>{"m_proof"}});
        models["mathematics.xml"]=new Model(math);connect();
        Check(cs.Done(linear)&&cs.Graph.Continuous.Contains("linear")&&cs.Planner.Get(linear)==null,"Full bundle removes a completed candidate");
        Check(cs.Done(proof)&&!cs.Graph.Continuous.Contains("proof"),"Imported proof cannot bridge a gap in logic");
        Check(!cs.Done(ml)&&!cs.Planner.Get(ml).Ready&&cs.Planner.Get(ml).Missing.All(t=>t.Id!="linear"),"Only satisfied prerequisites are removed");
        settings.Disabled.Add(bundle.Rule);connect();
        Check(!cs.Done(linear)&&cs.Progress(linear)==0&&cs.Shared(ml).Foundation>0&&cs.Done(proof),"Disable only one direction");
        settings.Disabled.Clear();connect();
        double estimate=cs.EvidenceFor(linear).Estimate;
        Check(Math.Abs(estimate-.8*.62)<1e-10,"Discounted cross-subject estimate");
        ValidateRoute(cs);Board(cs);Board(models["mathematics.xml"]);connect();
        Check(Math.Abs(estimate-cs.EvidenceFor(linear).Estimate)<1e-10,"Repeated rebuilding is idempotent");
        settings.Paused=true;connect();
        Check(!cs.Done(linear)&&cs.Score(linear.Area)==0&&cs.Planner.Get(ml).BaseFit==cold&&cs.Graph.Continuous.Count==0,"Pausing invalidates all derived state");
        settings.Paused=false;connect();Check(cs.Done(linear),"Resume");
        math.Entries.Clear();models["mathematics.xml"]=new Model(math);connect();
        Check(!cs.Active(linear)&&!cs.Done(proof)&&cs.EvidenceFor(linear).Value==0,"Source retraction removes credit");
        cs.Data.Entries.Add(new Entry{State=2,Evidence=3,Topics=new List<string>{"linear","proof","code"}});
        cs=models["library.xml"]=new Model(cs.Data);connect();other=models["mathematics.xml"];
        var narrow=other.Index["m_linear"];var reverse=other.Index["m_proof"];
        Check(other.Progress(narrow)==.5&&!other.Done(narrow)&&other.Done(reverse),"Reverse overview and comparable progress");
        Check(other.Shared(other.Index["m_round"]).Foundation>0&&!other.Active(other.Index["m_round"]),"Coding supports mathematics without granting numerical analysis");
        var local=other.Data.Copy();
        local.Entries.Add(new Entry{State=2,Evidence=3,Topics=new List<string>{"m_proof"}});
        local.Measures.Add(new Measure{Area=narrow.Area,Own=1,Reference=10,Topics=new List<string>{narrow.Id},ReferenceModel=Measure.Standard});
        other=models["mathematics.xml"]=new Model(local);connect();
        var proofEvidence=other.EvidenceFor(reverse);
        Check(!proofEvidence.Shared&&proofEvidence.BeforeGaps==.78&&proofEvidence.GapTopicId=="m_logic"&&
            Math.Abs(proofEvidence.Value-.78*.76)<1e-10,"No double counting and one discount for missing logic");
        Check(other.EvidenceFor(narrow).Value==.1&&other.EvidenceFor(narrow).Calibrated,"Local same-task measurement takes precedence");

        Func<string,Library> custom=name=>new Library{Name=name,Custom=true,Dimensions=new List<string>{"A"},
            Extra=new List<Topic>{new Topic{Id="one",Area="A",Branch="B",Name="Same",Level=1}}};
        var x=custom("Left");var y=custom("Right");var z=custom("Third");
        x.Practices.Add(new Practice{TopicId="one",Utc=DateTime.UtcNow,Mode=2,Correct=10,Total=10});
        var a=models["a"]=new Model(x);var b=models["b"]=new Model(y);var c=models["c"]=new Model(z);
        connect();Check(b.Score("A")==0,"Same names or IDs do not connect subjects");
        settings.Links.Add(new SubjectLink{From="a",FromId="one",To="b",ToId="one",Equivalent=true});
        settings.Links.Add(new SubjectLink{From="b",FromId="one",To="c",ToId="one",Equivalent=true});
        settings.Links.Add(new SubjectLink{From="missing",FromId="one",To="b",ToId="one"});
        settings.Links.Add(settings.Links.First());
        network=connect();
        Check(network.Unavailable.Count==2&&b.Score("A")>0&&b.Score("A")<a.Score("A")&&c.Score("A")==0,"Practice credit once, no relays, stale and duplicate rules ignored");
        Check(!b.Active(b.Topics[0])&&!b.Done(b.Topics[0])&&!b.Data.Practices.Any()&&!b.Reviews().Any(),"Practice is not transferred as progress or review");
        y.Practices.Add(new Practice{TopicId="one",Utc=DateTime.UtcNow,Mode=1,Correct=0,Total=10});
        b=models["b"]=new Model(y);connect();
        Check(Math.Abs(b.EvidenceFor(b.Topics[0]).Estimate-.8*a.EvidenceFor(a.Topics[0]).Estimate*4/14)<1e-10,"Weak local tests lower imported prior");
        string dir=Path.Combine(Path.GetTempPath(),"scipower-sharing-"+Guid.NewGuid().ToString("N"));
        string path=Path.Combine(dir,"cross-subject.xml");
        try{
            settings.Save(path);settings.Paused=true;settings.Disabled.Add(bundle.Rule);settings.Save(path);
            var loaded=SharingSettings.Load(path);
            Check(loaded.Paused&&loaded.Disabled.Single()==bundle.Rule&&loaded.Links.Count==4&&loaded.Links[0].Equivalent&&!SharingSettings.Load(path+".bak").Paused,"Local link settings and backup");
            Check(!File.ReadAllText(path).Contains("Correct")&&!File.ReadAllText(path).Contains("Practice"),"No study records in sharing settings");
        }finally{File.Delete(path);File.Delete(path+".bak");if(Directory.Exists(dir))Directory.Delete(dir);}
    }
    static void VerifyPhysics(){
        var data=Library.Physics();var physics=new Model(data);
        Check(data.Copy().IsPhysics&&!data.IsMath&&!data.Custom&&physics.Topics.Count==384,"Physics curriculum identity");
        Check(physics.Areas.Length==8&&physics.Topics.GroupBy(t=>new{t.Area,t.Branch}).Count()==64,"Physics dimensions and branches");
        Check(physics.Topics.Sum(t=>t.Needs.Count)==690&&physics.Topics.Sum(t=>t.Helpful.Count)==413,"Physics edges");
        foreach(var area in physics.Areas){
            var topics=physics.Topics.Where(t=>t.Area==area);
            Check(topics.Count()==48&&Model.Stages.All(stage=>topics.Any(t=>t.Stage==stage)),"Four physics stages in "+area);
        }
        foreach(var t in physics.Topics){
            var links=t.Needs.Concat(t.Helpful).ToList();
            Check(t.Id.StartsWith("p_")&&t.Level>=1&&t.Level<=5&&t.Outcome.Length>=10,"Physics task "+t.Id);
            Check(links.Count==links.Distinct().Count()&&links.All(id=>id!=t.Id&&physics.Index.ContainsKey(id)),"Physics edge "+t.Id);
            Check(t.Needs.All(id=>Array.IndexOf(Model.Stages,physics.Index[id].Stage)<=Array.IndexOf(Model.Stages,t.Stage)),"Later stage required by "+t.Id);
        }
        VerifyAbilities(physics);ValidateRoute(physics);Board(physics);
        var categories=new[]{"physics.class-ph","physics.optics","cond-mat.stat-mech","quant-ph","cond-mat.str-el","hep-th","gr-qc","physics.comp-ph"};
        var mixed=Item("2612.21000v1","Computing","cs.AR")+Item("2612.31000v1","Math","math.PR")+
            string.Concat(categories.Select((category,i)=>Item("2612.4100"+i+"v1",category,category)));
        var feed=Feed(mixed,new FrontierSnapshot(),CurriculumKind.Physics);
        var readings=Frontier.Topics(feed,physics).ToList();
        Check(readings.Count==8&&readings.Select(t=>t.Area).Distinct().Count()==8&&readings.All(t=>t.Needs.Contains("p_research")),"Physics RSS anchors");
        var cs=new Model(new Library());var math=new Model(Library.Mathematics());
        Check(!Frontier.Topics(feed,math).Any()&&!Frontier.Topics(feed,cs).Any(),"Physics feeds isolated");
        var pin=data.Copy();pin.FocusTopicId=readings[0].Id;
        new Model(data,readings).KeepReferencedPapers(pin);
        Check(new Model(pin).Graph.Depth[pin.FocusTopicId]>0,"Pinned physics reading offline");

        var networks=new Dictionary<string,Model>{{"library.xml",cs},{"mathematics.xml",math},{"physics.xml",physics}};
        var sharing=new SubjectSharing(networks,new SharingSettings());
        Check(sharing.BuiltInPairs==790&&sharing.Connections.All(c=>c.Source!=c.Destination),"Three distinct curriculum link tables");
        Check(sharing.Connections.Select(c=>c.Rule).Distinct().Count()==sharing.Connections.Count,"No duplicate transfer rules");
        var edges=sharing.Connections.SelectMany(c=>c.Inputs.Select(input=>input.Id+"->"+c.Target.Id)).ToList();
        Check(edges.Count==edges.Distinct().Count(),"No repeated cross-subject directions");
        var computing=new Library();var maths=Library.Mathematics();
        computing.Entries.Add(new Entry{State=2,Topics=new List<string>{"code","linear"}});
        maths.Entries.Add(new Entry{State=2,Topics=new List<string>{"m_ode","m_matrix","m_linear","m_inner","m_spectral"}});
        data.FocusTopicId="p_simulation";
        data.Entries.Add(new Entry{State=2,Topics=new List<string>{"p_mc","p_complex","p_qubit"}});
        physics=networks["physics.xml"]=new Model(data);
        cs=networks["library.xml"]=new Model(computing);
        math=networks["mathematics.xml"]=new Model(maths);
        var sim=physics.Index[data.FocusTopicId];
        double baseLine=physics.Planner.Get(sim).BaseFit;
        new SubjectSharing(networks,new SharingSettings());
        Check(physics.Done(physics.Index["p_ode"])&&physics.Planner.Get(sim).Ready&&!physics.Active(sim)&&!physics.Done(sim),"Math prerequisite, no fake completion");
        Check(physics.Shared(sim).Foundation>0&&physics.Planner.Get(sim).BaseFit>baseLine&&cs.Shared(cs.Index["numeric"]).Demand>0,"Computing helps physics and goal helps computing");
        Check(cs.Done(cs.Index["sim"])&&math.Done(math.Index["m_mc"])&&cs.Progress(cs.Index["quantum"])==.5,"Physics to CS and math");
        Check(Math.Abs(physics.EvidenceFor(physics.Index["p_matrix"]).Value-.28*.80)<1e-9,"Use best equivalent credit once");
        double single=.45+.55*.28; // One of two local aids, one of two math foundations.
        double balanced=.65*.5*single;
        double withMath=balanced+(1-balanced)*.5*.5*single;
        Check(Math.Abs(physics.Planner.Get(physics.Index["p_damp"]).Support-withMath)<1e-9,"Physics balances local aids before cross-subject support");
        foreach(var model in networks.Values){Board(model);ValidateRoute(model);}
        new SubjectSharing(networks,new SharingSettings{Paused=true});
        Check(Math.Abs(physics.Planner.Get(physics.Index["p_damp"]).Support-balanced)<1e-9,"Physics local aid weighting");
        Check(!physics.Done(physics.Index["p_ode"])&&!cs.Done(cs.Index["sim"])&&!math.Done(math.Index["m_mc"]),"Pause three-way sharing");
    }
    static void VerifyRhythms(){
        var libraries=new[]{new Library(),Library.Mathematics(),Library.Physics(),new Library{Custom=true}};
        var defaults=libraries.Select(lib=>new StudyRhythm(lib)).ToList();
        Check(defaults.All(p=>StudyRhythm.Valid(p.Weights)&&!p.Personal)&&defaults.Select(p=>string.Join(",",p.Weights)).Distinct().Count()==4,"Independent profiles");
        Check(defaults.Select(p=>p.HalfLife).SequenceEqual(new[]{14,42,28,30})&&defaults[1].Weakest>defaults[0].Weakest,"Learning rhythms");
        var data=Library.Physics();var entry=new Entry{Title="Reading",State=1,Page=20,Total=100,Topics=new List<string>{"p_work"}};
        data.Entries.Add(entry);
        for(int i=0;i<6;i++)entry.History.Add(new ProgressUpdate{State=1,Page=10+i,Utc=DateTime.UtcNow.AddDays(-7*i)});
        data.Practices.Add(new Practice{TopicId="p_work",Utc=DateTime.UtcNow,Correct=1,Total=2});
        var slow=new StudyRhythm(data);
        Check(slow.ActiveDays==6&&slow.MedianInterval==7&&slow.HalfLife==42,"Weekly rhythm bounded, repeated day counted once");
        for(int i=0;i<6;i++)entry.History[i].Utc=DateTime.UtcNow.AddDays(-i);
        Check(new StudyRhythm(data).HalfLife==21,"Daily rhythm lower bound");
        var original=new Model(data);var t=original.Index["p_work"];
        var edit=data.Copy();edit.RecommendationWeights.AddRange(new[]{0,0,100,0,0,0,0});
        var custom=new Model(edit);var d=custom.Planner.Get(t);
        Check(custom.Planner.Rhythm.Personal&&Math.Abs(d.RawFit-d.Momentum*100)<1e-9&&d.RawFit!=original.Planner.Get(t).RawFit,"Personal weights change real score");
        Check(!d.Ready&&d.PlanFit<=56&&custom.Score(t.Area)==original.Score(t.Area),"Personal weights preserve readiness gate and ability");
        Board(custom);
        Check(!StudyRhythm.Valid(new[]{10,90})&&!StudyRhythm.Valid(new[]{101,-1,0,0,0,0,0}),"Invalid overrides");
        string dir=Path.Combine(Path.GetTempPath(),"scipower-physics-"+Guid.NewGuid().ToString("N"));
        string path=Path.Combine(dir,"physics.xml");
        try{
            Repository.Save(edit,path);var saved=Repository.Load(path);
            Check(saved.IsPhysics&&new StudyRhythm(saved).Weights[2]==100&&saved.Entries[0].History.Count==6,"Physics weights and history round-trip");
            saved.RecommendationWeights[2]=99;
            Check(!new StudyRhythm(saved).Personal&&new StudyRhythm(data).Weights[2]==14,"Invalid totals fall back locally");
        }finally{File.Delete(path);if(Directory.Exists(dir))Directory.Delete(dir);}
    }
    static int Main(){
        try{Run();return 0;}
        catch(Exception error){Console.Error.WriteLine(error.GetBaseException().Message);return 1;}
    }
    static void VerifyTextbooks(){
        var cs=new Model(new Library());
        var math=new Model(Library.Mathematics());
        var physics=new Model(Library.Physics());
        var subjects=new[]{cs,math,physics};
        var catalog=subjects.SelectMany(m=>m.Topics).ToDictionary(t=>t.Id);
        var books=ReadingList.Books.ToList();
        Check(books.Count>=359&&books.Count(b=>b.Course)>=76,"Missing textbook data or sources");
        foreach(var book in books){
            Check(book.TopicIds.Length>0&&book.TopicIds.All(catalog.ContainsKey)&&book.TopicIds.Distinct().Count()==book.TopicIds.Length,"Unknown or repeated textbook target "+book.Id);
            Check(!string.IsNullOrWhiteSpace(book.Title)&&!string.IsNullOrWhiteSpace(book.Authors)&&book.Level>=1&&book.Level<=5,"Invalid citation "+book.Id);
            Check(new Uri(book.Link).Scheme=="https"&&(!book.Course||!string.IsNullOrEmpty(book.Source)),"Source link "+book.Id);
        }
        foreach(var m in subjects){
            var local=books.Where(b=>b.Coverage(m).Any()).ToList();
            Check(local.Any(b=>b.Course),"Missing university sources");
            foreach(var topic in m.Topics){
                var suggested=ReadingList.For(m,topic);
                Check(suggested.Any(b=>b.TopicIds.Contains(topic.Id)),"No direct textbook for "+topic.Id);
                Check(suggested.All(b=>b.Coverage(m).Contains(topic)),"Reverse map mismatch for "+topic.Id);
            }
            foreach(var d in Board(m))Check(ReadingList.For(m,d.Target).Any(),"Missing recommended textbook");
            foreach(var b in local){
                var e=b.NewEntry(m,2);
                var expected=b.Coverage(m).Where(t=>t.Id!="m_probstat"&&t.Id!="appdev"&&!(b.Id=="mobile"&&t.Id=="mobile")).Select(t=>t.Id);
                Check(e.IsTextbook&&e.State==2&&e.Topics.SequenceEqual(expected)&&e.Topics.All(e.TopicDone),"Book scope or default archive "+b.Id);
                Check(e.Topics.All(m.Index.ContainsKey),"Book leaks across subjects "+b.Id);
            }
        }
        var manual=new Topic{Id="u-example",Name="Personal topic",Level=2,Branch="Personal",Area="Custom"};
        var paper=new Topic{Id="a-example",Name="New paper",PaperId="2603.00001",Needs=new List<string>{"ds"}};
        var background=ReadingList.For(cs,paper).First();
        Check(ReadingList.Label(background,paper)=="背景读物"&&!background.NewEntry(cs,2).TopicDone(paper.Id),"New papers need independent evidence");
        Check(ReadingList.For(cs,manual).Count>0,"Custom topic fallback");
        var source=ReadingList.Find("cmusys");
        Check(source.SearchText.Contains("卡内基梅隆")&&ReadingList.Find("mitcs").SearchText.Contains("麻省理工"),"Campus aliases");
        Check(source.Course&&source.Url.Contains("cmu.edu")&&ReadingList.Find("mitcs").Url.Contains("mit.edu"),"Course references");
        var linear=cs.Index["linear"];var matrix=physics.Index["p_matrix"];
        var mathBook=ReadingList.Find("mitmath");
        var plan=mathBook.NewEntry(cs,0);plan.Total=200;plan.RecordChange(null);
        var data=cs.Data;data.Entries.Add(plan);
        cs=new Model(data);
        Check(!cs.Done(cs.Index["linear"])&&plan.ReadCount==0,"Plan grants progress");
        var started=plan.WithProgress(100);
        data.Entries[0]=started;cs=new Model(data);
        double cold=cs.Planner.Get(cs.Index["ml"]).BaseFit;
        Check(started.Progress==.5&&cs.LocalProgress(cs.Index["linear"])==0&&cs.EvidenceFor(cs.Index["linear"]).Reading==0,"Pages applied as topics");
        var checkedBook=started.WithProgress(100,new[]{"linear","not-covered"});
        Check(checkedBook.ReadTopics.SequenceEqual(new[]{"linear"})&&started.ReadCount==0&&checkedBook.History.Count==2,"Manual checks or history");
        data.Entries[0]=checkedBook;cs=new Model(data);linear=cs.Index["linear"];
        Check(cs.Done(linear)&&cs.EvidenceFor(linear).Reading==.28&&cs.Planner.Get(cs.Index["ml"]).BaseFit>cold,"Check must update reading and related readiness");
        Check(!cs.Planner.Board().Any(d=>d.Target==linear),"Completed topic in recommendations");
        var network=new Dictionary<string,Model>{{"library.xml",cs},{"physics.xml",physics},{"mathematics.xml",math}};
        new SubjectSharing(network,new SharingSettings());
        Check(physics.Done(matrix)&&!physics.LocalDone(matrix),"Checked book progress did not transfer");
        network["library.xml"]=new Model(new Library{Entries=new List<Entry>{checkedBook.WithProgress(100,new string[0])}});
        new SubjectSharing(network,new SharingSettings());
        Check(!physics.Done(matrix),"Unchecking must revoke shared progress");
        var algorithms=ReadingList.Find("mitcs");
        var active=algorithms.NewEntry(cs,1);active.Total=800;active.Page=40;active.RecordChange(null);
        var one=active.WithProgress(40,new[]{"ds"});var all=one.WithProgress(800);
        Check(one.ReadCount==1&&!one.TopicDone("alg")&&one.TopicProgress("alg")==0,"Partial book over-credit");
        Check(all.ReadCount==all.Topics.Count&&all.History.Last().ReadCount==all.Topics.Count,"Last page completion");
        Check(all.WithProgress(40).State==1&&all.WithProgress(40).ReadCount==1,"Correction lost explicit checks");
        var path=Path.Combine(Path.GetTempPath(),"scipower-books-"+Guid.NewGuid().ToString("N"),"study.xml");
        data.Entries.Add(all);
        try{
            Repository.Save(data,path);var saved=new Model(Repository.Load(path));
            var e=algorithms.Record(saved);
            Check(e!=null&&e.ReadTopics.SequenceEqual(new[]{"ds"})&&e.ReadCount==all.ReadCount&&e.History.Count==3,"XML textbook round trip");
            Check(ReadingList.For(saved,saved.Index["ds"]).First()==algorithms,"Owned textbook priority");
        }finally{File.Delete(path);Directory.Delete(Path.GetDirectoryName(path));}
        Console.WriteLine("PASS "+books.Count+" textbooks, "+books.Count(b=>b.Course)+" course references, "+catalog.Count+" direct topic matches, reading evidence, corrections, cross-subject updates and XML.");
    }
    static void VerifyDirections(){
        var lib=new Library{FocusTopicId="distributed"};
        var cs=new Model(lib);
        var root=cs.Index["distributed"];
        var ids=new HashSet<string>(cs.Subtopics(root).Select(t=>t.Id));
        Check(root.Name=="分布式系统"&&ids.Count==16&&new[]{"dist","dstore","cons","ledger","d_raft","ddb","georep"}.All(ids.Contains),"Direction membership");
        Check(Board(cs).Any(d=>d.Target==root&&!d.Ready)&&cs.Planner.Get(cs.Index["ddb"]).Affinity==.7,"Direction goal and its subtopics");
        Check(ids.All(id=>!cs.Index[id].Needs.Contains(root.Id)),"Direction cannot gate its own children");
        var ready=lib.Copy();
        ready.Entries.Add(new Entry{State=2,Topics="code,binary,cpu,os,concur,net,par,transport".Split(',').ToList()});
        var started=new Model(ready);
        Check(Board(started).Any(d=>ids.Contains(d.Target.Id)&&d.Ready),"Row with actionable subtopic");
        var guides=ReadingList.GuidesFor(cs,root);
        Check(guides.Count==6&&guides.Select(b=>b.Id).Distinct().Count()==6&&guides.All(b=>b.Url!=null&&b.TopicIds.Any(ids.Contains)),"Direction sources");
        Check(guides.SelectMany(b=>b.TopicIds).Intersect(ids).Count()==ids.Count,"All subtopics have a direction guide");
        var plan=new Entry{Kind="专题",Title=root.Name,Topics=new List<string>{root.Id},State=1,Total=8,Page=4,Evidence=3};
        lib.Entries.Add(plan);
        var partial=new Model(lib);
        Check(partial.Active(partial.Index[root.Id])&&ids.All(id=>partial.Progress(partial.Index[id])==0),"Partial work does not complete children");
        var finished=plan.WithProgress(8);
        lib.Entries[0]=finished;
        var done=new Model(lib);
        Check(ids.All(id=>done.Done(done.Index[id])&&done.Progress(done.Index[id])==1&&done.FromDirection(done.Index[id])),"Complete every subtopic");
        Check(ids.All(id=>done.EvidenceFor(done.Index[id]).Reading==.28&&!done.PracticesFor(done.Index[id]).Any()),"Do not copy project or self-test credit");
        Check(done.Planner.FocusId==null&&done.Planner.Scores.All(d=>!ids.Contains(d.Target.Id)),"Drop completed children from recommendations");
        Check(new[]{"net","concur","txn","disttrain","cloud"}.All(id=>!done.Done(done.Index[id]))&&!done.Graph.Continuous.Contains("cons"),"Never fill missing prerequisites or related applications");
        Check(finished.Topics.SequenceEqual(new[]{root.Id})&&lib.Entries.Count==1,"No synthetic entries");
        ValidateRoute(done);Board(done);
        lib.Entries.Add(new Entry{State=2,Evidence=2,Topics=new List<string>{"cons"}});
        var both=new Model(lib);
        Check(!both.FromDirection(both.Index["cons"])&&both.EvidenceFor(both.Index["cons"]).Reading==.62,"Respect direct evidence");
        lib.Entries[0]=finished.WithProgress(5);
        var corrected=new Model(lib);
        Check(corrected.Done(corrected.Index["cons"])&&!corrected.Done(corrected.Index["dist"]),"Correct a completed course");
        lib.Entries.RemoveAt(0);
        var removed=new Model(lib);
        Check(removed.Topics.Count(removed.Done)==1&&removed.LocalProgress(removed.Index["cons"])==1,"Retain independent evidence on delete");
        var manual=ReadingList.Find("dist").NewEntry(cs,1);manual.Total=350;
        lib.Entries.Clear();lib.Entries.Add(manual.WithProgress(10,new[]{"dist"}));
        var one=new Model(lib);
        Check(one.Topics.Count(one.Done)==1&&one.Done(one.Index["dist"]),"One chapter does not complete a direction");
        lib.Entries[0]=lib.Entries[0].WithProgress(350);
        var full=new Model(lib);
        Check(ids.All(id=>full.Done(full.Index[id]))&&full.For(full.Index["dist"]).Count()==1,"Completed direction textbook, no duplicate credit");
        lib.Entries[0]=lib.Entries[0].WithProgress(20);
        var rewind=new Model(lib);
        Check(rewind.Topics.Count(rewind.Done)==1&&rewind.Done(rewind.Index["dist"]),"Textbook rollback preserves checked topics");
        manual.Topics=new[]{"dist","dstore"}.ToList();
        lib.Entries[0]=manual.WithProgress(350);
        var legacy=new Model(lib);
        Check(legacy.Topics.Count(legacy.Done)==2&&!legacy.Done(legacy.Index[root.Id]),"Previously confirmed or reduced scope stays pinned");
        var custom=new Library{Custom=true,Dimensions=new List<string>{"A","B","C"}};
        custom.Extra.Add(new Topic{Id=root.Id,Area="A",Name=root.Name,Branch=root.Name});
        custom.Extra.Add(new Topic{Id="dist",Area="A",Name="other",Branch=root.Name});
        custom.Entries.Add(finished);
        var isolated=new Model(custom);
        Check(!isolated.Done(isolated.Index["dist"]),"No implicit matching across subjects");
        Console.WriteLine("PASS distributed systems, 4 sections, 16 linked topics, 6 sources, partial and complete records, correction and isolation.");
    }
    static void VerifyAndroid(){
        const string id="appdev",rpc="d_rpc";
        var lib=new Library{FocusTopicId=id};
        var m=new Model(lib);
        var root=m.Index[id];
        var children=m.Subtopics(root).ToList();
        var ids=new HashSet<string>(children.Select(t=>t.Id));
        var distributed=new HashSet<string>(m.Subtopics(m.Index["distributed"]).Select(t=>t.Id));
        Check(root.Name=="移动应用开发"&&root.Branch.Contains("Android")&&ids.Count==28&&children.Count==28&&
            ids.SetEquals(m.Topics.Where(t=>t.Id.StartsWith("app_")||t.Id==rpc).Select(t=>t.Id))&&
            ids.Intersect(distributed).SequenceEqual(new[]{rpc}),"Only RPC is shared");
        var books=ReadingList.GuidesFor(m,root);
        Check(books.Count==12&&books.Distinct().Count()==12&&books.All(b=>b.Url!=null&&b.Focus.Length>0&&
            b.TopicIds.Any(ids.Contains)&&!b.SearchText.Contains("分布式系统")&&
            b.NewEntry(m,2).Topics.All(ids.Contains))&&ids.IsSubsetOf(books.SelectMany(b=>b.TopicIds)),"Android-only reading list and coverage");
        Check(ReadingList.For(m,root).First().Id=="androidcn"&&ReadingList.For(m,m.Index[rpc]).First().Id=="apipatterns","Goal-aware Android reading");
        Check(Board(m).Any(d=>d.Target==root)&&children.All(t=>!t.Needs.Contains(id)&&m.Planner.Get(t).Affinity==.7),"Android recommendations");
        var prereqs=lib.Copy();
        prereqs.Entries.Add(new Entry{State=2,Topics=new List<string>{"code","ui"}});
        var ready=new Model(prereqs);
        Check(Board(ready).Any(d=>ids.Contains(d.Target.Id)&&d.Ready),"Ready Android subtopic");
        lib.Measures.Add(new Measure{Area=root.Area,Own=5,Reference=10});
        lib.Extra.Add(new Topic{Id="u-app",Name="个人应用",Branch=children[0].Branch,Area=root.Area,Level=2});
        var record=new Entry{Kind="专题",Title=root.Name,Topics=new List<string>{id},State=1,Total=7,Page=5,Evidence=3};
        lib.Entries.Add(record);
        m=new Model(lib);
        Check(m.Active(m.Index[id])&&ids.All(k=>!m.Done(m.Index[k]))&&lib.Measures[0].Topics.Contains("mobile")&&
            !lib.Measures[0].Topics.Any(k=>k==id||ids.Contains(k)),"No credit from partial direction or legacy measurements");
        lib.Entries[0]=record.WithProgress(7);
        m=new Model(lib);
        Check(ids.All(k=>m.FromDirection(m.Index[k])&&m.Progress(m.Index[k])==1&&m.EvidenceFor(m.Index[k]).Reading==.28&&
            m.Planner.Get(m.Index[k])==null)&&m.Planner.FocusId==null,"Reading evidence and recommendations follow Android");
        Check(m.Topics.Count(m.Done)==29&&m.AbilityAxes().Sum(a=>a.Completed)==29&&m.Data.Entries.Count==1&&
            !m.Done(m.Index["distributed"])&&distributed.Count(k=>m.Done(m.Index[k]))==1&&!m.Done(m.Index["mobile"])&&
            !m.Graph.Continuous.Contains(rpc),"No unrelated credits, duplicate evidence or filled prerequisites");
        ValidateRoute(m);
        lib.Entries.Add(new Entry{State=2,Topics=new List<string>{"distributed"}});
        var both=new Model(lib);
        Check(both.Topics.Count(both.Done)==45&&both.For(both.Index[rpc]).Count()==2&&both.EvidenceFor(both.Index[rpc]).Reading==.28,"Shared RPC counted once");
        lib.Entries[0]=record;
        var reverse=new Model(lib);
        Check(ids.Count(k=>reverse.Done(reverse.Index[k]))==1&&reverse.Done(reverse.Index[rpc])&&
            !reverse.Done(reverse.Index[id]),"Distributed work must preserve only the actual overlap");
        lib.Entries[1]=new Entry{State=2,Topics=new List<string>{rpc},Evidence=2};
        var independent=new Model(lib);
        Check(!independent.FromDirection(independent.Index[rpc])&&independent.EvidenceFor(independent.Index[rpc]).Reading==.62,"Keep independent study");
        var prior=new Model(new Library{Entries=new List<Entry>{new Entry{TextbookId="mobile",State=2,Topics=new List<string>{"mobile"}}}});
        Check(prior.Topics.Count(prior.Done)==1&&prior.Done(prior.Index["mobile"]),"Old Big Nerd Ranch record keeps its scope");
        var first=books.First().NewEntry(m,2);
        first.Total=first.Page=200;
        var second=ReadingList.Find("kotlinlang").NewEntry(m,1);
        second.Schedule=new PageSchedule();second.Total=300;second.Page=30;
        var plan=new Entry{Title=root.Name,Topics=new List<string>{id},BookIds=new List<string>{first.Id,second.Id},SyncDirection=true};
        var reading=new Library{Entries=new List<Entry>{first,second,plan}};
        m=new Model(reading);
        Check(!m.Done(m.Index[id])&&m.Done(m.Index["app_start"])&&!m.Done(m.Index[rpc]),"Single book and partial plan");
        second.Page=second.Total;second.State=2;
        second.Schedule.Unread.Add("app_coroutines");
        m=new Model(reading);
        Check(!m.Done(m.Index[id]),"Pending confirmation blocks Android plan");
        second.Schedule.Unread.Clear();
        m=new Model(reading);
        Check(m.Done(m.Index[id])&&ids.All(k=>m.Done(m.Index[k]))&&distributed.Count(k=>m.Done(m.Index[k]))==1,"Whole Android plan");
        reading.Entries.Last().SyncDirection=false;
        m=new Model(reading);
        Check(!m.Done(m.Index[id])&&!m.Done(m.Index[rpc])&&m.Done(m.Index["app_coroutines"]),"Opt out of whole Android plan");
        Console.WriteLine("PASS Android, 28 children, 12 books, shared RPC, independent records, plan coverage, rollback and legacy scope.");
    }
    static void VerifyProbability(){
        const string id="m_probstat";
        var data=Library.Mathematics();data.FocusTopicId=id;
        var math=new Model(data);
        var root=math.Index[id];
        var members=math.Subtopics(root).ToList();
        var ids=new HashSet<string>(members.Select(t=>t.Id));
        var branches=members.GroupBy(t=>t.Branch).ToList();
        Check(root.Name=="概率与统计"&&root.Area==root.Name&&ids.Count==42&&members.Count==42&&
            branches.Count==7&&branches.All(b=>b.Count()==6)&&
            ids.SetEquals(math.Topics.Where(t=>t.Area==root.Area&&t!=root).Select(t=>t.Id)),"Probability direction scope");
        Check(Board(math).Any(d=>d.Target==root)&&Board(math).Any(d=>d.Ready&&ids.Contains(d.Target.Id))&&
            members.All(t=>!t.Needs.Contains(id)&&math.Planner.Get(t).Affinity==.7),"Actionable probability goal");
        var guides=ReadingList.GuidesFor(math,root);
        Check(guides.Count==24&&guides.Distinct().Count()==24&&guides.All(b=>b.Url!=null&&b.Focus!=""&&
            b.TopicIds.Any(ids.Contains)&&!b.SearchText.Contains("分布式系统"))&&ids.IsSubsetOf(guides.SelectMany(b=>b.TopicIds)),"All probability sections have sourced guides");
        Check(ReadingList.For(math,root).First().Id=="zjuprob"&&new[]{"zjuprob","stat110","degroot","allstats","prob2","statinf"}.All(key=>guides.Contains(ReadingList.Find(key))),"Introductory reading");
        data.Extra.Add(new Topic{Id="u-stat",Area=root.Area,Branch=members[0].Branch,Name="个人笔记",Level=2});
        data.Measures.Add(new Measure{Area=root.Area,Own=1,Reference=2});
        var course=new Entry{Kind="专题",Title=root.Name,Topics=new List<string>{id},State=1,Total=7,Page=5,Evidence=3};
        data.Entries.Add(course);
        math=new Model(data);
        Check(math.Active(math.Index[id])&&ids.All(k=>!math.Done(math.Index[k]))&&!data.Measures[0].Topics.Contains(id),"Partial progress or legacy measure leaked");
        data.Entries[0]=course.WithProgress(7);
        math=new Model(data);
        var cs=new Model(new Library());var physics=new Model(Library.Physics());
        var network=new Dictionary<string,Model>{{"mathematics.xml",math},{"library.xml",cs},{"physics.xml",physics}};
        new SubjectSharing(network,new SharingSettings());
        Check(math.LocalDone(math.Index[id])&&ids.All(k=>math.FromDirection(math.Index[k])&&math.Progress(math.Index[k])==1&&
            math.EvidenceFor(math.Index[k]).Reading==.28&&math.Planner.Get(math.Index[k])==null),"Probability completion, reading evidence and recommendations");
        Check(math.AbilityAxes(root.Area).Where(a=>a.Name!=root.Branch).Sum(a=>a.Completed)==42&&
            math.Data.Entries.Count==1&&math.Data.Entries[0].Topics.Count==1,"Branch counts without duplicate entries");
        Check(cs.Done(cs.Index["prob"])&&cs.Done(cs.Index["stat"])&&physics.Done(physics.Index["p_prob"])&&
            !cs.Done(cs.Index["ml"])&&!cs.Done(cs.Index["stoch"]),"Transfer within enabled direct links only");
        Check(new[]{"m_set","m_functions","m_integral","m_randomgraph","m_queue","u-stat"}.All(k=>!math.Done(math.Index[k]))&&
            !math.Graph.Continuous.Contains("m_variable"),"Probability must not fill prerequisites or applications");
        data.Entries.Add(new Entry{State=2,Topics=new List<string>{"m_sample"},Evidence=2});
        data.Entries[0]=course;network["mathematics.xml"]=math=new Model(data);
        new SubjectSharing(network,new SharingSettings());
        Check(!cs.Done(cs.Index["prob"])&&!physics.Done(physics.Index["p_prob"])&&
            math.LocalDone(math.Index["m_sample"])&&!math.LocalDone(math.Index["m_rough"]),"Independent records survive correction");
        var lib=Library.Mathematics();
        var survey=guides.First().NewEntry(math,2);
        survey.Total=survey.Page=400;lib.Entries.Add(survey);
        var solo=new Model(lib);
        Check(!solo.Done(solo.Index[id])&&solo.Done(solo.Index["m_events"])&&!solo.Done(solo.Index["m_spde"]),"Individual books credit only covered material");
        var follow=ReadingList.Find("statinf").NewEntry(math,1);follow.Total=300;follow.Page=30;follow.Schedule=new PageSchedule();
        lib.Entries.Add(follow);
        lib.Entries.Add(new Entry{Title=root.Name,Topics=new List<string>{id},BookIds=new List<string>{survey.Id,follow.Id},SyncDirection=true});
        var partial=new Model(lib);
        Check(!partial.Done(partial.Index[id]),"Partially read list");
        follow.Page=follow.Total;follow.State=2;
        follow.Schedule.Unread.Add("m_asymstat");
        var blocked=new Model(lib);
        Check(!blocked.Done(blocked.Index[id]),"Respect manually unread items");
        follow.Schedule.Unread.Clear();
        var complete=new Model(lib);
        Check(ids.All(k=>complete.LocalDone(complete.Index[k]))&&complete.For(complete.Index["m_events"]).Count()==2,"Whole-plan sync");
        lib.Entries.Last().SyncDirection=false;
        var individual=new Model(lib);
        Check(!individual.Done(individual.Index["m_spde"])&&individual.Done(individual.Index["m_asymstat"]),"Per-book opt-out");
        Console.WriteLine("PASS probability and statistics, 7 branches, 42 children, 24 guides, single books, multi-book sync, three-subject transfer and rollback.");
    }
    static void VerifyReadingPlans(){
        var first=new Entry{Schedule=new PageSchedule(),Title="Custom",Total=400,Topics=new List<string>{"dist","d_rpc","p2p","events"}};
        var second=new Entry{Schedule=new PageSchedule(),Title="Algorithms",TextbookId="dsalg",Total=200,
            Topics=new List<string>{"d_leader","cons","d_limits","events"}};
        var plan=new Entry{Title="分布式系统",Topics=new List<string>{"distributed"},SyncDirection=true,
            BookIds=new List<string>{first.Id,second.Id}};
        var data=new Library{Entries=new List<Entry>{first,second,plan}};
        Func<Model> build=()=>new Model(data);
        Func<Entry> total=()=>data.Entries[2];
        var cs=build();
        Check(total().State==0&&total().Total==600&&total().Page==0&&!cs.Done(cs.Index["dist"]),"Planned aggregate");
        first.Schedule.Ends.Add(new TopicEnd{Id="dist",Page=80});
        data.Entries[0]=first=first.WithProgress(100);
        data.Entries[1]=second=second.WithProgress(100);
        cs=build();
        Check(total().State==1&&total().Page==200&&Model.Percent(total().Progress)=="33.3%","Page-weighted plan");
        Check(first.ReadCount==1&&second.ReadCount==2&&first.EndPage("d_rpc")==200,"Per-book page rules");
        Check(cs.Done(cs.Index["dist"])&&cs.Active(cs.Index["d_rpc"])&&!cs.Active(cs.Index["p2p"])&&
            Math.Abs(cs.Progress(cs.Index["d_rpc"])-1.0/6)<1e-9,"Only the open chapter gets fractional credit");
        Check(cs.EvidenceFor(cs.Index["dist"]).Reading==.28&&cs.Planner.Get(cs.Index["dist"])==null&&
            cs.Planner.Get(cs.Index["p2p"])!=null&&!cs.Done(cs.Index["distributed"]),"Reading evidence and remaining recommendations");
        data.Entries[0]=first=first.WithProgress(400);
        cs=build();
        Check(total().Page==500&&total().State==1&&first.Finished,"Retain finished volume");
        data.Entries[1]=second=second.WithProgress(200);
        cs=build();
        Check(total().State==2&&cs.Subtopics(cs.Index["distributed"]).All(cs.Done)&&cs.FromDirection(cs.Index["ledger"]),"Finish direction");
        var overlap=cs.EvidenceFor(cs.Index["events"]);
        Check(overlap.BookCount==2&&Math.Abs(overlap.Reading-(.28+.18*.72*.28))<1e-10&&
            !cs.Done(cs.Index["net"]),"Two distinct books, no third credit from the plan or its direction");
        second.Schedule.Unread.Add("cons");
        cs=build();
        Check(total().Finished&&!cs.Done(cs.Index["cons"])&&!cs.Done(cs.Index["distributed"])&&!cs.Done(cs.Index["ledger"]),"Unchecked overrides survive completion");
        data.Entries[0]=first=first.WithProgress(40,new[]{"events"});
        cs=build();
        Check(first.ReadCount==1&&cs.Done(cs.Index["events"])&&!cs.Done(cs.Index["dist"])&&first.Schedule.Manual,"Manual early and late checks");
        string dir=Path.Combine(Path.GetTempPath(),"orbit-books-"+Guid.NewGuid().ToString("N"));
        try{
            string path=Path.Combine(dir,"library.xml");
            Repository.Save(data,path);
            var reopened=new Model(Repository.Load(path));var entries=reopened.Data.Entries;
            Check(entries[2].BookIds.SequenceEqual(plan.BookIds)&&entries[2].Page==240&&entries[2].State==1&&
                entries[1].Schedule.Unread.Single()=="cons"&&entries[0].Schedule.Manual&&entries[0].EndPage("dist")==80&&
                entries[0].History.Last().ReadCount==1&&entries[0].ReadCount==1,"Book IDs, history, boundaries and overrides survive XML");
            var copy=reopened.Data.Copy();
            copy.Entries[0]=entries[0].WithProgress(400);
            new Model(copy);
            Check(copy.Entries[2].State==2&&entries[2].Page==240&&entries[0].Page==40,"Discarded edits leave original book and plan untouched");
        }finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
        foreach(var other in new[]{Library.Physics(),Library.Mathematics()}){
            var topics=new Model(other).Topics.Take(3).Select(t=>t.Id).ToList();
            var book=new Entry{Topics=topics,Total=301,Schedule=new PageSchedule()}.WithProgress(101);
            other.Entries.Add(book);other.Entries.Add(new Entry{BookIds=new List<string>{book.Id},Topics=topics});
            var model=new Model(other);
            Check(book.EndPage(topics[0])==101&&book.EndPage(topics[1])==201&&model.Topics.Count(model.Done)==1&&
                model.Topics.Count(model.Active)==0,"Subject-neutral rounding and no double counting");
        }
        Console.WriteLine("PASS multi-book plans, edition endpoints, manual overrides, reading credit, rollback and local XML.");
    }
    static void VerifyReadingEstimate(){
        var start=new DateTime(2026,1,2,20,15,0,DateTimeKind.Utc);
        var now=start.AddHours(4);
        Check(ReadingEstimate.DaysHours(24)=="1 天 0 小时"&&ReadingEstimate.DaysHours(35)=="1 天 11 小时"&&
            ReadingEstimate.DaysHours(103)=="4 天 7 小时"&&ReadingEstimate.DaysHours(0)=="0 天 0 小时","Day and hour boundaries");
        var book=new Entry{State=1,Total=100,Page=20};
        Func<int,int,ProgressUpdate> log=(hour,page)=>new ProgressUpdate{
            Utc=start.AddHours(hour),Page=page,Total=100,State=1,Unit="页"};
        Check(ReadingEstimate.For(book,now).Hours==null,"Legacy record lacks a time anchor");
        book.History.Add(log(0,20));
        Check(ReadingEstimate.For(book,now).Hours==null,"One log cannot establish speed");
        var preview=ReadingEstimate.For(book,now,40);
        Check(preview.Hours==12&&preview.FinishUtc==now.AddHours(12)&&preview.PagesRead==20&&preview.ElapsedHours==4,
            "Forecast from initial nonzero page and elapsed UTC time");
        Check(book.Page==20&&book.History.Count==1&&ReadingEstimate.For(book,now,10).Hours==null,
            "Preview must not edit history or extrapolate a rollback");
        book.Page=40;
        book.History.Add(log(1,35));book.History.Add(log(4,40));
        book.History.Add(log(5,40));book.History.Last().ReadCount=2;
        var result=ReadingEstimate.For(book,now.AddHours(1));
        Check(result.Hours==12&&result.FinishUtc==preview.FinishUtc&&result.Timing.Contains(
            now.AddHours(12).ToLocalTime().ToString("yyyy-MM-dd HH 时")),"Time-weighted pace and local finish hour");
        Check(ReadingEstimate.For(book,now.AddHours(13)).Timing.Contains("请更新页码"),"Expired forecast must be labeled");
        Check(ReadingEstimate.For(book,now.AddHours(1),40).FinishUtc==preview.FinishUtc,
            "Topic-only edits cannot move the anchor");
        var done=ReadingEstimate.For(book,now.AddHours(1),100);
        Check(done.Hours==0&&done.FinishUtc==null,"Finished book has zero time left");
        book.Page=30;book.History.Add(log(6,30));
        Check(ReadingEstimate.For(book,start.AddHours(6)).Hours==null,"Correction resets the pace");
        book.Page=60;book.History.Add(log(7,60));
        result=ReadingEstimate.For(book,start.AddHours(7));
        Check(result.Hours==2&&result.FinishUtc==start.AddHours(7).AddMinutes(80),
            "Round up hours without rounding the actual projected finish");
        book.Page=99;book.History.Add(log(8,99));
        result=ReadingEstimate.For(book,start.AddHours(8));
        Check(result.Hours==1&&result.Duration.Contains("0 天 1 小时"),"Positive sub-hour estimate is not completion");
        book.Total=120;book.History.Add(new ProgressUpdate{Utc=start.AddHours(9),Unit="页",Page=99,Total=120,State=1});
        Check(ReadingEstimate.For(book,start.AddHours(9)).Hours==null,"Do not mix different editions");
        book.Total=100;book.Page=40;
        var unstarted=log(1,10);unstarted.State=0;
        var course=log(1,10);course.Unit="节";
        var missing=log(1,10);missing.Utc=default(DateTime);
        foreach(var invalid in new[]{log(4,10),log(5,10),log(1,55),unstarted,course,missing}){
            book.History=new List<ProgressUpdate>{invalid,log(4,40)};
            Check(ReadingEstimate.For(book,now).Hours==null,"Invalid page/time interval");
        }
        book.History=new List<ProgressUpdate>{log(0,0)};
        for(int i=1;i<=9;i++)book.History.Add(log(9+i,i*10));
        book.Page=90;
        result=ReadingEstimate.For(book,start.AddHours(18));
        Check(result.PagesRead==80&&result.ElapsedHours==8&&result.Hours==1,"Bounded recent pace ignores older pauses");
        Check(ReadingEstimate.For(book,start.AddHours(17)).Hours==null,"No forecast from future activity");
        book.History=new List<ProgressUpdate>{log(0,0),log(1,1)};
        book.Page=1;book.Total=int.MaxValue;book.History.ForEach(h=>h.Total=book.Total);
        Check(ReadingEstimate.For(book,now).Hours==null,"Extreme projections cannot overflow");
        book.Kind="课程";Check(ReadingEstimate.For(book,now)==null,"No page forecast for courses");
        book.Kind="书籍";book.BookIds.Add("other");
        Check(ReadingEstimate.For(book,now)==null,"No pooled speed across plan books");
        book.BookIds.Clear();book.State=0;Check(ReadingEstimate.For(book,now)==null,"Unstarted book");
        Console.WriteLine("PASS book finish forecasts, elapsed time, preview, rounding, resets and clock anomalies.");
    }
    static void Run(){
        VerifyReadingEstimate();
        VerifyTextbooks();VerifyDirections();VerifyAndroid();VerifyProbability();VerifyReadingPlans();
        var data=new Library();var empty=new Model(data);
        Check(empty.Areas.Length==8&&empty.Topics.Count==341,"Curriculum size");
        Check(empty.Topics.Sum(t=>t.Needs.Count)==662&&empty.Topics.Sum(t=>t.Helpful.Count)==239,"Edge coverage");
        Check(empty.Topics.All(t=>t.Helpful.All(id=>empty.Index.ContainsKey(id)&&id!=t.Id&&!t.Needs.Contains(id))),"Support links");
        Check(empty.Areas.All(a=>Model.Stages.All(stage=>empty.Topics.Any(t=>t.Area==a&&t.Stage==stage))),"Four stages in each dimension");
        Check(empty.Topics.Select(t=>t.Area+"|"+t.Branch).Distinct().Count()==63,"Branch coverage");
        VerifyLight();VerifyFeed(empty);VerifyChartGroups();VerifyPointScale();VerifyBookCredit();VerifySingleBooks();VerifyAbilities(empty);VerifyMath(empty);VerifyPractice();VerifyAssessment();VerifyIndependent();VerifyBenchmark();VerifySharing();VerifyPhysics();VerifyRhythms();
        ValidateRoute(empty);var baseline=Board(empty);
        Check(baseline.All(d=>d.BeforeTenths==d.AfterTenths),"Cold baseline");
        data.FocusTopicId=baseline[2].Target.Id;
        var picked=new Model(data);var focus=Board(picked).Single(d=>d.Target.Id==data.FocusTopicId);
        Check(focus.AfterTenths>focus.BeforeTenths,"Goal should gain share on the comparable board");
        data.FocusTopicId="pretrain";var advanced=new Model(data);
        Check(Board(advanced).Any(d=>d.Target.Id=="pretrain"&&!d.Ready),"Advanced choice retained with missing prerequisites");
        Check(advanced.Planner.OnFocusPath(advanced.Route()[0]),"Target path ordering");ValidateRoute(advanced);

        var book=new Entry{Title="Test",State=2,Total=300,Page=75,Topics=new List<string>{"code"}};
        book.RecordChange(null);data.Entries.Add(book);var partial=new Model(data);
        Check(book.Progress==.25&&book.History.Count==1&&!partial.Done(partial.Index["code"]),"Partial archived reading");
        var edit=book.WithProgress(90);Check(edit.State==2&&edit.History.Count==2&&book.History.Count==1,"Append-only edit");
        Check(edit.History[0].Page==75&&edit.History[1].Page==90&&edit.History[1].Utc.Kind==DateTimeKind.Utc,"Time and page snapshot");
        Check(edit.WithProgress(90).History.Count==2,"No duplicate unchanged page");
        var active=new Entry{Title="Active",State=1,Total=300,Page=299};
        var finished=active.WithProgress(300);Check(finished.State==2&&finished.Progress==1,"Automatic archive");
        data.Entries[0]=book.WithProgress(300);var done=new Model(data);
        Check(done.Done(done.Index["code"])&&!done.Route().Any(t=>t.Id=="code"),"Completed topic removal");
        ValidateRoute(done);Board(done);
        string dir=Path.Combine(Path.GetTempPath(),"scipower-check-"+Guid.NewGuid().ToString("N"));
        string path=Path.Combine(dir,"library.xml");
        try{
            Repository.Save(data,path);var saved=Repository.Load(path);
            Check(saved.FocusTopicId=="pretrain"&&saved.Entries[0].History.Count==2,"Persisted plan and history");
            File.WriteAllText(path,"<Library><Entries><Entry><State>2</State><Page>120</Page><Total>120</Total></Entry></Entries></Library>");
            var legacy=new Model(Repository.Load(path));
            Check(!legacy.Data.IsMath&&legacy.Index.ContainsKey("code")&&legacy.Data.Entries[0].Progress==1&&legacy.Data.Entries[0].History.Count==0,"Legacy history must not be invented");
            var custom=new Library{Custom=true,Dimensions=new List<string>{"A","B","C"}};
            Check(Board(new Model(custom)).Count==0,"Empty subject");
            custom.Extra.Add(new Topic{Id="one",Name="One",Area="A",Branch="First",Level=1});
            Check(Board(new Model(custom)).Single().AfterTenths==1000,"Single remaining direction");
        }finally{if(File.Exists(path))File.Delete(path);if(Directory.Exists(dir))Directory.Delete(dir);}
        Console.WriteLine("PASS physics catalog, three-way links and feeds, subject weights and adaptive pace, cross-subject transfer, foundation scoring, custom mappings, pause, rollback, GPT-6.3 calibration and legacy history, independent and normalized ratings, self-tests, spaced reviews, independent mathematics and computing curricula, isolated RSS and study records, hierarchical assessment, scoped calibration, four academic stages, continuous and broken paths, parallel joins, frontier revisions and offline cache, routes, recommendations, history and legacy XML.");
    }
}
