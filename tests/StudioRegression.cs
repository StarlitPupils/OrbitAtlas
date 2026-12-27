using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using Orbit;

internal static partial class Checks {
    static readonly JavaScriptSerializer Json=new JavaScriptSerializer{MaxJsonLength=16*1024*1024};
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
    static void Seed(string path){
        var data=new Library();
        var at=DateTime.UtcNow.AddMinutes(-9);
        var b=new Entry{Title="Distributed Systems",Category="系统与网络",Topics=new List<string>{"d_rpc","events","p2p"},
            State=1,Total=600,Level=3,Page=250,Schedule=new PageSchedule(),Note="记录一次远程调用的整个过程"};
        for(int i=3;i>=0;i--)b.History.Add(new ProgressUpdate{Page=250-i*20,Unit="页",State=1,Total=600,Utc=at.AddHours(-i*2)});
        var second=new Entry{Title="Designing Data-Intensive Applications",Category="系统与网络",State=1,Total=400,Page=180,Level=4};
        for(int i=3;i>=0;i--)second.History.Add(new ProgressUpdate{Page=180-i*10,Unit="页",State=1,Total=400,Utc=at.AddHours(-i*2-1)});
        data.Entries.Add(b);data.Entries.Add(second);Repository.Save(data,Path.Combine(path,"library.xml"));
    }
    static List<Dictionary<string,object>> Cells(Workspace w){
        var cells=new List<Dictionary<string,object>>();
        foreach(var row in w.Content){
            var copy=Json.Deserialize<Dictionary<string,object>>(Json.Serialize(row));
            foreach(var field in (System.Collections.IEnumerable)copy["cells"])cells.Add((Dictionary<string,object>)field);
        }
        return cells;
    }
    static int ActionId(Workspace w,string label){
        var cell=Cells(w).FirstOrDefault(c=>c.ContainsKey("id")&&c["text"].ToString()==label);
        Check(cell!=null,w.Title+" missing "+label+" "+w.Message);return (int)cell["id"];
    }
    static Workspace db;
    static Dictionary<string,object> Request(string action,string id="",string value="",Dictionary<string,string> fields=null){
        var reply=db.Dispatch(new Command{serial=9,rev=db.Revision,subject=db.Subject,action=action,id=id,value=value,view=db.View,fields=fields});
        Json.Serialize(reply);return reply;
    }
    static void Click(string label,params string[] values){
        var fields=new Dictionary<string,string>();
        for(int i=0;i<values.Length;i+=2)fields[values[i]]=values[i+1];
        var reply=Request("ui",label=="BACK"?"0":ActionId(db,label).ToString(),"",fields);
        Check(reply.ContainsKey("sheet")||reply.ContainsKey("closeSheet")||reply.ContainsKey("openSubject"),label+" "+db.Message);
    }
    static Dictionary<string,object> Preview(string page,string total){
        int view=db.View,rev=db.Revision;
        var fields=new Dictionary<string,string>{{"page",page},{"total",total}};
        var result=Request("ui",ActionId(db,"预览进度").ToString(),"",fields);
        Check(view==db.View&&rev==db.Revision&&!result.ContainsKey("sheet")&&result.ContainsKey("preview"),
            "Preview replaced the editor or changed saved data: "+db.Message);
        var patch=Json.Deserialize<Dictionary<string,object>>(Json.Serialize(result["preview"]));
        Check((int)patch["view"]==view&&patch["page"].ToString()==page&&patch["total"].ToString()==total,"Mismatched draft");
        return patch;
    }
    static void CheckPreview(string dir,Entry original){
        string path=Path.Combine(dir,"library.xml");
        byte[] persisted=File.ReadAllBytes(path);
        int count=original.History.Count,page=original.Page;
        var p=Preview(page.ToString(),"600");
        Check(p["headline"].ToString().Contains("预览 · 未保存")&&p["detail"].ToString().Contains("预计还需"),"No feedback on unchanged page");
        foreach(string input in new[]{"-1","601","书","","999999999999"}){
            p=Preview(input,"600");
            Check((int)p["error"]==1&&p["headline"].ToString().Contains("无法预览"),"Invalid input silently accepted");
        }
        Check((int)Preview("1","0")["error"]==1&&(int)Preview("1","bad")["error"]==1,"Invalid total");
        p=Preview("600","600");
        Check(Convert.ToDouble(p["fraction"])==1&&p["detail"].ToString().Contains("已读完")&&p["headline"].ToString().Contains("知识点 3 / 3"),"Finish preview");
        p=Preview("200","500");
        Check(p["detail"].ToString().Contains("暂无估算")&&p["headline"].ToString().Contains("40%"),"Edition change used previous history");
        p=Preview("300","600");
        Check(Convert.ToDouble(p["fraction"])==.5&&p["headline"].ToString().Contains("剩余 300 页")&&
              p["detail"].ToString().Contains("预计还需")&&p["detail"].ToString().Contains("平均"),"Missing progress or ETA");
        p=Preview("280","600");
        Check(original.Page==page&&original.History.Count==count&&persisted.SequenceEqual(File.ReadAllBytes(path)),"Preview persisted edits");
        Console.WriteLine("PASS in-place previews, validation, same page, ETA, edition change, topic coverage, completion, no disk write");
    }
    static void CheckCommandSharing(string dir){
        var path=Path.Combine(dir,"command.json");
        const string edit="{\"serial\":1,\"value\":\"更新进度\"}";
        string payload;
        File.WriteAllText(path,edit);
        foreach(var mode in new[]{FileShare.None,FileShare.Read}){
            using(var held=new FileStream(path,FileMode.Open,FileAccess.Read,mode)){
                Check(!Session.TryConsumeCommand(path,out payload)&&payload==null,"Dispatched while command was locked");
            }
            Check(File.Exists(path),"Lost command during sharing conflict");
        }
        Check(Session.TryConsumeCommand(path,out payload)&&payload==edit,"Lost edit after unlock");
        Check(!Session.TryConsumeCommand(path,out payload),"Command was read twice");
        File.WriteAllBytes(path,new byte[512*1024+1]);
        Check(!Session.TryConsumeCommand(path,out payload)&&!File.Exists(path),"Oversize command not discarded");
        Console.WriteLine("PASS command read and delete contention, recovery and single delivery");
    }
    static void CheckPointLabels(Model m){
        var axes=m.AbilityAxes();
        var snapshot=Json.Deserialize<Dictionary<string,object>>(Json.Serialize(LocalGuide.Snapshot(m,m.Data.Name,DateTime.UtcNow)));
        var books=((System.Collections.IEnumerable)snapshot["books"]).Cast<Dictionary<string,object>>();
        foreach(var b in books){
            var entry=m.Data.Entries.Single(e=>e.Id==b["id"].ToString());
            Check(b["progress"].ToString()==Model.Percent(entry.Progress),"Inconsistent book progress");
        }
        var labels=((System.Collections.IEnumerable)snapshot["areas"]).Cast<Dictionary<string,object>>().ToList();
        labels.Add(snapshot);axes.Add(m.Overall(axes));
        Check(labels.Count==axes.Count,"Missing score labels");
        Check(snapshot["readingPoints"].ToString()==Model.Points(axes.Last().ReadingPoints)&&
              snapshot["knowledgePoints"].ToString()==Model.Points(axes.Last().KnowledgePoints),"Score breakdown mismatch");
        for(int i=0;i<axes.Count;i++){
            Check(labels[i]["points"].ToString()==Model.Points(axes[i].Score),"Displayed score changed");
            Check(Math.Abs(Convert.ToDouble(labels[i]["score"])-axes[i].Score)<1e-9,"Rounded data in radar plot");
        }
    }
    static void VerifySingleTitle(string dir){
        db=new Workspace(dir,true);
        Request("catalog");Click("搜索","q","Pro Git");Click("教材详情");Click("加入正在学习");
        Click("保存记录","total","300","page","0");
        Check(db.M.Overall(db.M.AbilityAxes()).Score==0,"Unstarted title credited");
        Request("work");Click("更新进度");Preview("300","300");
        Check(db.M.Overall(db.M.AbilityAxes()).Score==0,"Preview affected score");
        Click("保存记录");Request("learned");
        var saved=db.M.Data.Entries.Single();
        double score=db.M.Overall(db.M.AbilityAxes()).Score;
        Check(saved.TextbookId=="git"&&saved.Finished&&score>=10&&score<=20,"Single completed title outside target");
        db=new Workspace(dir,true);
        Check(db.M.Overall(db.M.AbilityAxes()).Score==score,"Reload changed points");
        CheckPointLabels(db.M);
        Request("assessment");Click("导出能力图");
        var export=File.ReadAllText(Directory.GetFiles(db.ChartsPath,"*.svg").Single());
        Check(export.Contains("综合分 "+Model.Points(score)+" / 100")&&export.Contains("阅读 "+Model.Points(10)+" 分"),"SVG summary mismatch");
        Request("progress",saved.Id);Click("保存记录","page","0");
        Check(db.M.Overall(db.M.AbilityAxes()).Score==0,"Page correction retained old credit");
        Console.WriteLine("PASS Pro Git shelf / archive / reload / SVG / rollback, score {0:F4}",score);
    }
    static int Studio(string dir){
        CheckCommandSharing(dir);
        VerifySingleTitle(Path.Combine(dir,"OneTitle"));
        Seed(dir);db=new Workspace(dir,true);
        Check(!typeof(Model).Assembly.GetReferencedAssemblies().Any(x=>x.Name.StartsWith("Presentation")),"Shipped a WPF workbench");
        foreach(string action in new[]{"template","pending","learned","work","catalog","topics","route","sharing","settings","assessment","add"}){
            var r=Request(action);Check(r.ContainsKey("sheet")&&Cells(db).Count>0,action+" "+db.Message);
        }
        Console.WriteLine("PASS UE view model pages");
        int rev=db.Revision;
        var first=db.M.Data.Entries[0];
        Request("page",first.Id,"601");
        Check(db.Revision==rev&&db.M.Data.Entries[0].Page==250,"Invalid page was saved");
        Request("page",first.Id,"268");
        db.Dispatch(new Command{action="page",subject=0,id=first.Id,rev=rev,value="271"});
        Check(Repository.Load(Path.Combine(dir,"library.xml")).Entries[0].Page==268,"Stale edit was accepted");
        Request("progress",first.Id);
        CheckPreview(dir,db.M.Data.Entries[0]);
        Click("终页与手动勾选");Click("切换手动");
        Click("未学");Click("确认范围");
        Click("保存记录");
        var record=db.M.Data.Entries[0];
        Check(record.Page==280&&record.Schedule.Manual&&record.ReadCount>0,"Manual override: "+db.Message);
        Check(record.History.Count(h=>h.Page==280)==1&&!record.History.Any(h=>h.Page==600),"Preview added history");
        Request("progress",first.Id);Click("终页与手动勾选");Click("恢复自动");
        Click("确认范围","endd_rpc","130");Click("保存记录");
        Check(db.M.Data.Entries[0].EndPage("d_rpc")==130&&db.M.Data.Entries[0].TopicDone("d_rpc"),"Page boundary");
        Request("add");var added=Preview("0","200");
        Check(added["detail"].ToString().Contains("暂无估算")&&added["headline"].ToString().Contains("剩余 200 页"),"New book preview");
        Click("保存记录","name","Example","total","200","page","0","note","keep");
        Check(db.M.Data.Entries.Last().Note=="keep","Add record");
        string id=db.M.Data.Entries.Last().Id;
        Request("progress",id);
        Preview("200","200");
        Check(!db.M.Data.Entries.Last().Finished,"Preview archived a book");
        Click("保存记录");
        Check(db.M.Data.Entries.Last().Finished,"Complete and archive");
        Request("learned");
        Check(Cells(db).Any(c=>c.ContainsKey("text")&&c["text"].ToString().Contains("未关联知识点")),"Missing unlinked book guidance");
        Click("编辑");
        Check(Convert.ToDouble(Preview("","200")["fraction"])==1,"Blank completed page");
        Click("删除记录");Click("确认");
        Check(!db.M.Data.Entries.Any(b=>b.Id==id),"Record delete");
        Console.WriteLine("PASS page edits, stale protection, chapter endpoints, manual tracking, archive and delete");
        Request("plan","distributed");
        Click("自定义书籍");Click("自定义书籍");
        var keys=Cells(db).Where(x=>x.ContainsKey("key")).Select(x=>x["key"].ToString()).Where(k=>k.StartsWith("name")).ToArray();
        Check(keys.Length==2,"Multiple drafts");
        Click("立即开始");Click("保存书单",keys[0],"Volume A",keys[1],"Volume B","total"+keys[0].Substring(4),"300","total"+keys[1].Substring(4),"500");
        var plan=db.M.Data.Entries.First();
        Check(plan.IsReadingPlan&&plan.Total==800&&plan.State==1&&db.M.Data.FocusTopicId=="distributed","Create plan "+db.Message);
        Request("progress",plan.BookIds[0]);
        Check(Convert.ToDouble(Preview("120","300")["fraction"])==.4&&db.M.Data.Entries.First().Page==0,"Leaked plan preview");
        Request("page",plan.BookIds[0],"300");Request("page",plan.BookIds[1],"150");
        Check(db.M.Data.Entries.First().Page==450&&!db.M.LocalDone(db.M.Index["distributed"]),"Independent plan progress");
        Request("page",plan.BookIds[1],"500");
        Check(db.M.LocalDone(db.M.Index["distributed"])&&db.M.Subtopics(db.M.Index["distributed"]).All(db.M.LocalDone),"Direction completion");
        Request("learned");Click("管理书单");Click("解散书单");Click("确认");
        Check(!db.M.Data.Entries.Any(b=>b.IsReadingPlan)&&plan.BookIds.All(key=>db.M.Data.Entries.Any(e=>e.Id==key)),"Shared records lost");
        Request("catalog");Click("搜索","q","DDIA");Click("教材详情");Click("加入正在学习");
        Click("保存记录","total","600","page","40");
        Check(db.M.Data.Entries.Any(e=>e.TextbookId=="ds"&&e.Page==40),"Catalog selection "+db.Message);
        Console.WriteLine("PASS multi-book plan, sync, dissolution, edition choice and catalog search");
        Request("topics");Click("添加知识点");Click("保存知识点","name","Test topic","branch","Test branch","task","Test task");
        var topic=db.M.Data.Extra.Last();Request("topic",topic.Id);Click("自测与复习");
        Click("保存自测","note","Exam 1","right","4","count","5");
        Check(db.M.EvidenceFor(topic).Days>0,"Practice evidence");
        Click("自测与复习");Click("修正");Click("保存自测","right","3");
        Check(db.M.PracticesFor(topic).Single().Correct==3,"Practice correction");
        Request("assessment",topic.Area);Click("同题校准");Click("选择考查范围");Click("搜索","q","Test topic");Click("添加");Click("确认范围  ·  1");
        Click("保存校准","test","Questions","own","40","ref","90");
        Check(db.M.EvidenceFor(topic).Calibrated,"Scoped calibration "+db.Message);
        Request("assessment");Click("导出能力图");Click("维度明细");
        Click("全部证据  >");
        var rows=Cells(db);
        var where=rows.FindIndex(x=>x.ContainsKey("text")&&x["text"].ToString()=="同题校准");
        Check(where>=0,"Assessment evidence filter");
        Request("ui",rows[where+1]["id"].ToString());
        Check(Cells(db).Any(x=>x.ContainsKey("text")&&x["text"].ToString()=="Test topic"),"Filtered calibrated evidence");
        Click("评分细节");Check(db.Title=="Test topic","Wrong calibrated topic");
        Request("assessment","软件与信息系统");Click("导出能力图");
        Request("route");Click("导出路线");Click("知识点全图");Click("思维导图");Click("导出此图");Click("导出全图");Click("BACK");
        Click("下一步推荐");Click("归一化百分比");Click("导出推荐");Click("调整权重");
        Click("保存权重","w0","0");
        Check(db.Editing,"Accepted invalid weights");
        Click("恢复学科默认值");
        Request("work");Click("导出进度图");Request("pending");Click("待学知识点");Click("导出难度排序图");
        var plots=Directory.GetFiles(db.ChartsPath,"*.svg");
        Check(plots.Length>=9,"Missing SVG exports "+plots.Length);
        foreach(string file in plots)Check(new FileInfo(file).Length>200,"Empty SVG");
        Console.WriteLine("PASS self-tests, validation, calibration, route navigation, weights and nine SVG exports");
        Request("sharing");Click("暂停同步");Click("恢复同步");Click("停用");
        Check(SharingSettings.Load(Path.Combine(dir,"cross-subject.xml")).Disabled.Count==1,"Disable bridge");
        Click("启用");
        Request("template");Click("创建自定义学科");Click("创建并进入","name","Test subject");
        Check(db.M.Data.Custom,"Custom subject creation");
        Request("topics");Click("添加知识点");Click("保存知识点","name","Learn","branch","Research","task","Test");
        Request("sharing");Click("添加关联");Click("选择来源知识点");Click("选择");Click("选择接收知识点");Click("选择");Click("保存关联");
        Check(SharingSettings.Load(Path.Combine(dir,"cross-subject.xml")).Links.Count==1,"Custom sync");
        Request("sharing");Click("自定义关联  1");Click("移除");Click("确认");
        Check(SharingSettings.Load(Path.Combine(dir,"cross-subject.xml")).Links.Count==0,"Unlink mapping");
        Request("settings");Click("应用分辨率","width","1920","height","1080");Click("流畅   60");
        var loaded=new Workspace(dir,true);
        Check(loaded.Profiles.Count==4&&loaded.Width==1920&&loaded.Height==1080&&loaded.Fps==60,"Restoring preferences");
        Check(loaded.M.Data.Practices.Count==1&&loaded.M.Data.Entries[0].Page==280,"Existing user profile compatibility");
        foreach(var p in loaded.Profiles){
            CheckPointLabels(p.M);
            loaded.Subject=loaded.Profiles.IndexOf(p);
            foreach(string action in new[]{"sharing","assessment","topics","work","pending","route","catalog","settings"}){
                var reply=loaded.Dispatch(new Command{subject=loaded.Subject,rev=loaded.Revision,action=action});
                Check(reply.ContainsKey("sheet"),p.Name+" "+action+": "+loaded.Message);
            }
        }
        Console.WriteLine("PASS cross-subject sharing, custom subject creation, display persistence and profile reload");
        db=new Workspace(dir,true);
        Request("pending");Click("分布式系统");Click("记录整方向已学");Click("保存记录");
        Check(db.M.LocalDone(db.M.Index["distributed"]),"Direction completion "+db.Message);
        Request("add");Click("按名称建议","name","算法导论");Click("保存记录","total","800","page","30");
        Check(db.M.Data.Entries.Any(b=>b.Title=="算法导论"&&b.Topics.Contains("alg")),"Title suggestions "+db.Message);
        Console.WriteLine("PASS direction shortcut and suggestions from current input");
        Request("recommend");Click("归一化百分比");Check(db.Relative,"Missing normalized ratings");
        Request("pending");Click("独立推荐度");Check(!db.Relative,"Rating toggle in planned books");
        Request("settings");Click("125%");Click("归一化百分比");
        var another=new Workspace(dir,true);
        Check(another.Scale==125&&another.Relative&&another.Width==1920&&another.Fps==60,"Preferences not persisted");
        Request("scale","","900");Check(db.Scale==125,"Accepted out-of-range scale");
        Request("assessment");Click("维度明细");Click("查看第三级");Check(db.Title!="维度明细","Nested chart");
        var subgroup=db.M.Areas.SelectMany(a=>db.M.AbilityAxes(a)).First(a=>a.IsGroup);
        Check(Cells(db).Any(x=>x.ContainsKey("text")&&x["text"].ToString()==subgroup.Name+"   "+Model.Points(subgroup.Score)+" / 100"),"Wrong group subtotal");
        var results=LocalGuide.Describe(db.M,db.M.Topics.Where(t=>!db.M.Done(t)).Take(6).ToList());
        Check(results.Sum(v=>Convert.ToInt32(Math.Round((double)v.GetType().GetProperty("share").GetValue(v,null)*10)))==1000,"Normalized search results");
        File.WriteAllText(Path.Combine(dir,"graphics.settings"),"1280 720 45");
        var legacy=new Workspace(dir,true);
        Check(legacy.Width==1280&&legacy.Height==720&&legacy.Scale==100&&!legacy.Relative,"Legacy settings");
        Console.WriteLine("PASS independent and normalized ratings, third-level chart, screen preferences and migration");
        return 0;
    }
}
