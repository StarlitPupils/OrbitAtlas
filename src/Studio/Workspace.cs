using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Web.Script.Serialization;

namespace Orbit {
internal static class AssessmentFormat {
    public static string Percent(double value){
        return value>0&&value<.001?"<0.1%":(100*value).ToString("0.#")+"%";
    }
    public static string Modes(PracticeInterval mode){
        return Practice.Modes[mode.Mode]+"   "+Percent(mode.Accuracy)+"    ·    95% 参考区间 "+
            Percent(mode.Low)+" – "+Percent(mode.High)+"    ·    折算 "+(mode.Count<.01?"<0.01":mode.Count.ToString("0.##"))+" 题";
    }
}
internal static class U {
    public const string Aqua="#53def8",Mint="#58e1cc",Gold="#ffcd79",Lilac="#b89bff",Ink="#eff7ff",
        Bg="#060e1d",Soft="#bbd3e8",Muted="#89a5c3",Surface="#102036",Edge="#254058";
    public static string Join(IEnumerable<string> a){return string.Join("、",a);}
    public static string Short(string s,int n){
        s=(s??"").Replace("\r"," ").Replace("\n"," ");return s.Length<=n?s:s.Substring(0,n-1)+"…";
    }
}
internal class Profile {
    public string Path,Feed,Problem;
    public string Key {get{return System.IO.Path.GetFileName(Path);}}
    public string Name {get{return M.Data.Name+(M.Data.Custom?" · 自定义":"");}}
    public Model M;
    public FrontierSnapshot Bulletin=new FrontierSnapshot();
    public List<Topic> Papers=new List<Topic>();
    public bool Blocked;
}
internal sealed class Command {
    public string action {get;set;}
    public int subject {get;set;}
    public int serial {get;set;}
    public int rev {get;set;}
    public int view {get;set;}
    public string id {get;set;}
    public string value {get;set;}
    public Dictionary<string,string> fields {get;set;}
}
internal sealed partial class Workspace {
    internal readonly List<Profile> Profiles=new List<Profile>();
    internal readonly string Folder,ChartsPath;
    readonly string syncPath;
    SharingSettings sharing;
    SubjectSharing links;
    string syncError;
    internal int Subject,Revision=1;
    internal bool Changed=true,Motion=true,Quit,Test;
    internal int Width,Height,Fps=45,Scale=100;
    internal bool Relative;
    internal Profile P {get{return Profiles[Subject];}}
    internal Model M {get{return P.M;}}
    internal string DisplayPath {get{return Path.Combine(Folder,"display.settings");}}
    string ScreenPath {get{return Path.Combine(Folder,"graphics.settings");}}
    readonly Dictionary<string,string> none=new Dictionary<string,string>();
    LocalGuide guide;Model guideFor;
    internal Workspace(string dir,bool test=false){
        Folder=dir;Test=test;Directory.CreateDirectory(dir);
        string pics=Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        ChartsPath=Path.Combine(test||string.IsNullOrEmpty(pics)?dir:pics,"OrbitAtlas图表");
        syncPath=Path.Combine(dir,"cross-subject.xml");
        foreach(string key in new[]{"library.xml","mathematics.xml","physics.xml"}.Concat(
            Directory.GetFiles(dir,"subject-*.xml").Select(Path.GetFileName).OrderBy(s=>s))){
            var p=new Profile{Path=Path.Combine(dir,key)};
            var empty=key=="mathematics.xml"?Library.Mathematics():key=="physics.xml"?Library.Physics():new Library();
            try{
                var lib=File.Exists(p.Path)?Repository.Load(p.Path):empty;
                if(lib.Custom!=key.StartsWith("subject-")||!lib.Custom&&(lib.IsMath!=empty.IsMath||lib.IsPhysics!=empty.IsPhysics))
                    throw new InvalidDataException("档案与学科不符");
                p.M=new Model(lib);
                if(!lib.Custom){
                    p.Feed=Path.Combine(dir,(lib.IsMath?"mathematics-":lib.IsPhysics?"physics-":"")+"frontier.xml");
                    p.Bulletin=Frontier.Load(p.Feed);
                    ApplyFeed(p,p.Bulletin);
                }
            }catch(Exception ex){
                p.Blocked=true;p.Problem="无法读取 "+key+"，已保护原档案。"+ex.GetBaseException().Message;
                if(key.StartsWith("subject-"))empty=new Library{Custom=true,Name=key,Dimensions=new List<string>{"基础","应用","研究"}};
                p.M=new Model(empty);
            }
            Profiles.Add(p);
        }
        try{sharing=SharingSettings.Load(syncPath);}catch(Exception ex){sharing=new SharingSettings{Paused=true};syncError=ex.GetBaseException().Message;}
        Link();
        try{
            Motion=!File.Exists(DisplayPath)||File.ReadAllText(DisplayPath).Trim()!="reduced";
            if(File.Exists(ScreenPath)){
                var v=File.ReadAllText(ScreenPath).Trim().Split(' ').Select(int.Parse).ToArray();
                if(v.Length>=3&&DisplayValid(v[0],v[1],v[2])){
                    Width=v[0];Height=v[1];Fps=v[2];
                    if(v.Length>=4&&v[3]>=80&&v[3]<=150)Scale=v[3];
                    Relative=v.Length>=5&&v[4]==1;
                }
            }
        }catch(Exception){Width=Height=0;Fps=45;}
    }
    static void ApplyFeed(Profile p,FrontierSnapshot latest){
        var topics=Frontier.Topics(latest,p.M).ToList();
        if(topics.Count==0&&p.Papers.Count==0){p.Bulletin=latest;return;}
        var candidate=new Model(p.M.Data.Copy(),topics);
        p.Papers=topics;p.M=candidate;p.Bulletin=latest;
    }
    void Link(){
        links=new SubjectSharing(Profiles.ToDictionary(p=>p.Key,p=>p.M),sharing);
        guideFor=null;guide=null;Invalidate();
    }
    internal void Invalidate(){Revision++;Changed=true;}
    void Save(Action<Library> change,string message){
        Require(!P.Blocked,"档案读取失败，已禁止写入。请检查本地文件与备份。");
        var copy=M.Data.Copy();change(copy);M.KeepReferencedPapers(copy);
        var next=new Model(copy,P.Papers);
        Repository.Save(copy,P.Path);P.M=next;Link();Message=message;
    }
    void Sync(Action<SharingSettings> update){
        Require(syncError==null,"无法读取同步设置，原文件已保护。");
        var copy=sharing.Copy();update(copy);copy.Save(syncPath);sharing=copy;Link();Message="已更新学科关联";
    }
    static void Require(bool test,string reason){if(!test)throw new InvalidDataException(reason);}
    internal object Snapshot(){
        var now=DateTime.UtcNow;
        return new{rev=Revision,motion=Motion,fps=Fps,scale=Scale,relative=Relative?1:0,subjects=Profiles.Select(p=>LocalGuide.Snapshot(p.M,p.Name,now)).ToArray()};
    }
    internal string Message="";
    // A frame holds its local drafts and filters. Only IDs bound on the most recent
    // render can cause an operation. No paths or commands are accepted from a widget.
    sealed class Frame {
        internal string Title,Caption,Key;
        internal int Nav,Offset,Subject;
        internal Action Draw;
        internal bool Editing;
        internal Dictionary<string,string> Data=new Dictionary<string,string>();
    }
    readonly Stack<Frame> history=new Stack<Frame>();
    Frame frame;
    int generation,sequence,enter,poll;
    readonly List<Action> actions=new List<Action>();
    readonly List<object> rows=new List<object>();
    readonly HashSet<string> fields=new HashSet<string>();
    object chart,previewPatch;
    bool reset,close,resize;
    int changeSubject=-1;
    internal IEnumerable<object> Content {get{return rows;}}
    internal bool Editing {get{return frame!=null&&(frame.Editing||history.Any(x=>x.Editing));}}
    internal int View {get{return generation;}}
    internal string Title {get{return frame==null?"":frame.Title;}}
    void Open(string title,Action draw,int nav=0,string caption="",bool edit=false){
        if(frame!=null){Require(history.Count<64,"请返回上级页面");history.Push(frame);}
        frame=new Frame{Title=title,Draw=draw,Caption=caption,Key=(++sequence).ToString(),Nav=nav==0&&frame!=null?frame.Nav:nav,Subject=Subject,Editing=edit};
        reset=true;
    }
    void Root(){history.Clear();frame=null;actions.Clear();fields.Clear();chart=null;}
    void Back(){
        if(history.Count==0){Root();close=true;return;}
        frame=history.Pop();Subject=frame.Subject;reset=false;
    }
    void Confirm(string title,string detail,Action accepted){
        Open(title,()=>{Card(T(detail));Row(B("取消",Back),B("确认",()=>{Back();accepted();},"warn"));});
    }
    void Leave(){
        if(frame!=null&&frame.Editing)Confirm("退出编辑","本页未保存的修改将被丢弃。",Back);
        else Back();
    }
    string Get(string key,string fallback=""){
        string v;return frame.Data.TryGetValue(key,out v)?v:fallback;
    }
    void Set(string key,string value){frame.Data[key]=value;}
    string Need(string key,string label){
        var text=Get(key).Trim();Require(text.Length>0,"请填写"+label);return text;
    }
    int Num(string key,int fallback=0){
        int value;return int.TryParse(Get(key),out value)?value:fallback;
    }
    bool Flag(string key){return Get(key)=="1";}
    void Restart(){frame.Offset=0;reset=true;}
    int Bind(Action action){actions.Add(action);return actions.Count;}
    object T(string text,string kind="text",int w=0){return new{kind,text,w};}
    object Tag(string text,int w=0){return T(text,"tag",w);}
    object Small(string text,int w=0){return T(text,"muted",w);}
    object Bar(double value){return new{kind="meter",value};}
    object B(string text,Action go,string kind="button",int w=0){
        int id=Bind(go);return new{text,id,kind,w};
    }
    object Go(string text,Action go){
        int id=enter=Bind(go);return new{text,id,kind="main"};
    }
    object Input(string key,string value="",string hint="",int w=0,bool memo=false){
        fields.Add(key);if(!frame.Data.ContainsKey(key))Set(key,value??"");
        return new{key,text=Get(key),hint,w,kind=memo?"memo":"input"};
    }
    void Row(params object[] cells){rows.Add(new{tone=0,cells=cells.Where(x=>x!=null).ToArray()});}
    void Card(params object[] cells){rows.Add(new{tone=1,cells=cells.Where(x=>x!=null).ToArray()});}
    void Header(string name,params object[] more){rows.Add(new{tone=2,cells=new[]{T(name,"title")}.Concat(more.Where(x=>x!=null)).ToArray()});}
    void Field(string label,string key,string value="",string hint="",bool memo=false){Row(Tag(label,160),Input(key,value,hint,0,memo));}
    void Help(string text){Row(Small(text));}
    object Switch(string name,string key){
        return B((Flag(key)?"已选 · ":"")+name,()=>{Set(key,Flag(key)?"":"1");Restart();},Flag(key)?"main":"button");
    }
    void Choose(string label,IList<string> labels,int selected,Action<int> set){
        Open(label,()=>{
            var all=Enumerable.Range(0,labels.Count).Where(i=>Has(labels[i],Get("q"))).ToList();
            if(labels.Count>10)Search("输入关键词");
            foreach(int i in Page(all,12)){
                int v=i;Card(T(labels[v]),B(v==selected?"已选择":"选择",()=>{Back();set(v);},v==selected?"main":"button"));
            }
        });
    }
    object Filter(string key,string label,IList<string> options,int fallback=0){
        var index=Math.Max(0,Math.Min(options.Count-1,Num(key,fallback)));
        return B((label==""?"":label+"  ·  ")+U.Short(options[index],19)+"  >",()=>Choose(label==""?"选择条件":label,options,index,i=>{Set(key,i.ToString());Restart();}));
    }
    static bool Has(string value,string q){return string.IsNullOrWhiteSpace(q)||(value??"").IndexOf(q.Trim(),StringComparison.OrdinalIgnoreCase)>=0;}
    void Search(string hint,params object[] extras){
        Row(new[]{Input("q","",hint),Go("搜索",Restart),B("清空",()=>{Set("q","");Restart();})}.Concat(extras).ToArray());
    }
    IEnumerable<T> Page<T>(List<T> values,int n=10){
        int count=values.Count,pages=Math.Max(1,(count+n-1)/n);
        frame.Offset=Math.Min(pages-1,Math.Max(0,frame.Offset));
        if(count>n)Row(Small("共 "+count+" 项     /     "+(frame.Offset+1)+"  /  "+pages),
            frame.Offset>0?B("上一页",()=>{frame.Offset--;reset=true;}):null,
            frame.Offset+1<pages?B("下一页",()=>{frame.Offset++;reset=true;}):null);
        if(count==0)Help("暂无符合条件的记录");
        return values.Skip(frame.Offset*n).Take(n);
    }
    object Render(){
        rows.Clear();fields.Clear();actions.Clear();enter=poll=0;chart=null;
        frame.Draw();
        return new{title=frame.Title,caption=frame.Caption,view=++generation,key=frame.Key,nav=frame.Nav,back=history.Count>0||frame.Editing?1:0,
            editing=Editing?1:0,reset=reset?1:0,enter,rows=rows.ToArray(),graph=chart,poll};
    }
    void Execute(Command cmd){
        int index;
        Require(frame!=null&&cmd.view==generation,"页面已更改，请重新选择");
        Require(int.TryParse(cmd.id,out index),"无法识别操作");
        Require(index>=0&&index<=actions.Count,"无效的操作");
        AcceptFields(cmd);
        if(index==0)Leave();else actions[index-1]();
    }
    void AcceptFields(Command cmd){
        foreach(var pair in cmd.fields??none){
            if(!fields.Contains(pair.Key))continue;
            string v=pair.Value??"";Require(v.Length<=6000,"输入内容过长");Set(pair.Key,v);
        }
    }
    internal Dictionary<string,object> Dispatch(Command cmd){
        var response=new Dictionary<string,object>{{"subject",cmd.subject},{"serial",cmd.serial}};
        close=resize=reset=false;Message="";changeSubject=-1;previewPatch=null;
        try{
            Require(cmd.subject>=0&&cmd.subject<Profiles.Count&&cmd.rev==Revision,"本地记录已更新，请重试");
            if(cmd.action=="motion"){
                bool value=cmd.value=="on";File.WriteAllText(DisplayPath,value?"animated":"reduced");Motion=value;Changed=true;
            }else if(cmd.action=="scale"){
                if(cmd.view==generation)AcceptFields(cmd);
                int scale;
                Require(int.TryParse(cmd.value,out scale),"无效的缩放比例");
                DisplayScale(scale);response["scale"]=Scale;
            }else if(cmd.action=="rating"){
                RatingMode(cmd.value=="relative");response["normalized"]=Relative;
            }else if(cmd.action=="exit"){
                if(cmd.view==generation)AcceptFields(cmd);
                if(Editing)Confirm("完全退出","还有未保存的编辑，是否放弃修改并退出？",()=>Quit=true);
                else Quit=true;
            }else if(cmd.action=="ui"){
                Execute(cmd);
            }else{
                Subject=cmd.subject;Root();
                if(cmd.action=="ask"){
                    if(guideFor!=M){guide=new LocalGuide(M);guideFor=M;}
                    var result=guide.Find(cmd.value??"");
                    response["items"]=LocalGuide.Describe(M,result);
                    if(result.Length==0)Message="没有匹配结果，请调整问题或切换学科。";
                }else Launch(cmd);
            }
            // A preview does not rebind action IDs or replace live edit controls.
            if(previewPatch!=null)response["preview"]=previewPatch;
            else if(frame!=null&&cmd.action!="motion"&&cmd.action!="rating"&&
               (cmd.action!="scale"||(cmd.view==generation&&frame.Title=="显示与设置")))response["sheet"]=Render();
            if(close)response["closeSheet"]=true;
            if(changeSubject>=0)response["openSubject"]=changeSubject;
            if(resize){var size=ScreenSize();response["width"]=size[0];response["height"]=size[1];}
        }catch(Exception ex){
            Message=ex.GetBaseException().Message;
            if(frame!=null&&cmd.action=="ui"&&cmd.view==generation){
                try{response["sheet"]=Render();}catch(Exception){Root();response["closeSheet"]=true;}
            }
        }
        response["message"]=Message;
        return response;
    }
    void Launch(Command cmd){
        Entry book=M.Data.Entries.FirstOrDefault(e=>e.Id==cmd.id&&!e.IsReadingPlan);
        Topic topic;M.Index.TryGetValue(cmd.id??"",out topic);
        switch(cmd.action){
            case "template":Templates();break;
            case "pending":Shelf(0);break;
            case "work":Shelf(1);break;
            case "learned":Shelf(2);break;
            case "sharing":Sharing();break;
            case "topics":Catalog();break;
            case "catalog":Books();break;
            case "route":Route();break;
            case "recommend":Recommendations();break;
            case "settings":Settings();break;
            case "add":Edit(new Entry{State=1});break;
            case "topic":Require(topic!=null,"找不到该知识点");TopicPage(topic);break;
            case "assessment":Assessment(M.Areas.Contains(cmd.id)?cmd.id:null);break;
            case "plan":ChoosePlan(topic,true);break;
            case "progress":Require(book!=null,"找不到这条记录");Edit(book,true);break;
            case "history":Require(book!=null,"找不到这条记录");History(book);break;
            case "page":
                int n;
                Require(book!=null&&book.Kind=="书籍"&&book.State==1&&book.Total>0&&int.TryParse(cmd.value,out n),"请核对当前书籍和页码");
                n=int.Parse(cmd.value);Require(n>=0&&n<=book.Total,"页码超出本书范围");
                if(n==book.Page){Message="页码未变化";break;}
                Save(d=>d.Entries[d.Entries.IndexOf(book)]=book.WithProgress(n),n==book.Total?"阅读完成，已归档":"页码已保存");
                break;
            default:throw new InvalidDataException("无法识别操作");
        }
    }
}
}
