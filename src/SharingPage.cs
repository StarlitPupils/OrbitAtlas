using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Threading;
using System.Threading.Tasks;

namespace Orbit {
internal sealed class SharingFilter {
    public int Page, Mode, Destination;
    public string Search="", Expanded;
    public bool Folded;
    public SharingFilter Copy(){return (SharingFilter)MemberwiseClone();}
}
// One projection per render. Totals count distinct receiving topics, while
// the drill-down keeps every direction tied for the effective contribution.
internal sealed class SharingSummary {
    public const int Improved=6,Completed=7,Assessed=8;
    public readonly ComboBox Scope,Mode;
    public Action<int,int> Select;
    readonly HashSet<Connection> improved=new HashSet<Connection>(),completed=new HashSet<Connection>(),assessed=new HashSet<Connection>();
    public SharingSummary(IEnumerable<Profile> profiles,SharingFilter view,SubjectSharing sharing,bool paused){
        Scope=U.Select(new[]{"全部接收学科"}.Concat(profiles.Select(p=>p.DisplayName)),view.Destination);
        Mode=U.Select(new[]{"全部关联","有学习证据","可同步进度","仅辅助推荐","自定义关联","已停用方向","进度提升","同步完成","计入评估"},view.Mode);
        AutomationProperties.SetName(Scope,"接收学科");
        AutomationProperties.SetName(Mode,"关联筛选");
        if(paused)return;
        foreach(var c in sharing.Connections){
            if(c.Disabled||c.Kind==TransferKind.Foundation)continue;
            var dest=c.Destination;var t=c.Target;var credit=dest.Shared(t);
            bool newlyDone=c.Completed&&!dest.LocalDone(t);
            if(newlyDone)completed.Add(c);
            if(newlyDone||c.Coverage==credit.Progress&&c.Coverage>dest.LocalProgress(t))improved.Add(c);
            if(c.Evidence>0&&c.Evidence==credit.Evidence){
                var evidence=dest.EvidenceFor(t);
                if(evidence.Shared&&!evidence.Calibrated)assessed.Add(c);
            }
        }
    }
    public int Count(Model model,int mode){
        var records=mode==Improved?improved:mode==Completed?completed:assessed;
        return records.Where(c=>c.Destination==model).Select(c=>c.Target).Distinct().Count();
    }
    public bool Includes(Connection c,int mode){
        switch(mode){
            case 1:return c.Familiarity>0;
            case 2:return c.Kind!=TransferKind.Foundation;
            case 3:return c.Kind==TransferKind.Foundation;
            case 4:return c.Manual!=null;
            case 5:return c.Disabled;
            case Improved:return improved.Contains(c);
            case Completed:return completed.Contains(c);
            case Assessed:return assessed.Contains(c);
            default:return true;
        }
    }
}
internal partial class MainWindow {
    SharingSettings sharingSettings;
    SubjectSharing sharing;
    SharingFilter sharingView=new SharingFilter();
    string sharingError;
    string SharingPath {get{return Path.Combine(dataDir,"cross-subject.xml");}}
    void InitializeSharing(){
        try{sharingSettings=SharingSettings.Load(SharingPath);}
        catch(Exception ex){
            sharingError="无法读取 cross-subject.xml，已暂停同步并保留原文件。请检查本地数据目录和 .bak 备份后重启。"+ex.Message;
            sharingSettings=new SharingSettings{Paused=true};
        }
        RefreshSharing();
    }
    void RefreshSharing(){
        engineDirty=true;
        sharing=new SubjectSharing(profiles.ToDictionary(p=>p.Key,p=>p.M),sharingSettings);
    }
    async Task<bool> StoreSharingAsync(SharingSettings next,FormWindow editor=null){
        Action<string> report=text=>{if(editor!=null)editor.Fail(text);else Toast(text);};
        if(sharingError!=null){report(sharingError);return false;}
        string path=SharingPath;
        if(!await WriteLocalAsync(editor??(Window)this,()=>next.Save(path),report))return false;
        sharingSettings=next;RefreshSharing();return true;
    }
    Profile OwnerOf(Model m){return profiles.First(p=>p.M==m);}
    async void RemoveLink(SubjectLink link){
        var next=sharingSettings.Copy();next.Links.Remove(link);
        if(!await StoreSharingAsync(next))return;
        Render();Toast("已解除关联，学习记录保留在原学科。");
    }
    async void ToggleConnection(Connection connection){
        var next=sharingSettings.Copy();
        if(connection.Disabled)next.Disabled.RemoveAll(id=>id==connection.Rule);
        else next.Disabled.Add(connection.Rule);
        if(!await StoreSharingAsync(next))return;
        Render();Toast(connection.Disabled?"已启用此方向。":"已停用此方向，其他关联保持不变。");
    }
    string SharingReason(Topic t){
        var s=M.Shared(t);var parts=new List<string>();
        if(s.Progress>M.LocalProgress(t)||s.Completed&&!M.LocalDone(t))
            parts.Add("同步进度 "+Model.Percent(s.Progress));
        if(s.Foundation>0)parts.Add("跨学科基础 "+Model.Percent(s.Foundation));
        if(s.Goal!=null)parts.Add("有助于"+OwnerOf(s.Goal.Destination).DisplayName+"目标「"+s.Goal.Target.Name+"」");
        if(M.EvidenceFor(t).Shared&&!M.EvidenceFor(t).Calibrated)parts.Add("已采用跨学科证据");
        return string.Join("   ·   ",parts);
    }
    Button Visit(Model model,Topic topic,string label,Action close=null,UIElement content=null){
        var owner=OwnerOf(model);
        var b=U.FlatContent(label+"  ↗",()=>{
            if(close!=null)close();
            OpenSubject(owner,"路线图",topic);
        },content??U.T(label+"  ↗",12,U.Aqua));
        b.HorizontalAlignment=HorizontalAlignment.Left;
        return b;
    }
    static string LocalLabel(Model model,Topic topic){
        if(model.LocalDone(topic))return "已学";
        double progress=model.LocalProgress(topic);
        return progress>0?Model.Percent(progress):model.PracticesFor(topic).Any()?"有自测":"未学";
    }
    static string TransferText(Connection c){
        switch(c.Kind){
            case TransferKind.Foundation:return "基础熟悉度 "+Model.Percent(c.Familiarity)+"，仅用于推荐";
            case TransferKind.Overview:return "概览折算 "+Model.Percent(c.Coverage)+"，最多 50%";
            case TransferKind.Bundle:return "已学 "+c.Inputs.Count(c.Source.LocalDone)+" / "+c.Inputs.Length+" 项，平均进度 "+Model.Percent(c.Coverage);
            default:return "同一知识，来源进度 "+Model.Percent(c.Coverage);
        }
    }
    static void SourceRecords(Panel content,IEnumerable<Connection> incoming,int limit){
        var records=incoming.SelectMany(c=>c.Inputs.SelectMany(t=>c.Source.For(t).Where(e=>Model.LocalContribution(e,t)>0)))
            .Distinct().OrderByDescending(e=>e.Progress).ToList();
        foreach(var entry in records.Take(limit)){
            var last=entry.History.LastOrDefault();
            string amount=entry.Total>0?entry.Page+" / "+entry.Total+" "+entry.Unit:"已学";
            content.Children.Add(U.Margin(U.T("来源记录   "+U.Short(entry.Title,32)+"   ·   "+amount+
                (last==null?"":"   ·   "+last.LocalTime),12,U.Soft),0,3,0,5));
        }
        if(records.Count>limit)content.Children.Add(U.T("另有 "+(records.Count-limit)+" 条来源记录",11,U.Muted));
    }
    void AddSubjectDetails(Panel panel,Topic topic,Action close){
        if(sharingSettings.Paused)return;
        var s=M.Shared(topic);
        var incoming=sharing.Connections.Where(c=>!c.Disabled&&c.Destination==M&&c.Target==topic).ToList();
        if(incoming.Count==0&&s.Goal==null)return;
        var content=U.Col(U.T("跨学科同步",13,U.Ink,true));
        string reason=SharingReason(topic);
        if(reason.Length>0)content.Children.Add(U.Margin(U.T(reason,12,U.Mint),0,5,0,2));
        if(s.Goal!=null)content.Children.Add(Visit(s.Goal.Destination,s.Goal.Target,"查看关联目标",close));
        foreach(var c in incoming){
            content.Children.Add(U.Margin(U.T(OwnerOf(c.Source).DisplayName+"   ·   "+TransferText(c),12,U.Soft),0,7,0,3));
            foreach(var t in c.Inputs)
                content.Children.Add(Visit(c.Source,t,t.Name+"   ·   "+LocalLabel(c.Source,t),close));
        }
        SourceRecords(content,incoming,3);
        if(s.Evidence>0){
            string taken=M.EvidenceFor(topic).Calibrated?"同题校准优先":M.EvidenceFor(topic).Shared?"已用于本学科自测前的估分":"保留本学科更强或相等的阅读证据";
            content.Children.Add(U.T("跨学科证据 "+Model.Percent(s.Evidence)+"   ·   "+taken,12,U.Muted));
        }
        panel.Children.Add(U.Margin(U.Card(content,12,"#0C2134","#25495F"),0,12,0,5));
    }
    void SharingPage(){
        var host=U.Col();host.MaxWidth=1600;
        body.Children.Add(host);
        var projection=new SharingSummary(profiles,sharingView,sharing,sharingSettings.Paused);
        var overview=U.Col();host.Children.Add(overview);
        SharingOverview(overview,projection);
        foreach(var unavailable in sharing.Unavailable){
            var label=unavailable==null?"无效记录":unavailable.FromId+" → "+unavailable.ToId;
            host.Children.Add(U.End(U.T("无法应用的关联  ·  "+label,12,U.Gold),U.Flat("移除",()=>RemoveLink(unavailable),U.Gold)));
        }
        ConnectionList(host,projection);
    }
    void ConnectionList(Panel host,SharingSummary projection){
        var view=sharingView;
        var query=U.Input(view.Search);
        var scope=projection.Scope;var mode=projection.Mode;
        var ordered=sharing.Connections.OrderByDescending(c=>c.Familiarity>0)
            .ThenByDescending(c=>c.Manual!=null).ThenBy(c=>c.Kind).ToList();
        const int size=8;
        List<Connection> rows=ordered;
        HashSet<Topic> hits=null;
        var count=U.T("",12,U.Aqua,true);
        var title=U.Row(U.T("知识点关联",18,U.Ink,true),U.Margin(U.Card(count,5,"#123149","#123149",6),9,1,0,0));
        var search=U.Search(query,"搜索任一端的知识点");
        var clear=U.FlatContent("清空搜索",()=>{query.Clear();query.Focus();},U.Icon("\uE711",11,U.Soft));
        clear.HorizontalAlignment=HorizontalAlignment.Right;
        clear.Padding=new Thickness(7);clear.ToolTip="清空搜索";
        var searchBox=new Grid();searchBox.Children.Add(search);searchBox.Children.Add(clear);
        query.Padding=new Thickness(32,5,27,5);
        var resetText=U.Margin(U.T("重置",12,U.Aqua),5,0,0,0);
        var resetFilter=U.FlatContent("重置筛选",()=>projection.Select(0,0),U.Row(U.Icon("\uE72C",14,U.Aqua),resetText));
        resetFilter.ToolTip="清空搜索并重置筛选";
        resetFilter.Padding=new Thickness(7);resetFilter.Margin=new Thickness(4,0,0,0);
        var filters=U.End(U.Parts(searchBox,U.Parts(scope,mode,1.48,1,8),1,1.45,8),resetFilter);
        var toolbar=U.Parts(title,filters,1,2.9,12);
        toolbar.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        toolbar.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        toolbar.SizeChanged+=(s,e)=>{
            if(!e.WidthChanged)return;
            bool small=e.NewSize.Width<786;
            resetText.Visibility=e.NewSize.Width<915?Visibility.Collapsed:Visibility.Visible;
            Grid.SetRow(filters,small?1:0);Grid.SetColumn(filters,small?0:2);
            Grid.SetColumnSpan(filters,small?3:1);Grid.SetColumnSpan(title,small?3:1);
            filters.Margin=new Thickness(0,small?9:0,0,0);
            toolbar.ColumnDefinitions[0].Width=new GridLength(small?1:Math.Max(206,e.NewSize.Width-692),small?GridUnitType.Star:GridUnitType.Pixel);
        };
        host.Children.Add(U.Margin(toolbar,0,6,0,12));
        var cards=U.Col();var footer=U.Col();var pages=U.Row();
        var position=U.T("",12,U.Soft);
        Action showPage=null;
        Action<int> jump=n=>{
            view.Page=n;view.Expanded=null;showPage();
            double top=toolbar.TranslatePoint(new Point(0,0),body).Y+body.Margin.Top;
            if(scroller.VerticalOffset>top)scroller.ScrollToVerticalOffset(Math.Max(0,top-14));
        };
        var prev=U.Flat("← 上一页",()=>jump(view.Page-1),U.Aqua);
        var next=U.Flat("下一页 →",()=>jump(view.Page+1),U.Aqua);
        var controls=U.Row(prev,U.Margin(pages,7,0,7,0),next);
        footer.Children.Add(U.Margin(U.End(position,controls),15,9,12,9));
        host.Children.Add(U.Card(U.Col(LinkHeading(),cards,footer),0,"#0C1C30",U.Edge,10));
        showPage=()=>{
            int total=Math.Max(1,(rows.Count+size-1)/size);
            view.Page=Math.Max(0,Math.Min(view.Page,total-1));
            prev.IsEnabled=view.Page>0;next.IsEnabled=view.Page+1<total;
            footer.Visibility=total>1?Visibility.Visible:Visibility.Collapsed;
            position.Text="第 "+(view.Page*size+1)+" – "+Math.Min(rows.Count,(view.Page+1)*size)+" 组，共 "+rows.Count+" 组";
            pages.Children.Clear();
            int last=-1;
            for(int i=0;i<total;i++){
                if(i!=0&&i!=total-1&&Math.Abs(i-view.Page)>1)continue;
                if(i>last+1)pages.Children.Add(U.Margin(U.T("…",12,U.Muted),4,0,4,0));
                last=i;int pageIndex=i;
                bool chosen=i==view.Page;
                var button=U.FlatContent("第 "+(i+1)+" 页",()=>jump(pageIndex),U.Number((i+1).ToString(),13,chosen?U.Mint:U.Soft));
                button.MinWidth=28;button.Padding=new Thickness(5,4,5,4);
                if(chosen){button.Background=U.B("#133A4C");button.BorderBrush=U.B("#276377");}
                pages.Children.Add(U.Margin(button,1,0,1,0));
            }
            cards.Children.Clear();
            if(rows.Count==0){
                bool metric=view.Mode>=SharingSummary.Improved&&view.Search.Trim().Length==0;
                string reason=metric?(sharingSettings.Paused?"恢复同步后即可查看贡献。":"在来源学科记录学习进度后，符合条件的关联会出现在这里。"):
                    "试试其他知识点名称，或更改筛选条件。";
                var empty=U.Col(U.T(metric?"暂无符合条件的知识点":"没有匹配的关联",15,U.Ink,true),U.Margin(U.T(reason,13,U.Soft),0,6,0,12));
                var button=view.Mode==4&&sharingSettings.Links.Count==0&&sharingError==null?
                    U.Button("添加自定义关联",NewSubjectLink):U.Button("查看全部关联",()=>projection.Select(0,0));
                empty.Children.Add(button);
                foreach(FrameworkElement el in empty.Children)el.HorizontalAlignment=HorizontalAlignment.Center;
                cards.Children.Add(U.Margin(empty,16,27,16,27));
            }
            var refresh=new List<Action>();
            foreach(var row in rows.Skip(view.Page*size).Take(size)){
                if(cards.Children.Count>0)cards.Children.Add(U.Line());
                cards.Children.Add(ConnectionRow(row,hits,view,refresh));
            }
            if(total>1)cards.Children.Add(U.Line());
        };
        bool changing=false;
        DispatcherOperation pending=null;
        Action filter=()=>{
            if(pending!=null){pending.Abort();pending=null;}
            string key=view.Search.Trim();
            resetFilter.Visibility=key.Length>0||view.Destination!=0||view.Mode!=0?Visibility.Visible:Visibility.Collapsed;
            var destination=view.Destination==0?null:profiles[view.Destination-1].M;
            // A topic may occur in many connections. Match it only once per search.
            hits=key.Length==0?null:new HashSet<Topic>(profiles.SelectMany(p=>p.M.Topics).Where(t=>Match(t,key)));
            rows=ordered.Where(c=>(destination==null||c.Destination==destination)
                &&projection.Includes(c,view.Mode)
                &&(hits==null||hits.Contains(c.Target)||c.Inputs.Any(hits.Contains))).ToList();
            int unique=rows.Select(c=>c.Target).Distinct().Count();
            count.Text=(view.Mode>=SharingSummary.Improved&&unique!=rows.Count?unique+" 项 · ":"")+rows.Count+" 组";
            count.ToolTip="接收知识点 "+unique+" 项，共 "+rows.Count+" 组关联";
            showPage();
        };
        Action apply=()=>{
            view.Search=query.Text;view.Destination=scope.SelectedIndex;view.Mode=mode.SelectedIndex;
            view.Page=0;view.Expanded=null;
            clear.Visibility=query.Text.Length==0?Visibility.Collapsed:Visibility.Visible;
        };
        projection.Select=(index,choice)=>{
            bool release=index==view.Destination&&choice==view.Mode&&query.Text.Length==0;
            changing=true;
            try{
                query.Clear();scope.SelectedIndex=release?0:index;mode.SelectedIndex=release?0:choice;
            }finally{changing=false;}
            apply();filter();
        };
        clear.Visibility=query.Text.Length==0?Visibility.Collapsed:Visibility.Visible;
        query.TextChanged+=(s,e)=>{
            if(changing)return;
            apply();
            if(pending!=null)return;
            pending=Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>{
                pending=null;
                if(body.IsAncestorOf(cards))filter();
            }));
        };
        scope.SelectionChanged+=(s,e)=>{if(!changing){apply();filter();}};
        mode.SelectionChanged+=(s,e)=>{if(!changing){apply();filter();}};
        filter();
    }
    void NewSubjectLink(){
        var d=new FormWindow(this,"添加跨学科关联","选择两门不同学科中的知识点。可关联内置课程和自建知识点。",800,625,"保存关联");
        var names=profiles.Select(p=>p.DisplayName).ToList();
        int current=profiles.IndexOf(subject);
        var left=U.Select(names,current);var right=U.Select(names,current==0?1:0);
        var kind=U.Select(new[]{"辅助基础  ·  左侧帮助右侧","同一知识  ·  双向同步"});
        d.Fields.Children.Add(U.FieldBox("关联方式",kind));
        var tip=U.T("",12,U.Soft);
        Action describe=()=>tip.Text=kind.SelectedIndex==0?"基础只影响推荐。选择右侧为目标时，也会提高左侧及其先修的推荐优先级。":
            "两侧验证任务相当时才选择。完整学习任一侧会同步完成另一侧，并将折算后的证据用于能力评估。";
        kind.SelectionChanged+=(s,e)=>describe();describe();
        d.Fields.Children.Add(U.Margin(tip,0,6,0,12));
        ListBox a,b;
        d.Fields.Children.Add(U.Parts(LinkChoices(left,out a),LinkChoices(right,out b)));
        d.SubmitAsync=async ()=>{
            if(left.SelectedIndex==right.SelectedIndex)return d.Fail("请选择两门不同的学科。");
            var t=a.SelectedItem as Topic;var u=b.SelectedItem as Topic;
            if(t==null||u==null)return d.Fail("请在左右两侧各选择一个知识点。");
            var p=profiles[left.SelectedIndex];var q=profiles[right.SelectedIndex];
            if(sharing.Linked(p.M,t,q.M,u))return d.Fail("两项已有对应关系，请在跨学科同步页查看。");
            var next=sharingSettings.Copy();
            next.Links.Add(new SubjectLink{From=p.Key,To=q.Key,FromId=t.Id,ToId=u.Id,Equivalent=kind.SelectedIndex==1});
            return await StoreSharingAsync(next,d);
        };
        if(d.ShowDialog()==true){
            sharingView=new SharingFilter{Mode=4};Render();scroller.ScrollToTop();
            Toast(sharingSettings.Paused?"已保存关联，恢复同步后生效。":"已按新关联重新计算。");
        }
    }
    FrameworkElement LinkChoices(ComboBox subjectBox,out ListBox output){
        var query=U.Input();
        var choices=new TopicList(275,t=>U.Margin(U.Col(U.T(t.Name,13,U.Ink),U.T(t.Area+"  /  "+t.Branch,11,U.Soft)),6,6,6,6));
        output=choices;
        var empty=U.Margin(U.T("无匹配知识点，可先到学科内添加。",12,U.Soft),8,10,8,0);
        empty.VerticalAlignment=VerticalAlignment.Top;empty.IsHitTestVisible=false;
        var results=new Grid();results.Children.Add(choices);results.Children.Add(empty);
        Action filter=()=>{
            var model=profiles[subjectBox.SelectedIndex].M;
            string key=query.Text.Trim();
            choices.ItemsSource=model.Topics.Where(t=>t.PaperId==null&&Match(t,key)).ToList();
            empty.Visibility=choices.Items.Count==0?Visibility.Visible:Visibility.Collapsed;
        };
        query.TextChanged+=(s,e)=>filter();subjectBox.SelectionChanged+=(s,e)=>filter();filter();
        return U.Col(subjectBox,U.Margin(U.Search(query,"搜索知识点"),0,8,0,8),results);
    }
}
}
