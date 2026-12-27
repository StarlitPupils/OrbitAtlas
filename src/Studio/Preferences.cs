using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using System.Reflection;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace Orbit {
internal sealed partial class Workspace {
    static bool DisplayValid(int w,int h,int fps){
        return ((w==0&&h==0)||(w>=960&&h>=540&&w<=7680&&h<=4320))&&fps>=24&&fps<=90;
    }
    internal IntPtr DisplayHandle;
    internal int[] ScreenSize(){
        var area=(DisplayHandle!=IntPtr.Zero?Screen.FromHandle(DisplayHandle):Screen.PrimaryScreen).WorkingArea;
        int w=Width==0?(int)(area.Width*.9):Width;
        int h=Height==0?(int)Math.Min(w*.61,area.Height*.87):Height;
        return new[]{Math.Min(w,Math.Max(800,area.Width-22)),Math.Min(h,Math.Max(500,area.Height-54))};
    }
    void StoreDisplay(int w,int h,int fps,int scale,bool relative){
        Require(scale>=80&&scale<=150,"界面缩放范围为 80%–150%");
        File.WriteAllText(ScreenPath,w+" "+h+" "+fps+" "+scale+" "+(relative?"1":"0"));
        Width=w;Height=h;Fps=fps;Scale=scale;Relative=relative;Changed=true;
    }
    void DisplayScale(int value){
        StoreDisplay(Width,Height,Fps,value,Relative);
        Message="界面缩放   "+Scale+"%";
    }
    void RatingMode(bool relative){
        StoreDisplay(Width,Height,Fps,Scale,relative);
        Message=relative?"已按本组候选归一化，合计 100%":"每项独立计算，100% 表示最推荐";
    }
    object RatingChoice(bool relative){
        return B(relative?"归一化百分比":"独立推荐度",()=>RatingMode(relative),relative==Relative?"main":"button");
    }
    void ScreenMode(int w,int h,int fps,bool rateOnly=false){
        Require(DisplayValid(w,h,fps),"请设置 960 × 540 至 7680 × 4320 的分辨率，帧率范围 24–90");
        StoreDisplay(w,h,fps,Scale,Relative);
        resize=!rateOnly;
        var size=ScreenSize();Set("width",size[0].ToString());Set("height",size[1].ToString());
        Message="显示设置已保存";
    }
    void External(string target){
        if(Test)return;
        Require(target==Folder||target==ChartsPath||target.StartsWith("https://",StringComparison.OrdinalIgnoreCase),"此链接不可打开");
        Process.Start(new ProcessStartInfo(target){UseShellExecute=true});
    }
    void Settings(){
        Open("显示与设置",()=>{
            var size=ScreenSize();
            Header("窗口尺寸偏好",Tag((Width==0?"自动适配    /    ":"")+size[0]+" × "+size[1],254));
            Row(B("自动适配",()=>ScreenMode(0,0,Fps)),B("1280 × 720",()=>ScreenMode(1280,720,Fps)),
                B("1600 × 900",()=>ScreenMode(1600,900,Fps)),B("1920 × 1080",()=>ScreenMode(1920,1080,Fps)),
                B("2560 × 1440",()=>ScreenMode(2560,1440,Fps)),B("3840 × 2160",()=>ScreenMode(3840,2160,Fps)));
            Row(Tag("自定义宽高",135),Input("width",size[0].ToString(),"宽",188),T("×","muted",20),
                Input("height",size[1].ToString(),"高",188),Go("应用分辨率",()=>ScreenMode(Num("width",-1),Num("height",-1),Fps)));
            Help("窗口可自由拖动边缘调整大小。按 F11 或 Alt + Enter 在桌面原生分辨率全屏与窗口之间切换。");
            Card(new[]{Tag("界面缩放    "+Scale+"%",181)}.Concat(new[]{80,90,100,110,125,150}.Select(z=>
                B(z+"%",()=>DisplayScale(z),Scale==z?"main":"button"))).ToArray());
            Help("Ctrl + / Ctrl − 调整界面，Ctrl 0 恢复 100%。小窗口会自动调整字号并换行。");
            Card(Tag("前台动效上限"),B("节能   24",()=>ScreenMode(Width,Height,24,true),Fps==24?"main":"button"),
                B("均衡   45",()=>ScreenMode(Width,Height,45,true),Fps==45?"main":"button"),B("流畅   60",()=>ScreenMode(Width,Height,60,true),Fps==60?"main":"button"),
                B("高刷新   90",()=>ScreenMode(Width,Height,90,true),Fps==90?"main":"button"));
            Help("静态阅读时降低刷新频率，操作时恢复。最小化到托盘会释放渲染进程，再次打开需短暂加载。");
            Row(Tag("推荐显示",174),RatingChoice(false),RatingChoice(true));
            Header("本地数据",B("打开数据目录",()=>External(Folder)),B("创建桌面快捷方式",()=>{if(!Test)Desktop.Shortcut(Desktop.Running);Message="已创建桌面快捷方式";}));
            Row(Small(Test?@"%LOCALAPPDATA%\SCIpower":Folder));Help("学习档案、个人笔记与阅读记录均保存在这台电脑上。迁移前请退出软件并复制整个目录。");
            foreach(var p in Profiles.Where(x=>x.Blocked))Row(Tag(p.Problem));
            Header("OrbitAtlas    /    "+ReleaseInfo.Tag,B("来源与评分口径",Sources),B("引擎声明",Notices),B("GitHub",()=>External(ReleaseInfo.Releases)));
            if(work!=null)poll=Bind(()=>{});
            Card(T(updateStatus),B("刷新状态",()=>{}),work==null?B("检查新版本",CheckUpdate,"main"):B("取消",CancelUpdate,"warn"));
            if(work==null&&available!=null){
                if(available.Newer&&available.Package!=null)Row(B("下载更新并重启",InstallUpdate,"main"));
                Row(T(available.Notes));
            }
            if(Desktop.Installed)Row(B("一键卸载",()=>Confirm("退出并卸载","将移除已安装的程序及快捷方式，保留你的学习数据。",()=>{
                if(!Test&&Desktop.Installed&&work==null)Quit=Desktop.BeginRemoval();
            }),"warn"));
        },107,"DISPLAY    /    界面与缩放");
    }
    OnlineUpdate available;
    CancellationTokenSource work;
    string updateStatus="从 GitHub 检查正式版，升级会保留本机学习档案。";
    internal void CancelUpdate(){if(work!=null)work.Cancel();}
    async void CheckUpdate(){
        if(Test||work!=null)return;
        work=new CancellationTokenSource();available=null;updateStatus="正在检查更新…";
        try{
            available=await OnlineUpdate.Check(work.Token);
            updateStatus=available.Newer?"可更新至 "+available.Tag:"当前已是最新正式版";
        }catch(Exception e){updateStatus=work.IsCancellationRequested?"已取消":"检查失败 · "+e.GetBaseException().Message;}
        finally{work.Dispose();work=null;}
    }
    async void InstallUpdate(){
        if(Test||work!=null||available==null||available.Package==null)return;
        var release=available;work=new CancellationTokenSource();var token=Guid.NewGuid().ToString("N");
        string file=Desktop.TempFile(token);bool created=false;
        updateStatus="正在下载 "+release.Tag;
        try{
            using(var stream=new FileStream(file,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None,65536,true)){
                created=true;await release.Download(stream,new Progress<double>(fraction=>{if(work!=null)updateStatus="正在下载  "+Model.Percent(fraction);}),work.Token);
            }
            work.Token.ThrowIfCancellationRequested();
            Require(!Editing,"请先完成正在进行的编辑，再重新更新");
            using(var locked=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.Read)){
                Require("sha256:"+Desktop.Digest(locked)==release.Package.digest.ToLowerInvariant(),"安装包校验失败");
                release.VerifyInstaller(file);
                Require(OnlineUpdate.PrepareRestart(token),"安装程序未就绪");
                Quit=true;
            }
        }catch(Exception e){updateStatus=work.IsCancellationRequested?"下载已取消":"更新失败 · "+e.GetBaseException().Message;}
        finally{if(created&&!Quit)Desktop.TryDelete(file);work.Dispose();work=null;}
    }
    readonly Dictionary<Profile,Task<FrontierSnapshot>> fetching=new Dictionary<Profile,Task<FrontierSnapshot>>();
    void Fetch(Profile p){
        if(Test||p.Feed==null||p.Blocked||fetching.ContainsKey(p))return;
        p.Problem="";fetching[p]=Frontier.Fetch(p.Bulletin,p.M.Data.Curriculum);
    }
    internal void Pump(bool start){
        if(start)foreach(var p in Profiles.Where(x=>DateTime.UtcNow-x.Bulletin.CheckedUtc>=TimeSpan.FromMinutes(15)))Fetch(p);
        if(Editing)return;
        bool rebuild=false;
        foreach(var p in fetching.Where(x=>x.Value.IsCompleted).Select(x=>x.Key).ToArray()){
            try{
                var next=fetching[p].GetAwaiter().GetResult();
                Frontier.Save(p.Feed,next);
                var changed=!p.Bulletin.Items.Select(x=>x.Number+x.Version+x.Title).SequenceEqual(next.Items.Select(x=>x.Number+x.Version+x.Title));
                if(changed){ApplyFeed(p,next);rebuild=true;}else p.Bulletin=next;
            }catch(Exception e){p.Problem="沿用上次缓存 · "+e.GetBaseException().Message;}
            finally{fetching.Remove(p);}
        }
        if(rebuild)Link();
    }
    void Notices(){
        Open("组件声明",()=>{
            var parts=new List<string>();
            foreach(string res in new[]{"engine-terms","engine-licenses"}){
                using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(res))
                using(var reader=new StreamReader(stream)){
                    var lines=reader.ReadToEnd().Split('\n');
                    for(int i=0;i<lines.Length;i+=20)parts.Add(string.Join("\n",lines.Skip(i).Take(20)));
                }
            }
            foreach(var text in Page(parts,4))Row(T(text));
        });
    }
    // Each row links a curriculum field to representative nodes in the same
    // underlying catalog used by both the roadmap and the assessment.
    static readonly string[][] Coverage={
        new[]{
            "计算机工程|cpu,vlsi,fpga,codesign","计算机科学|theory,alg,os,ml","网络安全|cryptobasic,sec,ir,privacy",
            "信息系统|is,enterprise,decision,itgov","信息技术|net,itops,infra,cloud",
            "软件工程|req,arch,testing,maint","数据科学|eda,stat,mine,eval"},
        new[]{
            "AI · 人工智能|know,ml,plan,agent","AL · 算法基础|alg,dp,galg,theory","AR · 体系结构与组织|cpu,pipe,mem",
            "DM · 数据管理|sql,txn,warehouse,ddb","FPL · 程序设计语言基础|paradigm,types,comp","GIT · 图形与交互技术|geom,render,anim",
            "HCI · 人机交互|ui,ux,access,hai","MSF · 数学与统计基础|proof,linear,prob,stat","NC · 网络与通信|net,transport,rout",
            "OS · 操作系统|os,concur,vm,file","PDC · 并行与分布式计算|par,hpc,dist,cons","SDF · 软件开发基础|code,abstract,debug",
            "SE · 软件工程|req,arch,testing,proj","SEC · 安全|sec,auth,secure","SEP · 社会、伦理与职业|ethic,gov,comm",
            "SF · 系统基础|binary,mem,perf,virt","SPD · 专用平台开发|web,mobile,mcu,xr"},
        new[]{
            "APP · 应用领域|aisci,edu,bioinfo","AUD · 音频与语音|signal,audio,asr","CMS · 认知建模与认知系统|cog,know",
            "CSO · 约束满足与优化|solver,integer,opt","CV · 计算机视觉|vision,vision3d,multi","DMKM · 数据挖掘与知识管理|mine,kg,reco",
            "GTEP · 博弈与经济机制|game,mas","HAI · 人与人工智能|hai,fair,align","KRR · 知识表示与推理|know,kg,neurosym",
            "MAS · 多智能体系统|mas,agent,selfimprove","ML · 机器学习|ml,learnth,nn,pretrain","NLP · 自然语言处理|nlp,att,langtask",
            "PEAI · 人工智能哲学与伦理|ethic,fair,align","PRS · 规划、路径与调度|plan,galg,sched","ROB · 智能机器人|robot,slam,embodied",
            "RU · 不确定性推理|pgm,bayes,prob","SO · 搜索与优化|search,heur,evol"}
    };
    void CoveragePage(){
        Open("覆盖范围",()=>{
            if(M.Data.Custom||M.Data.IsMath||M.Data.IsPhysics){
                Row(Filter("area","维度",M.Areas));
                string area=M.Areas[Num("area")];
                foreach(var group in M.Topics.Where(t=>t.Area==area).GroupBy(t=>t.Branch)){
                    var t=group.First();Card(T(group.Key),Small(U.Short(U.Join(group.Select(x=>x.Name)),65)),B("定位",()=>Map(area,group.Key,t.Id)));
                }
            }else{
                Row(Filter("catalog","参考体系",new[]{"CC2020","CS2023","AAAI-27"}));
                foreach(var line in Coverage[Num("catalog")]){
                    var split=line.Split('|');var keys=split[1].Split(',').Where(M.Index.ContainsKey).ToArray();
                    if(keys.Length>0)Card(T(split[0]),Small(Names(keys)),B("定位",()=>Map(null,null,keys[0])));
                }
            }
        });
    }
    void Sources(){
        Open("来源与评分口径",()=>{
            Header("分数是学习证据的估计值",B("课程覆盖范围",CoveragePage));
            Row(T("综合分 = 阅读分 + (100 − 阅读分) × 维度平均分 ÷ 100。读完第一本书获得 10 分阅读分，关联的知识点另外贡献分数。"));
            Row(T("阅读分 = 30 × 已读本数 ÷ (2 + 已读本数)。读到一半计 0.5 本。同一本书只取最高进度，书单和跨学科同步不重复计本数。"));
            Row(T("维度得分 = 100 × 加权平均证据的 0.35 次方。难度影响权重，先修缺口会折减估计值。自测、复习和多本教材均可提供证据。"));
            Row(T("未关联知识点的书只计阅读分。可在「编辑」中补充实际学习的知识点。没有证据的维度仍为 0 分。"));
            Row(T("只有原始能力分超过 100 分，才按 100 ÷ 本学科最高原始分等比例缩减。自测正确率和推荐百分比保持不变。"));
            Row(T("GPT-6.3 Astra 是本地设定的满分参照。未进行同题校准时仅表示模型估分。校准只应用于选定题集与知识点。"));
            Row(T("导学使用本机朴素贝叶斯分类、目录检索和先修图排序。独立百分比衡量学习适配度，归一化百分比用于比较同批候选项。"));
            Header("参考资料");
            foreach(var pair in References)Card(T(pair[0]),B("打开来源",()=>External(pair[1])));
        });
    }
    static readonly string[][] References={
        new[]{"MIT · 物理学专业本科课程","https://physics.mit.edu/academic-programs/undergrads/major/"},
        new[]{"MIT · 物理学博士培养与研究方向","https://physics.mit.edu/academic-programs/graduate-students/doctoral-guidelines/"},
        new[]{"AAPT · 本科物理实验课程建议","https://www.aapt.org/Resources/upload/LabGuidlinesDocument_EBendorsed_nov10.pdf"},
        new[]{"MSC2020 · 数学主题分类","https://msc2020.org/"},
        new[]{"MIT · 数学本科课程","https://math.mit.edu/academics/undergrad/major/course18/index.html"},
        new[]{"MIT · 数学博士资格考试","https://math.mit.edu/academics/grad/phd/timeline/quals.html"},
        new[]{"ACM / IEEE · Computing Curricula 2020","https://www.acm.org/binaries/content/assets/education/curricula-recommendations/cc2020.pdf"},
        new[]{"ACM / IEEE-CS / AAAI · CS2023 知识领域","https://csed.acm.org/knowledge-areas/"},
        new[]{"AAAI · 人工智能研究主题分类","https://aaai.org/conference/aaai/aaai-27/areas-and-topics/"},
        new[]{"Stanford CS336 · 语言模型训练与推理","https://cs336.stanford.edu/"},
        new[]{"Stanford CS329Z · 智能体工程","https://cs329z.stanford.edu/"},
        new[]{"CMU · 计算机博士研究方向","https://www.cs.cmu.edu/education/phd/"},
        new[]{"arXiv · 学科分类","https://arxiv.org/category_taxonomy"},
        new[]{"arXiv · 研究公告订阅说明","https://info.arxiv.org/help/rss.html"},
        new[]{"Rowland · 检索练习与保持效果的元分析","https://pubmed.ncbi.nlm.nih.gov/25150680/"},
        new[]{"Cepeda 等 · 分散练习与复习间隔的元分析","https://pubmed.ncbi.nlm.nih.gov/16719566/"},
    };
}
}
