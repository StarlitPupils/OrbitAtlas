using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Orbit {
internal sealed class CatalogFilter {
    public string Query="",Area="",Stage="",Order="难度从低到高";
    public int Page;
    public bool PapersOnly;
    public CatalogFilter Copy(){return (CatalogFilter)MemberwiseClone();}
}
internal partial class MainWindow {
    CatalogFilter catalogView=new CatalogFilter();
    bool closed;
    Action refreshFeedLabel;
    DispatcherTimer feedTimer;
    void ResetCatalog(){catalogView=new CatalogFilter();}
    void InitializeFrontier(bool autoRefresh){
        foreach(var p in profiles.Where(item=>!item.M.Data.Custom)){
            p.FeedPath=Path.Combine(dataDir,p.M.Data.IsPhysics?"physics-frontier.xml":p.M.Data.IsMath?"mathematics-frontier.xml":"frontier.xml");
            p.Bulletin=Frontier.Load(p.FeedPath);
            if(p.Bulletin.Items.Count>0)SetFrontierModel(p);
        }
        feedTimer=new DispatcherTimer{Interval=TimeSpan.FromMinutes(15)};
        feedTimer.Tick+=async(s,e)=>await RefreshSubjects(false);
        if(autoRefresh)Loaded+=async(s,e)=>{feedTimer.Start();await RefreshSubjects(true);};
        Activated+=(s,e)=>Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(ApplyPendingFrontier));
        Closed+=(s,e)=>{closed=true;feedTimer.Stop();};
    }
    async Task RefreshSubjects(bool startup){
        foreach(var p in profiles.Where(item=>!item.M.Data.Custom).ToList()){
            if(startup&&DateTime.UtcNow-p.Bulletin.CheckedUtc<feedTimer.Interval)continue;
            await RefreshFrontier(p);
        }
    }
    static void SetFrontierModel(Profile p){
        p.Readings=Frontier.Topics(p.Bulletin,p.M).ToList();
        p.M=new Model(p.M.Data,p.Readings);
    }
    void SchedulePendingFrontier(){
        if(profiles.Any(p=>p.Pending!=null))Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(ApplyPendingFrontier));
    }
    void ApplyPendingFrontier(){
        if(closed||writing||OwnedWindows.OfType<Window>().Any(w=>w.IsVisible))return;
        bool redraw=false,reconnect=false;
        foreach(var p in profiles.Where(item=>item.Pending!=null)){
            var next=p.Pending;p.Pending=null;
            bool changed=!p.Bulletin.Items.Select(Fingerprint).SequenceEqual(next.Items.Select(Fingerprint));
            p.Bulletin=next;
            if(!changed)continue;
            SetFrontierModel(p);reconnect=true;
            if(subject==p&&(page=="路线图"||page=="知识点"||page=="能力评估"||page=="未学习"))redraw=true;
        }
        if(reconnect)RefreshSharing();
        if(redraw||reconnect&&page=="跨学科同步")Render();
        if(refreshFeedLabel!=null)refreshFeedLabel();
    }
    static string Fingerprint(Paper p){return p.Number+"|"+p.Version+"|"+p.Title+"|"+p.Category+"|"+p.DateUtc.Ticks;}
    async Task RefreshFrontier(Profile p){
        if(closed||p.Fetching||p.M.Data.Custom)return;
        p.Fetching=true;p.FeedProblem=null;if(subject==p&&refreshFeedLabel!=null)refreshFeedLabel();
        try{
            var next=await Frontier.Fetch(p.Bulletin,p.M.Data.Curriculum);
            if(closed)return;
            Frontier.Save(p.FeedPath,next);p.Pending=next;ApplyPendingFrontier();
        }catch(Exception ex){p.FeedProblem=ex.GetBaseException().Message;}
        finally{p.Fetching=false;if(!closed&&subject==p&&refreshFeedLabel!=null)refreshFeedLabel();}
    }
    void CatalogPage(){
        Heading("知识点","按专业维度、研修阶段和难度查看知识点，打开条目可核对先修和验证任务。",U.Wrap(U.Margin(U.Button("按方向学习",BrowseGroups),0,0,8,0),U.Button("添加知识点",NewTopic,true,"\uE710")));
        var f=catalogView;
        if(!M.Data.Custom){
            var all=Switch("全部知识点",!f.PapersOnly,()=>{f.PapersOnly=false;f.Page=0;Render();});
            var papers=Switch("前沿研读",f.PapersOnly,()=>{f.PapersOnly=true;f.Stage="";f.Order="最近公告优先";f.Page=0;Render();});
            var status=U.T("",12,U.Muted);
            var profile=subject;
            var sync=U.Flat("刷新前沿",async()=>await RefreshFrontier(profile),U.Aqua);
            refreshFeedLabel=()=>{
                var bulletin=profile.Bulletin;
                sync.IsEnabled=!profile.Fetching;
                string last=bulletin.CheckedUtc==default(DateTime)?"尚无同步记录":"上次检查 "+bulletin.CheckedUtc.ToLocalTime().ToString("MM-dd HH:mm");
                status.Text=(profile.Fetching?"正在检查 arXiv 公告…":profile.FeedProblem!=null?"同步失败，已保留本地目录":"arXiv 自动更新 · 每 15 分钟检查")+"    "+last;
                status.ToolTip=profile.FeedProblem??(bulletin.BulletinUtc==default(DateTime)?"首次联网后载入论文":"来源公告 "+bulletin.BulletinUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"));
            };refreshFeedLabel();
            body.Children.Add(U.Margin(U.Wrap(all,papers,U.Margin(sync,4,0,8,0),status),0,0,0,13));
        }
        var q=U.Input(f.Query);
        body.Children.Add(U.Margin(U.Search(q,"搜索知识点、分支、验证任务或论文编号"),0,0,0,7));
        var areas=new[]{"全部维度"}.Concat(M.Areas).ToArray();
        var stages=new[]{"全部阶段"}.Concat(Model.Stages).Concat(new[]{"研究选读","未分级"}).ToArray();
        var orders=new[]{"难度从低到高","难度从高到低","先修层级","最近公告优先"};
        var area=U.Select(areas,Array.IndexOf(areas,f.Area));var stage=U.Select(stages,Array.IndexOf(stages,f.Stage));
        var order=U.Select(orders,Array.IndexOf(orders,f.Order));
        var count=U.T("",12,U.Soft);var rows=U.Col();var filtered=new List<Topic>();
        body.Children.Add(U.Margin(U.Wrap(U.Margin(area,0,0,7,3),U.Margin(stage,0,0,7,3),U.Margin(order,0,0,7,3),
            U.Flat("导出当前清单",()=>Export("知识点清单",()=>Charts.Route(M,filtered,"知识点 · "+f.Order)),U.Aqua)),0,0,0,6));
        body.Children.Add(U.Margin(count,0,0,0,8));body.Children.Add(rows);
        Action draw=null;draw=()=>{
            var key=q.Text.Trim();f.Query=q.Text;f.Area=area.SelectedIndex==0?"":Choice(area);f.Stage=stage.SelectedIndex==0?"":Choice(stage);f.Order=Choice(order);
            var pool=M.Topics.Where(t=>(!f.PapersOnly||t.PaperId!=null)&&(f.Area.Length==0||t.Area==f.Area)&&
                (f.Stage.Length==0||t.StageName==f.Stage)&&(Match(t,key)||(t.PaperId??"").Contains(key)));
            IOrderedEnumerable<Topic> sorted;
            if(f.Order==orders[2]){var graph=M.Graph;sorted=pool.OrderBy(t=>graph.Depth[t.Id]);}
            else if(f.Order==orders[3])sorted=pool.OrderByDescending(t=>t.Announced,StringComparer.Ordinal).ThenByDescending(t=>t.PaperId,StringComparer.Ordinal);
            else sorted=pool.OrderBy(t=>f.Order==orders[1]?-t.Level:t.Level);
            filtered=sorted.ThenBy(t=>t.Area).ThenBy(t=>t.Branch).ThenBy(t=>t.Name).OrderByDescending(t=>ExactTopic(t,key)).ToList();
            f.Page=Math.Min(f.Page,Math.Max(0,(filtered.Count-1)/14));
            count.Text=filtered.Count+" 个知识点    ·    已学习 "+filtered.Count(M.Done)+"    ·    正在学习 "+filtered.Count(M.Active);
            rows.Children.Clear();
            foreach(var t in filtered.Skip(f.Page*14).Take(14))rows.Children.Add(TopicRow(t,null));
            if(filtered.Count==0)rows.Children.Add(Empty("\uE721",f.PapersOnly?"当前没有匹配的前沿研读":"当前没有匹配的知识点",
                f.PapersOnly?"可刷新 arXiv 公告或调整筛选条件。":"可调整关键词、维度或研修阶段。"));
            if(filtered.Count>14)rows.Children.Add(Pager(filtered.Count,f.Page,14,n=>{f.Page=n;draw();scroller.ScrollToTop();}));
        };
        Action filter=()=>{f.Page=0;draw();};
        q.TextChanged+=(s,e)=>filter();area.SelectionChanged+=(s,e)=>filter();stage.SelectionChanged+=(s,e)=>filter();order.SelectionChanged+=(s,e)=>filter();draw();
    }
}
}
