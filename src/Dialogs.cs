using System;
using System.IO;
using System.Threading.Tasks;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;

namespace Orbit {
// Keep the items as topics. WPF asks for a visual only for the viewport
// and its small scroll buffer, including after the search results change.
internal sealed class TopicList:ListBox {
    readonly Func<Topic,FrameworkElement> build;
    public TopicList(double height,Func<Topic,FrameworkElement> build) {
        this.build=build;
        Height=height;Background=U.B(U.Field);Foreground=U.B(U.Ink);BorderThickness=new Thickness(0);
        HorizontalContentAlignment=HorizontalAlignment.Stretch;
        ScrollViewer.SetHorizontalScrollBarVisibility(this,ScrollBarVisibility.Disabled);
        ScrollViewer.SetCanContentScroll(this,true);
        VirtualizingPanel.SetIsVirtualizing(this,true);
        VirtualizingPanel.SetVirtualizationMode(this,VirtualizationMode.Recycling);
    }
    protected override void PrepareContainerForItemOverride(DependencyObject element,object item){
        base.PrepareContainerForItemOverride(element,item);
        ((ListBoxItem)element).Content=build((Topic)item);
    }
    protected override void ClearContainerForItemOverride(DependencyObject element,object item){
        element.ClearValue(ContentControl.ContentProperty);
        base.ClearContainerForItemOverride(element,item);
    }
}
internal class FormWindow:Window {
    public readonly StackPanel Fields=new StackPanel();
    readonly ScrollViewer scroll;
    public void ScrollTo(FrameworkElement field){
        scroll.ScrollToVerticalOffset(field.TranslatePoint(new Point(),Fields).Y-10);
    }
    public readonly StackPanel Extra=new StackPanel{Orientation=Orientation.Horizontal};
    public readonly TextBlock Error=U.T("",12,U.Gold);
    public readonly Button Accept;
    public Func<bool> Submit;
    public Func<Task<bool>> SubmitAsync;
    public async void Confirm(){
        if(!((UIElement)Content).IsEnabled)return;
        bool ok=SubmitAsync!=null?await SubmitAsync():Submit==null||Submit();
        if(ok)DialogResult=true;
    }
    public FormWindow(Window owner,string title,string caption,double width=650,double height=590,string ok="保存"){
        Owner=owner;Title=title+" · OrbitAtlas";U.SetWindow(this,width,height,Math.Min(430,width),Math.Min(350,height));WindowStartupLocation=WindowStartupLocation.CenterOwner;ShowInTaskbar=false;
        var layout=new DockPanel{Background=U.B(U.Bg)};var head=U.Col(U.T(title,22,U.Ink,true),U.Margin(U.T(caption,12,U.Soft),0,6,0,0));
        var header=U.Margin(head,23,16,23,12);DockPanel.SetDock(header,Dock.Top);layout.Children.Add(header);
        var cancel=U.Button("取消",()=>DialogResult=false);cancel.IsCancel=true;
        if(ok=="关闭")cancel.Visibility=Visibility.Collapsed;
        Accept=U.Button(ok,Confirm,true);
        var actions=U.Row(U.Margin(cancel,0,0,8,0),Accept);
        var foot=U.Col(U.Line(),U.Margin(Error,20,4,20,0),U.Margin(U.End(Extra,actions),20,6,20,12));
        DockPanel.SetDock(foot,Dock.Bottom);layout.Children.Add(foot);
        scroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=U.Margin(Fields,23,1,23,8)};
        layout.Children.Add(scroll);Content=layout;
    }
    public bool Fail(string text){Error.Text=text;return false;}
}
internal partial class MainWindow {
    static string Choice(ComboBox box){return Convert.ToString(box.SelectedItem);}
    static string Difficulty(int n){return n==0?"待评估":"L"+n+" · "+Model.Levels[n];}
    bool PickTopics(Window owner,string title,HashSet<string> current,bool reviewOnly=false,string onlyArea=null){
        var d=new FormWindow(owner,title,"可跨分支多选。搜索与切换维度会保留已勾选的项目。",700,630,"采用选择");
        var selected=new HashSet<string>(current);var q=U.Input();var area=U.Select(new[]{"全部维度"}.Concat(M.Areas));var count=U.T("",12,U.Mint);
        if(onlyArea!=null){area.SelectedItem=onlyArea;area.IsEnabled=false;}
        var selectedOnly=new CheckBox{Content="仅显示当前选择",IsChecked=reviewOnly,Margin=new Thickness(0,9,0,0)};
        var options=U.Col();var viewport=new ScrollViewer{Height=Math.Max(135,Math.Min(340,SystemParameters.WorkArea.Height-330)),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=options};
        d.Fields.Children.Add(U.Parts(U.Search(q,"搜索知识点、分支或验证任务"),area,2,1));d.Fields.Children.Add(selectedOnly);d.Fields.Children.Add(U.Margin(count,0,8,0,6));d.Fields.Children.Add(U.Card(viewport,7,U.Field));
        Action update=()=>{
            options.Children.Clear();string keyword=q.Text.Trim();
            var matches=M.Topics.Where(t=>(selectedOnly.IsChecked!=true||selected.Contains(t.Id))&&(area.SelectedIndex==0||t.Area==Choice(area))&&Match(t,keyword))
                .OrderByDescending(t=>ExactTopic(t,keyword)).ToList();
            Action status=()=>count.Text="已选 "+selected.Count+" 项    /    当前匹配 "+matches.Count+" 项";status();
            foreach(var t in matches){var item=t;
                var cb=new CheckBox{IsChecked=selected.Contains(t.Id),Content=U.Col(U.T(t.Name+(t.Scope==null?"":"  ·  整方向（完成后同步 "+t.Scope.Members.Length+" 项）"),13),U.T(t.Area+"  /  "+t.Branch+"    ·    "+Difficulty(t.Level),11,U.Muted)),ToolTip=string.IsNullOrWhiteSpace(t.Outcome)?null:t.Outcome,Margin=new Thickness(6,5,6,5)};
                cb.Checked+=(s,e)=>{selected.Add(item.Id);status();};cb.Unchecked+=(s,e)=>{selected.Remove(item.Id);status();};options.Children.Add(cb);}
            if(matches.Count==0)options.Children.Add(U.Margin(U.T("没有匹配的知识点。",13,U.Muted),8,12,0,12));};
        q.TextChanged+=(s,e)=>update();area.SelectionChanged+=(s,e)=>update();selectedOnly.Checked+=(s,e)=>update();selectedOnly.Unchecked+=(s,e)=>update();update();
        d.Submit=()=>{current.Clear();current.UnionWith(selected);return true;};return d.ShowDialog()==true;
    }
    static bool ExactTopic(Topic t,string key){
        return string.Equals(t.Name,key,StringComparison.OrdinalIgnoreCase)||t.Scope!=null&&t.Scope.Exact(key);
    }
    static bool MatchContent(Topic t,string key){
        return string.IsNullOrWhiteSpace(key)||(t.Name+" "+t.Branch+" "+t.Area+" "+t.Outcome+" "+t.Id).IndexOf(key,StringComparison.OrdinalIgnoreCase)>=0;
    }
    static bool Match(Topic t,string key){
        return MatchContent(t,key)||t.Scope!=null&&t.Scope.Matches(key)||t.Parents.Any(g=>g.Matches(key));
    }
    void EditEntry(int state,Entry existing=null,Topic preset=null,Textbook textbook=null,StudyGroup group=null){
        if(textbook!=null)existing=textbook.Record(M);
        if(existing!=null&&existing.IsReadingPlan){PickReadingPlan(existing:existing,start:state==1);return;}
        bool nested=existing!=null&&M.InPlan(existing);
        var original=existing??(textbook!=null?textbook.NewEntry(M,state):new Entry{State=state,Kind=preset==null?"书籍":"专题",Title=preset==null?"":preset.Name,Plan=preset==null?"":preset.Outcome,Total=preset==null?0:1});
        // Other branches use a saved list of selected IDs. A later curriculum
        // change cannot silently extend that record to a new paper or topic.
        if(group!=null&&existing==null){
            original=new Entry{State=state,Kind="专题",Title=group.Name,Total=1,
                Topics=group.Root==null?group.Members.Select(t=>t.Id).ToList():new List<string>{group.Root.Id}};
        }
        var learned=new HashSet<string>(original.ReadTopics);
        var selected=new HashSet<string>(original.Topics);if(preset!=null)selected.Add(preset.Id);
        var d=new FormWindow(this,existing==null?"添加学习记录":"编辑学习记录","学科  /  "+M.Data.Name,740,740);
        var name=U.Input(original.Title);var stateBox=U.Select(Model.States,state);var kinds=new[]{"书籍","课程","专题"};var kind=U.Select(kinds,Array.IndexOf(kinds,original.Kind));
        var cat=U.Input(original.ManualCategory?original.Category:"",56);var total=U.Input(original.Total>0?original.Total.ToString():"",9);var current=U.Input(original.Page.ToString(),9);
        var level=U.Select(new[]{"随知识点评估"}.Concat(Enumerable.Range(1,5).Select(Difficulty)),original.ManualLevel?original.Level:0);
        var summary=U.Memo(original.Note,55);var plan=U.Memo(original.Plan,55);
        var evidence=U.Select(Model.Evidence,original.Evidence);var proof=U.Memo(original.EvidenceNote,55);
        d.Fields.Children.Add(U.FieldBox("书名或内容名称",name));
        d.Fields.Children.Add(U.Parts(U.FieldBox("内容类型",kind),U.FieldBox("学习状态",stateBox)));
        var totalWrap=U.FieldBox("总页数",total);var pageWrap=U.FieldBox("当前页数",current);
        d.Fields.Children.Add(U.Parts(totalWrap,pageWrap));var pageHint=U.T("",12,U.Muted);d.Fields.Children.Add(U.Margin(pageHint,0,-4,0,13));
        Action updateUnits=()=>{
            string unit=kind.SelectedIndex==0?"页":kind.SelectedIndex==1?"节":"项";
            ((TextBlock)totalWrap.Children[0]).Text="总量（"+unit+"）"+(stateBox.SelectedIndex==1?"":" · 可稍后填写");
            ((TextBlock)pageWrap.Children[0]).Text="当前进度（"+unit+"）";current.IsEnabled=stateBox.SelectedIndex!=0;
            int n,at=0;
            bool valid=int.TryParse(total.Text,out n)&&n>0&&int.TryParse(current.Text,out at)&&at>=0&&at<=n;
            string fraction=valid?"当前 "+Model.Percent((double)at/n)+"。":"";
            pageHint.Text=stateBox.SelectedIndex==1?fraction+"达到总量后自动归档，保存时记录日期和时间。":stateBox.SelectedIndex==2?fraction+"可以归档已学章节，填写实际页数。当前页留空表示读完。":"未学习记录的当前进度为零。";
            if(valid&&existing!=null&&kind.SelectedIndex==0&&stateBox.SelectedIndex!=0&&existing.Total==n){
                var estimate=ReadingEstimate.For(existing,DateTime.UtcNow,at);
                if(estimate!=null)pageHint.Text+="\n"+estimate.Summary;
            }
        };
        if(state==2&&(existing==null||group!=null||original.IsTextbook&&original.Total==0))current.Clear();
        kind.SelectionChanged+=(s,e)=>updateUnits();stateBox.SelectionChanged+=(s,e)=>{updateUnits();};
        if(original.IsTextbook)stateBox.SelectionChanged+=(s,e)=>{
            if(stateBox.SelectedIndex==2&&current.Text=="0")current.Clear();
            if(stateBox.SelectedIndex==1&&current.Text.Length==0)current.Text="0";
        };
        current.TextChanged+=(s,e)=>updateUnits();total.TextChanged+=(s,e)=>updateUnits();updateUnits();
        if(original.IsTextbook){
            kind.IsEnabled=false;name.IsReadOnly=true;
            var source=ReadingList.Find(original.TextbookId);
            if(source!=null)d.Fields.Children.Insert(1,U.Margin(U.T(source.Authors+"    ·    "+(source.Source??source.Subject),12,U.Aqua),0,-5,0,12));
        }
        var topicLine=U.T("",12,U.Soft);var levelHint=U.T("",12,U.Muted);var scopeHint=U.T("",12,U.Gold);
        var suggestions=BookAdvisor.Suggest(M,name.Text);Button recommend=null;
        Func<List<Topic>> gradingTopics=()=>selected.Count>0?M.Topics.Where(t=>selected.Contains(t.Id)).ToList():suggestions;
        var sourceBook=ReadingList.Find(original.TextbookId);
        var linkedDirection=sourceBook==null?null:M.Groups.FirstOrDefault(g=>g.Root!=null&&sourceBook.TopicIds.Contains(g.Root.Id));
        if(nested&&linkedDirection!=null&&!selected.Contains(linkedDirection.Root.Id))linkedDirection=null;
        Button scopeSwitch=null;
        Action refreshTopics=()=>{};
        Action tags=()=>{
            refreshTopics();
            topicLine.Text=selected.Count==0?"尚未关联知识点":U.Short(U.Join(M.Topics.Where(t=>selected.Contains(t.Id)).Select(t=>t.Name)),135);
            var track=M.Groups.FirstOrDefault(g=>g.Root!=null&&selected.Contains(g.Root.Id));
            scopeHint.Text=track!=null?DirectionNotice(track):"";
            if(scopeSwitch!=null){
                bool whole=selected.Contains(linkedDirection.Root.Id);
                string caption=whole?"仅记录单项":"包含整方向";
                scopeSwitch.Content=U.T(caption,12,U.Aqua,true);
                System.Windows.Automation.AutomationProperties.SetName(scopeSwitch,caption);
                if(!whole)scopeHint.Text="仅同步已选的具体知识点。读完整本也不会完成整方向。";
            }
            scopeHint.Visibility=track!=null||scopeSwitch!=null?Visibility.Visible:Visibility.Collapsed;
            var grading=gradingTopics();int suggested=grading.Select(t=>t.Level).DefaultIfEmpty(0).Max();
            levelHint.Text=suggested==0?"关联知识点或手动选择难度即可分类。":
                (selected.Count>0?"按关联知识点":"按名称初评")+"  ·  "+BookAdvisor.Category(grading)+"  /  "+Difficulty(suggested)+(selected.Count==0?"。核对并关联后计入能力图。":"。难度取所含知识点的最高等级。");
            if(recommend!=null)recommend.Visibility=!original.IsTextbook&&suggestions.Count>0?Visibility.Visible:Visibility.Collapsed;};
        var choose=U.Button("选择知识点",()=>{
            var previous=selected.ToList();
            if(!PickTopics(d,"关联知识点",selected))return;
            foreach(var track in M.Groups.Where(g=>g.Root!=null&&selected.Contains(g.Root.Id))){
                if(previous.Contains(track.Root.Id)&&track.Members.Any(t=>previous.Contains(t.Id)&&!selected.Contains(t.Id))){
                    selected.Remove(track.Root.Id);
                }
            }
            tags();
        },false,"\uE71D");
        recommend=U.Flat("核对名称建议",()=>{var proposed=new HashSet<string>(selected.Concat(suggestions.Select(t=>t.Id)));
            if(PickTopics(d,"核对内容实际覆盖的知识点",proposed,true)){selected.Clear();selected.UnionWith(proposed);tags();}},U.Aqua);
        name.TextChanged+=(s,e)=>{suggestions=BookAdvisor.Suggest(M,name.Text);tags();};
        d.Fields.Children.Add(U.FieldBox("关联知识点",U.Card(U.End(topicLine,U.Margin(U.Wrap(recommend,choose),10,0,0,0)),11,U.Field)));
        if(linkedDirection!=null){
            scopeSwitch=U.FlatContent("方向同步范围",()=>{
                string root=linkedDirection.Root.Id;
                if(!selected.Remove(root))selected.Add(root);
                tags();
            },null);
            d.Fields.Children.Add(U.Margin(U.End(scopeHint,U.Margin(scopeSwitch,8,0,0,0)),0,-3,0,12));
        }else d.Fields.Children.Add(U.Margin(scopeHint,0,-3,0,12));
        var pages=new ReadingProgress(M,d.Fields,original,current,total,()=>stateBox.SelectedIndex,
            ()=>M.Topics.Where(t=>selected.Contains(t.Id)).Select(t=>t.Id),()=>kind.SelectedIndex==0,existing!=null);
        refreshTopics=pages.Refresh;
        if(nested)kind.IsEnabled=false;
        kind.SelectionChanged+=(s,e)=>pages.Refresh();stateBox.SelectionChanged+=(s,e)=>pages.Refresh();
        if(original.IsTextbook&&original.Kind!="书籍"){
            refreshTopics=AddChecklist(d.Fields,selected,learned,()=>stateBox.SelectedIndex,()=>{
                int n=0,at;
                if(stateBox.SelectedIndex==0)return false;
                if(stateBox.SelectedIndex==2&&string.IsNullOrWhiteSpace(current.Text))return true;
                if(!string.IsNullOrWhiteSpace(total.Text)&&!int.TryParse(total.Text,out n))return false;
                return (n>0||stateBox.SelectedIndex==2)&&int.TryParse(current.Text,out at)&&at==n;
            });
            current.TextChanged+=(s,e)=>refreshTopics();total.TextChanged+=(s,e)=>refreshTopics();
            stateBox.SelectionChanged+=(s,e)=>refreshTopics();
        }
        d.Fields.Children.Add(U.Parts(U.FieldBox("自定义分类（留空按知识维度归类）",cat),U.FieldBox("难度",level)));
        d.Fields.Children.Add(U.Margin(levelHint,0,-4,0,13));tags();
        d.Fields.Children.Add(U.FieldBox("学习计划",plan));d.Fields.Children.Add(U.FieldBox("内容总结",summary));
        d.Fields.Children.Add(U.FieldBox("掌握证据",evidence));var proofBox=U.FieldBox("验证记录（题目、解题结果或项目产物）",proof);d.Fields.Children.Add(proofBox);
        Action proofState=()=>{proofBox.Visibility=evidence.SelectedIndex>0?Visibility.Visible:Visibility.Collapsed;};
        evidence.SelectionChanged+=(s,e)=>proofState();proofState();
        if(existing!=null)d.Extra.Children.Add(U.Flat("删除这条记录",async ()=>{
            if(MessageBox.Show(d,"删除《"+existing.Title+"》及其进度记录？"+(nested?"同时从所有书单移除，空书单会解散。":""),"删除记录",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes){
                if(await CommitAsync(lib=>Model.RemoveEntry(lib,existing),"记录已删除",d))d.DialogResult=false;}
        },U.Gold));
        d.SubmitAsync=async ()=>{
            if(name.Text.Trim().Length==0)return d.Fail("请填写书名或内容名称。");
            int n=0,at=0,st=stateBox.SelectedIndex;
            if(total.Text.Trim().Length>0&&(!int.TryParse(total.Text,out n)||n<0))return d.Fail("总量应为非负整数。");
            if(st==1&&(n<1||!int.TryParse(current.Text,out at)||at<0||at>n))return d.Fail("请填写正整数总量，当前进度应在 0 与总量之间。");
            if(st==2){
                if(string.IsNullOrWhiteSpace(current.Text))at=n;
                else if(!int.TryParse(current.Text,out at)||at<0||at>n)return d.Fail("请填写总量，当前进度应在 0 与总量之间。");
            }
            if(st==1&&at==n)st=2;
            if(evidence.SelectedIndex>0&&proof.Text.Trim().Length==0)return d.Fail("请补充与所选证据对应的验证记录。");
            var ids=M.Topics.Where(t=>selected.Contains(t.Id)).Select(t=>t.Id).ToList();
            var saved=new Entry{Id=original.Id,Title=name.Text.Trim(),State=st,Kind=Choice(kind),Total=n,Page=st==0?0:at,
                Topics=ids,Category=cat.Text.Trim(),ManualCategory=cat.Text.Trim().Length>0,ManualLevel=level.SelectedIndex>0,Level=level.SelectedIndex==0?gradingTopics().Select(t=>t.Level).DefaultIfEmpty(0).Max():level.SelectedIndex,
                Evidence=evidence.SelectedIndex,EvidenceNote=proof.Text.Trim(),Note=summary.Text.Trim(),Plan=plan.Text.Trim()};
            if(original.IsTextbook){
                if(ids.Count==0)return d.Fail("请确认教材覆盖范围，至少选择一个本学科的知识点。");
                saved.TextbookId=original.TextbookId;
                if(st!=0)saved.ReadTopics=ids.Where(learned.Contains).ToList();
            }
            if(nested&&ids.Any(id=>M.Index[id].Scope!=null&&!original.Topics.Contains(id)))
                return d.Fail("书单中的书请关联具体子知识点，在「管理书单」中设置整方向同步。");
            if(nested&&n<1)return d.Fail("书单中的书籍需要填写总页数。");
            if(nested&&ids.Count==0)return d.Fail("请至少关联一个本书覆盖的知识点。");
            if(saved.Kind=="书籍"&&ids.Count>0&&!pages.Apply(d,saved))return false;
            if(saved.Category.Length==0)saved.Category=BookAdvisor.Category(gradingTopics());
            saved.RecordChange(existing);
            return await CommitAsync(lib=>{int index=lib.Entries.FindIndex(b=>b.Id==saved.Id);if(index<0)lib.Entries.Add(saved);else lib.Entries[index]=saved;},"已保存至「"+Model.States[saved.State]+"」",d);
        };d.Loaded+=(s,e)=>name.Focus();d.ShowDialog();
    }
    void ProgressDialog(Entry e){
        if(e.Total<=0){EditEntry(e.State,e);return;}
        bool tracked=e.Kind=="书籍"&&e.Topics.Count>0;
        var d=new FormWindow(this,"更新进度",e.Title,tracked?675:e.IsTextbook?575:470,tracked?740:e.IsTextbook?655:e.Kind=="书籍"?410:360,"保存进度");
        var field=U.Input(e.Page.ToString(),9);d.Fields.Children.Add(U.FieldBox("当前"+e.Unit+"数  /  总共 "+e.Total+" "+e.Unit,field));
        var preview=U.T("",14,U.Mint,true);d.Fields.Children.Add(preview);
        var forecast=U.T("",13,U.Aqua);d.Fields.Children.Add(U.Margin(forecast,0,6,0,0));
        Action refresh=()=>{
            int v;
            bool valid=int.TryParse(field.Text,out v)&&v>=0&&v<=e.Total;
            preview.Text=valid?"完成 "+Model.Percent((double)v/e.Total)+(v==e.Total?"  ·  将归入已学习":""):"请输入有效进度";
            var estimate=valid?ReadingEstimate.For(e,DateTime.UtcNow,v):null;
            forecast.Visibility=estimate==null?Visibility.Collapsed:Visibility.Visible;
            forecast.Text=estimate==null?"":estimate.Summary;
        };
        field.TextChanged+=(s,a)=>refresh();refresh();
        var learned=new HashSet<string>(e.ReadTopics);
        ReadingProgress checks=null;
        if(tracked)checks=new ReadingProgress(M,d.Fields,e,field,null,()=>1,()=>e.Topics,()=>true,true);
        else if(e.IsTextbook){
            var refreshTopics=AddChecklist(d.Fields,e.Topics,learned,()=>1,()=>{int v;return int.TryParse(field.Text,out v)&&v==e.Total;});
            field.TextChanged+=(s,a)=>refreshTopics();
        }
        d.SubmitAsync=async ()=>{int at;if(!int.TryParse(field.Text,out at)||at<0||at>e.Total)return d.Fail("当前进度应为 0 到 "+e.Total+" 的整数。");
            var copy=e.WithProgress(at,tracked?null:learned);
            if(tracked){
                if(!checks.Apply(d,copy))return false;
                // Standalone custom records may archive just the chapters studied.
                // A volume in a plan must reopen when its page is corrected.
                if(copy.Schedule!=null||M.InPlan(e))
                    copy.State=at==e.Total||(!e.IsTextbook&&e.State==2&&!M.InPlan(e))?2:1;
                copy.RecordChange(e);
            }
            return await CommitAsync(lib=>lib.Entries[lib.Entries.FindIndex(x=>x.Id==e.Id)]=copy,at==e.Total?"已完成，记录已归入已学习。":"已保存阅读进度",d);};
        d.Loaded+=(s,a)=>{field.Focus();field.SelectAll();};field.KeyDown+=(s,a)=>{if(a.Key==Key.Enter){a.Handled=true;d.Confirm();}};d.ShowDialog();
    }
    void ProgressHistory(Entry entry){
        var d=new FormWindow(this,"页数更新记录",entry.Title+"  ·  本机当地时间",550,490,"关闭");
        var estimate=ReadingEstimate.For(entry,DateTime.UtcNow);
        if(estimate!=null&&estimate.Hours!=0){
            var info=U.Col(U.T(estimate.Summary,14,U.Aqua,true));
            if(estimate.PagesRead>0)info.Children.Add(U.Margin(U.T(estimate.Basis,13,U.Soft),0,6,0,0));
            info.Children.Add(U.Margin(U.T(ReadingEstimate.Method,12,U.Muted),0,6,0,0));
            d.Fields.Children.Add(U.Margin(U.Card(info,13,"#0D283B","#245469"),0,0,0,12));
        }
        if(entry.History.Count==0)d.Fields.Children.Add(U.T("尚无带时间的更新记录。下次修改页数时将自动记录。",13,U.Soft));
        foreach(var log in entry.History.AsEnumerable().Reverse()){
            string value=log.Total>0?log.Page+" / "+log.Total+" "+log.Unit+"    ·    "+Model.Percent((double)log.Page/log.Total):"未登记总量";
            if(log.ReadCount.HasValue)value+="   ·   教材已学 "+log.ReadCount.Value+" 项";
            d.Fields.Children.Add(U.Margin(U.Card(U.Col(U.T(log.LocalTime,14,U.Aqua,true),U.Margin(U.T(Model.States[log.State]+"    ·    "+value),0,5,0,0)),11),0,0,0,8));
        }
        d.ShowDialog();
    }
    void NewTopic(){
        var d=new FormWindow(this,"添加知识点","新知识点将进入知识树、推荐路线与所属维度的能力评估。",650,650);
        var name=U.Input();var area=U.Select(M.Areas,Array.IndexOf(M.Areas,selectedArea));var branch=U.Input("",40);
        var stage=U.Select(new[]{"未分级"}.Concat(Model.Stages));var level=U.Select(Enumerable.Range(1,5).Select(Difficulty));var task=U.Memo();var needs=new HashSet<string>();var chosen=U.T("可直接开始",12,U.Soft);
        d.Fields.Children.Add(U.FieldBox("知识点名称",name));d.Fields.Children.Add(U.Parts(U.FieldBox("能力维度",area),U.FieldBox("难度",level)));
        var branchChoices=U.Select(new[]{"新分支"}.Concat(M.Topics.Where(t=>t.Area==Choice(area)).Select(t=>t.Branch).Distinct()));
        Action chooseBranch=()=>{if(branchChoices.SelectedIndex>0)branch.Text=Choice(branchChoices);branch.IsEnabled=branchChoices.SelectedIndex==0;};
        branchChoices.SelectionChanged+=(s,e)=>chooseBranch();area.SelectionChanged+=(s,e)=>{
            branchChoices.Items.Clear();branchChoices.Items.Add("新分支");foreach(var b in M.Topics.Where(t=>t.Area==Choice(area)).Select(t=>t.Branch).Distinct())branchChoices.Items.Add(b);branchChoices.SelectedIndex=0;branch.Clear();};
        d.Fields.Children.Add(U.FieldBox("研修阶段",stage));
        d.Fields.Children.Add(U.Parts(U.FieldBox("选择分支",branchChoices),U.FieldBox("分支名称",branch)));
        d.Fields.Children.Add(U.Margin(U.T("分支超过 8 个时，能力图会自动分组。用「方向 / 分支」命名可指定同组分支。",12,U.Muted),0,3,0,4));
        d.Fields.Children.Add(U.FieldBox("先修知识点",U.Card(U.End(chosen,U.Button("选择先修",()=>{if(PickTopics(d,"选择先修知识点",needs))chosen.Text=needs.Count==0?"可直接开始":U.Join(needs.Select(id=>M.Index[id].Name));})),10,U.Field)));
        var helpful=new HashSet<string>();var useful=U.T("未指定",12,U.Soft);
        d.Fields.Children.Add(U.FieldBox("辅助知识（有助于学习）",U.Card(U.End(useful,U.Button("选择辅助知识",()=>{
            if(PickTopics(d,"选择辅助知识",helpful))useful.Text=helpful.Count==0?"未指定":U.Join(helpful.Select(id=>M.Index[id].Name));})),10,U.Field)));
        d.Fields.Children.Add(U.FieldBox("验证任务",task));
        d.SubmitAsync=async ()=>{if(name.Text.Trim()==""||branch.Text.Trim()==""||task.Text.Trim()=="")return d.Fail("请填写知识点名称、分支名称和可检验的任务。");
            if(M.Topics.Any(t=>t.Area==Choice(area)&&t.Branch==branch.Text.Trim()&&t.Name==name.Text.Trim()))return d.Fail("这个分支已包含同名知识点。");
            var tnew=new Topic{Id="u"+Guid.NewGuid().ToString("N"),Name=name.Text.Trim(),Area=Choice(area),Branch=branch.Text.Trim(),Stage=Choice(stage),Level=level.SelectedIndex+1,Outcome=task.Text.Trim(),Needs=M.Topics.Where(t=>needs.Contains(t.Id)).Select(t=>t.Id).ToList()};
            tnew.Helpful=helpful.Except(needs).ToList();
            if(!await CommitAsync(lib=>lib.Extra.Add(tnew),"知识点已纳入目录与能力评估",d))return false;
            FocusTopic(tnew);return true;};d.ShowDialog();
    }
    void CreateProfile(){
        var d=new FormWindow(this,"创建自定义学科","为这门学科设置 3 至 8 个能力维度，每一项会成为雷达图的一个轴。",560,450,"创建并打开");
        var name=U.Input("",45);var dims=U.Memo("理论基础，研究方法，实验实践，综合应用",65);
        d.Fields.Children.Add(U.FieldBox("学科名称",name));d.Fields.Children.Add(U.FieldBox("能力维度（用逗号或换行分隔）",dims));
        d.SubmitAsync=async ()=>{string title=name.Text.Trim();var a=dims.Text.Split(new[]{',','，','、','\r','\n'},StringSplitOptions.RemoveEmptyEntries).Select(s=>s.Trim()).Where(s=>s!="").Distinct().ToList();
            if(title==""||profiles.Any(p=>p.M.Data.Name==title))return d.Fail("请填写一个尚未使用的学科名称。");
            if(a.Count<3||a.Count>Model.MaxAbilityAxes||a.Any(s=>s.Length>12))return d.Fail("请设置 3 至 8 个不同维度，每个名称最多 12 个字符。");
            var lib=new Library{Name=title,Custom=true,Dimensions=a};var pnew=new Profile{M=new Model(lib),Path=Path.Combine(dataDir,"subject-"+Guid.NewGuid().ToString("N")+".xml")};
            if(!await WriteLocalAsync(d,()=>Repository.Save(lib,pnew.Path),text=>d.Fail(text)))return false;
            profiles.Add(pnew);RefreshSharing();OpenSubject(pnew,"路线图");return true;};d.ShowDialog();
    }
    void CalibrationHistory(){
        var d=new FormWindow(this,"旧版同题校准","当前参照为 "+Orbit.Measure.Standard+"。以下历史记录不计入当前评分。",670,540,"关闭");
        foreach(var record in M.Data.Measures.Where(v=>!v.Current)){
            var title=U.T(record.Area+"    ·    "+record.Benchmark,15,U.Ink,true);
            var result=U.T("我的成绩 "+record.Own+"    ·    参照成绩 "+record.Reference+"    ·    覆盖 "+record.Topics.Count+" 项",12,U.Aqua);
            var names=record.Topics.Select(id=>M.Index.ContainsKey(id)?M.Index[id].Name:id);
            d.Fields.Children.Add(U.Margin(U.Card(U.Col(title,U.Margin(result,0,6,0,5),U.T(record.Test,12,U.Soft),
                U.Margin(U.T(U.Join(names),12,U.Muted),0,7,0,0)),13),0,0,0,10));
        }
        d.ShowDialog();
    }
    void Calibrate(string area){
        var old=M.Data.CurrentMeasure(area);
        var d=new FormWindow(this,"同题校准",area+"  /  "+Orbit.Measure.Standard,625,590);
        d.Fields.Children.Add(U.Margin(U.T("使用相同题目、工具、时间预算和评分规则，分别记录你与 "+Orbit.Measure.Standard+" 的百分制成绩，并勾选题集实际考查的知识点。",13,U.Soft),0,0,0,15));
        var members=M.Topics.Where(t=>t.Area==area).Select(t=>t.Id).ToList();
        var scope=old==null?new HashSet<string>():new HashSet<string>(old.Topics);
        var scopeText=U.T("",12,U.Soft);Action showScope=()=>scopeText.Text="已选 "+scope.Count+" / "+members.Count+" 项";showScope();
        d.Fields.Children.Add(U.FieldBox("本次题集的覆盖范围",U.Card(U.End(scopeText,U.Wrap(
            U.Flat("选择知识点",()=>{if(PickTopics(d,"选择题集实际考查的知识点",scope,false,area))showScope();},U.Aqua),
            U.Flat("覆盖整个维度",()=>{scope.UnionWith(members);showScope();},U.Aqua))),10,U.Field)));
        var prior=M.Data.Measures.LastOrDefault(v=>v.Area==area&&!v.Current);
        if(prior!=null&&old==null){
            var priorHint=U.T("已保留 "+prior.Benchmark+" 的历史成绩。可沿用考查范围，请按新参照重新填写成绩。",12,U.Soft);
            var reuse=U.Flat("沿用旧题集范围",()=>{scope.Clear();scope.UnionWith(prior.Topics.Intersect(members));showScope();},U.Aqua);
            d.Fields.Children.Add(U.Margin(U.End(priorHint,reuse),0,0,0,12));
        }
        var test=U.Memo(old==null?"":old.Test);var own=U.Input(old==null?"":old.Own.ToString());var reference=U.Input(old==null?"":old.Reference.ToString());
        d.Fields.Children.Add(U.FieldBox("题集、测评日期与条件",test));d.Fields.Children.Add(U.Parts(U.FieldBox("我的原始成绩",own),U.FieldBox(Orbit.Measure.Standard+" 原始成绩",reference)));
        d.Fields.Children.Add(U.T("题集范围内按 min(1, 我的成绩 ÷ "+Orbit.Measure.Standard+" 成绩) 折算。其余知识点按学习记录与自测估算。汇总时按难度与必要先修结构加权，取 1.6 次幂，已得部分乘 "+Model.ScoreFactor+" 后与剩余部分归一化到百分制。",12,U.Muted));
        if(old!=null)d.Extra.Children.Add(U.Flat("恢复记录估分",async ()=>{if(await CommitAsync(lib=>lib.SetCalibration(area,null),"已恢复记录估分",d))d.DialogResult=true;},U.Gold));
        d.SubmitAsync=async ()=>{double x,y;if(scope.Count==0)return d.Fail("请选出题集考查的知识点。空维度可先在路线图添加知识点。");
            if(test.Text.Trim()==""||!double.TryParse(own.Text,out x)||!double.TryParse(reference.Text,out y)||!(x>=0&&x<=100&&y>0&&y<=100))return d.Fail("请填写题集条件及有效百分制成绩，Astra 成绩须大于零。");
            return await CommitAsync(lib=>lib.SetCalibration(area,new Measure{Test=test.Text.Trim(),Own=x,Reference=y,Topics=members.Where(scope.Contains).ToList()}),"已将 "+scope.Count+" 项知识点纳入同题校准",d);};d.ShowDialog();
    }
    void Sources(){
        var d=new FormWindow(this,"资料来源与评分口径","内置知识目录  ·  2026 年 12 月版",720,690,"关闭");
        Action<string,string> link=(title,url)=>{var b=U.Flat(title+"   ↗",()=>OpenPath(url),U.Aqua);b.HorizontalAlignment=HorizontalAlignment.Left;d.Fields.Children.Add(b);};
        foreach(var profile in profiles.Where(p=>!p.M.Data.Custom&&(page=="模板库"||page=="跨学科同步"||p==subject))){
            d.Fields.Children.Add(U.T(profile.DisplayName,17,U.Ink,true));
            if(profile.M.Data.IsPhysics){
                d.Fields.Children.Add(U.Margin(U.T("物理学围绕力学、电磁、量子与热统核心课程，扩展到凝聚态、粒子、天体、实验和计算。验证任务包括推导、数量级检查、测量与数据复现。阶段是研修建议，博士后研究侧重独立验证。",13,U.Soft),0,6,0,10));
                link("MIT · 物理学专业本科课程","https://physics.mit.edu/academic-programs/undergrads/major/");
                link("MIT · 物理学博士培养与研究方向","https://physics.mit.edu/academic-programs/graduate-students/doctoral-guidelines/");
                link("AAPT · 本科物理实验课程建议","https://www.aapt.org/Resources/upload/LabGuidlinesDocument_EBendorsed_nov10.pdf");
            }else if(profile.M.Data.IsMath){
                d.Fields.Children.Add(U.Margin(U.T("参考 MSC2020 的学科分类、MIT 数学专业课程与博士资格考试范围，按八个维度组织证明、计算和建模任务。分支、先修关系和研修阶段由 OrbitAtlas 编排，不代表院校的学位要求。",13,U.Soft),0,6,0,10));
                link("MSC2020 · 数学主题分类","https://msc2020.org/");
                link("MIT · 数学本科课程","https://math.mit.edu/academics/undergrad/major/course18/index.html");
                link("MIT · 数学博士资格考试","https://math.mit.edu/academics/grad/phd/timeline/quals.html");
            }else{
                d.Fields.Children.Add(U.Margin(U.T("以 CC2020 的计算机工程、计算机科学、网络安全、信息系统、信息技术、软件工程、数据科学七个学科为范围，结合 CS2023 的 17 个知识领域组织主干。每个知识点有一个主维度，可通过先修关系跨维度连接。",13,U.Soft),0,6,0,10));
                link("ACM / IEEE · Computing Curricula 2020","https://www.acm.org/binaries/content/assets/education/curricula-recommendations/cc2020.pdf");
                link("ACM / IEEE-CS / AAAI · CS2023 知识领域","https://csed.acm.org/knowledge-areas/");
                link("AAAI · 人工智能研究主题分类","https://aaai.org/conference/aaai/aaai-27/areas-and-topics/");
                link("Stanford CS336 · 语言模型训练与推理","https://cs336.stanford.edu/");
                link("Stanford CS329Z · 智能体工程","https://cs329z.stanford.edu/");
                link("CMU · 计算机博士研究方向","https://www.cs.cmu.edu/education/phd/");
            }
            d.Fields.Children.Add(CoveragePanel(d,profile));
        }
        if(page!="模板库"&&M.Data.Custom){
            d.Fields.Children.Add(U.T("此学科的维度、知识点与学习任务来自你的本地自定义目录。",13,U.Soft));
        }else{
            link("arXiv · 学科分类","https://arxiv.org/category_taxonomy");
            link("arXiv · 研究公告订阅说明","https://info.arxiv.org/help/rss.html");
            d.Fields.Children.Add(U.Margin(U.T("内置目录按本科、硕士、博士和博士后研究实践组织。阶段为研修建议。运行时每 15 分钟检查 arXiv 公告，最新预印本作为独立研读知识点进入目录与路线图。",12,U.Muted),0,7,0,17));
        }
        d.Fields.Children.Add(U.T("能力估算与满分参照",17,U.Ink,true));d.Fields.Children.Add(U.Margin(U.T(ScoreMethod,13,U.Soft),0,6,0,8));
        link("Rowland · 检索练习与保持效果的元分析","https://pubmed.ncbi.nlm.nih.gov/25150680/");
        link("Cepeda 等 · 分散练习与复习间隔的元分析","https://pubmed.ncbi.nlm.nih.gov/16719566/");
        link("OpenAI · "+Orbit.Measure.Standard+" 系统卡","https://deploymentsafety.openai.com/gpt-6-3-astra/agentic-safe-completions");
        d.Fields.Children.Add(U.Margin(U.T("每次保存都会写入本地 XML，上一版保存在同目录的 .bak 文件。",12,U.Muted),0,16,0,0));d.ShowDialog();
    }
}
}
