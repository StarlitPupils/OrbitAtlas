using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Orbit {
internal partial class MainWindow {
    // v1.3.4 allowed a direction's single task unit to be changed into a page.
    // Offer conversion explicitly. Never auto-replace a real record on load.
    bool CanChooseBooks(Entry e){
        return !e.IsReadingPlan&&!e.IsTextbook&&e.Topics.Count>0&&e.State!=2&&e.Page==0&&e.Total<=1
            &&(e.Kind=="专题"||e.Kind=="书籍"&&e.Topics.Any(id=>M.Index[id].Name==e.Title||M.Index[id].Branch==e.Title));
    }
    Entry ExistingPlan(IEnumerable<string> targets){
        var ids=new HashSet<string>(targets);
        var candidates=M.Data.Entries.Where(e=>ids.SetEquals(e.Topics));
        return candidates.FirstOrDefault(e=>e.IsReadingPlan)??candidates.FirstOrDefault(e=>CanChooseBooks(e)&&!M.InPlan(e));
    }
    void NewPlan(){
        var d=new FormWindow(this,"选择学习目标","先选方向或知识点，再选择推荐书籍或添加自己的书。",690,640,"关闭");
        var examples=M.Groups.Where(g=>g.Root!=null).Select(g=>g.Name).ToList();
        var q=U.Input();d.Fields.Children.Add(U.Search(q,"搜索方向或知识点"+(examples.Count==0?"":"，例如"+U.Join(examples))));
        var options=new TopicList(Math.Max(170,Math.Min(420,SystemParameters.WorkArea.Height-310)),t=>{
            var name=U.Col(U.T(t.Name,14,U.Ink,true),U.T(t.Area+"  /  "+t.Branch+"   ·   "+M.Status(t),12,U.Muted));
            var btn=U.FlatContent("选书 "+t.Name,()=>{d.DialogResult=true;PickReadingPlan(t);},
                U.End(name,U.T(t.Scope==null?"选书  →":"整方向选书  →",12,U.Mint)));
            btn.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            return btn;
        });
        Action draw=()=>{
            string key=q.Text.Trim();
            options.ItemsSource=M.Topics.Where(t=>Match(t,key)).OrderByDescending(t=>ExactTopic(t,key))
                .ThenByDescending(t=>t.Scope!=null).ThenBy(t=>t.Level).ToList();
            if(options.Items.Count>0)options.ScrollIntoView(options.Items[0]);
        };
        if(M.Topics.Count==0)d.Fields.Children.Add(U.T("请先在「知识点」中添加学习内容，或使用「添加记录」直接添加书籍。",13,U.Gold));
        d.Fields.Children.Add(U.Margin(options,0,12,0,0));q.TextChanged+=(s,e)=>draw();draw();
        d.Loaded+=(s,e)=>q.Focus();d.ShowDialog();
    }
    void PickReadingPlan(Topic target=null,StudyGroup group=null,Entry existing=null,bool goal=false,bool start=false,Textbook suggested=null){
        var ids=existing!=null?existing.Topics:group!=null&&group.Root==null?
            group.Members.Select(t=>t.Id).ToList():new List<string>{(target??group.Root).Id};
        if(existing==null)existing=ExistingPlan(ids);
        if(target==null&&ids.Count==1)target=M.Index[ids[0]];
        if(group==null&&target!=null)group=target.Scope;
        if(group==null&&target==null)group=M.Groups.FirstOrDefault(g=>g.Root==null&&new HashSet<string>(ids).SetEquals(g.Members.Select(t=>t.Id)));
        var members=group!=null?group.Members:ids.Select(id=>M.Index[id]).ToArray();
        var plan=existing==null?new Entry{Title=group!=null?group.Name:target.Name,Topics=ids,
            Level=target!=null?target.Level:members.Max(t=>t.Level),Category=members[0].Area}:existing.CopyForEdit();
        bool managing=plan.IsReadingPlan;
        bool direction=target!=null&&target.Scope!=null;
        var d=new FormWindow(this,managing?"管理书单":"选择阅读书籍",plan.Title+"    /    "+M.Data.Name+"    ·    可多选，按所用版本填写总页数。",820,835,"保存书单");
        var drafts=managing?M.BooksFor(existing).Select(b=>b.CopyForEdit()).ToList():new List<Entry>();
        var available=M.Data.Entries.Where(b=>b.Kind=="书籍"&&b.Id!=plan.Id&&(!CanChooseBooks(b)||M.InPlan(b))).ToList();
        var originals=available.ToDictionary(b=>b.Id);
        var options=(target!=null?ReadingList.GuidesFor(M,target):members.SelectMany(t=>ReadingList.For(M,t)).Distinct().ToList())
            .Where(b=>b.Id!="dsmit").ToList();
        // A shared topic can have other textbooks in its other discipline.
        // Keep a section's defaults in the context of the selected direction.
        if(!direction&&group!=null){
            var parent=StudyGroup.CommonDirection(members);
            if(parent!=null&&members.Any(t=>t.Parents.Count>1))
                options=options.Where(b=>parent.Guides.Contains(b.Id)).OrderBy(b=>parent.GuideRank(b.Id)).ToList();
        }
        Func<Textbook,Entry> prepare=b=>{
            var saved=b.Record(M);
            if(saved!=null)return saved.CopyForEdit();
            var volume=b.NewEntry(M,0);volume.Schedule=new PageSchedule();
            var direct=volume.Topics.Where(id=>M.Index[id].Scope==null).ToList();
            var overlap=direct.Intersect(members.Select(t=>t.Id)).ToList();
            M.SetScope(volume,group!=null&&overlap.Count>0?overlap:direct);
            return volume;
        };
        if(suggested!=null&&!drafts.Any(x=>x.TextbookId==suggested.Id))drafts.Add(prepare(suggested));
        var selection=U.Col();var choices=U.Col();var count=U.T("",15,U.Ink,true);
        var now=new CheckBox{Content="立即开始阅读",IsChecked=start||!managing&&plan.State!=0,VerticalAlignment=VerticalAlignment.Center};
        var sync=new CheckBox{Content="全单读完且没有待确认项时，同步整方向的 "+members.Length+" 个子知识点",IsChecked=managing?plan.SyncDirection:true};
        var query=U.Input();
        var source=U.Select(new[]{"推荐书籍","已有书籍","全部教材"});
        Action draw=null,refresh=null;
        Action<Entry> add=book=>{
            drafts.Add(book);d.Error.Text="";refresh();draw();selection.BringIntoView();
        };
        var custom=U.Button("自定义书籍",()=>{
            var customBook=new Entry{Category=plan.Category,Level=plan.Level,Schedule=new PageSchedule()};
            M.SetScope(customBook,members.Select(t=>t.Id));add(customBook);
        },false,"\uE710");
        d.Fields.Children.Add(U.End(count,U.Row(now,U.Margin(custom,15,0,0,0))));
        d.Fields.Children.Add(U.Margin(selection,0,9,0,5));
        var summary=U.T("",12,U.Gold);
        Action showScope=()=>{
            if(!direction)return;
            int covered=members.Count(t=>drafts.Any(b=>b.Topics.Contains(t.Id)));
            bool all=sync.IsChecked==true;
            summary.Text="逐本覆盖 "+covered+" / "+members.Length+" 项。"+(all?
                "确认学完整个方向才勾选。只学书中内容时请取消勾选。":"当前仅同步逐本已学内容。");
            summary.Foreground=U.B(all&&covered<members.Length?U.Gold:U.Muted);
        };
        if(direction){
            d.Fields.Children.Add(U.Margin(U.Col(sync,U.Margin(summary,0,4,0,0)),0,4,0,8));
            sync.Checked+=(s,e)=>showScope();sync.Unchecked+=(s,e)=>showScope();
        }
        var note=U.Memo(plan.Plan,48);
        d.Fields.Children.Add(U.Margin(U.End(note,U.Margin(U.T("学习计划（可选）",12,U.Muted),8,0,0,0)),0,3,0,12));
        AutomationProperties.SetName(note,"学习计划");
        d.Fields.Children.Add(U.End(U.Search(query,"搜索书名、作者或教材主题"),U.Margin(source,10,0,0,0)));
        d.Fields.Children.Add(U.Margin(choices,0,8,0,3));
        refresh=()=>{
            showScope();selection.Children.Clear();count.Text="我的书单    /    "+drafts.Count+" 本";
            if(drafts.Count==0)selection.Children.Add(U.Card(U.T("从下方选书，或添加自定义书籍。每本书可单独调整覆盖范围和阅读进度。",13,U.Soft),13,U.Field));
            foreach(var book in drafts){
                bool saved=originals.ContainsKey(book.Id);
                bool canSetScope=!saved||originals[book.Id].Topics.Count==0;
                var title=U.Input(book.Title);
                AutomationProperties.SetName(title,"自定义书名");
                title.TextChanged+=(s,e)=>book.Title=title.Text;
                var pages=U.Input(book.Total>0?book.Total.ToString():"",9);pages.Width=90;
                AutomationProperties.SetName(pages,"总页数 "+book.Title);
                pages.IsReadOnly=saved&&book.Total>0;
                pages.TextChanged+=(s,e)=>{int n;book.Total=int.TryParse(pages.Text,out n)?n:0;};
                var remove=U.Flat("移出",()=>{drafts.Remove(book);refresh();draw();},U.Gold);
                var info=U.Row(U.Margin(U.T("总页数",12,U.Muted),12,0,8,0),pages,U.Margin(remove,7,0,0,0));
                var line=U.End(saved||book.IsTextbook?(UIElement)U.T(book.Title,14,U.Ink,true):U.End(title,U.T("  书名",12,U.Soft)),info);
                var change=U.Flat("调整范围",()=>{
                    var chosen=new HashSet<string>(book.Topics);
                    if(!PickTopics(d,"本书覆盖的知识点",chosen))return;
                    // A plan owns the direction switch. A volume contributes
                    // only its concrete topics, so finishing it cannot end a plan.
                    foreach(var root in M.Topics.Where(t=>t.Scope!=null&&chosen.Contains(t.Id))){
                        chosen.Remove(root.Id);chosen.UnionWith(root.Scope.Members.Select(t=>t.Id));
                    }
                    M.SetScope(book,M.Topics.Where(t=>chosen.Contains(t.Id)).Select(t=>t.Id));refresh();
                },U.Aqua);
                string label=saved?"复用已有进度  ·  "+Model.Percent(book.Progress):"按页推算";
                if(book.Topics.Any(id=>M.Index[id].Scope!=null))label+="  ·  原书含整方向";
                string detail=label+"    /    "+book.Topics.Count+" 项    "+U.Short(U.Join(book.Topics.Select(id=>M.Index[id].Name)),40);
                var bottom=U.End(U.T(detail,12,U.Soft),!canSetScope?U.T("移出保留原书",11,U.Muted):(UIElement)change);
                selection.Children.Add(U.Margin(U.Card(U.Col(line,U.Margin(bottom,0,5,0,0)),11,"#10293D","#24516B"),0,0,0,6));
            }
        };
        int offset=0;
        draw=()=>{
            choices.Children.Clear();
            string key=query.Text.Trim();
            var results=new List<FrameworkElement>();
            var selected=new HashSet<string>(drafts.Select(b=>b.Id));
            Action<string,string,bool,Action> show=(name,detail,picked,choose)=>{
                var button=U.Button(picked?"已选择":"加入书单",choose);
                button.IsEnabled=!picked;
                AutomationProperties.SetHelpText(button,name);
                var text=U.Col(U.T(name,14,picked?U.Mint:U.Ink,true),U.Margin(U.T(detail,12,U.Muted),0,4,0,0));
                results.Add(U.Col(U.Margin(U.End(text,U.Margin(button,12,0,0,0)),3,10,3,10),U.Line()));
            };
            int total=0;
            if(source.SelectedIndex==1){
                var list=available.Where(b=>(b.Title+" "+b.Category).IndexOf(key,StringComparison.OrdinalIgnoreCase)>=0)
                    .OrderByDescending(b=>b.Topics.Intersect(members.Select(t=>t.Id)).Any()).ToList();
                total=list.Count;
                foreach(var book in list.Skip(offset*8).Take(8)){
                    show(book.Title,Model.States[book.State]+"   ·   "+book.Page+" / "+book.Total+" 页    ·    "+book.Topics.Count+" 项",
                        selected.Contains(book.Id),()=>add(book.CopyForEdit()));
                }
            }else{
                var matched=key.Length==0?null:M.Groups.FirstOrDefault(g=>g.Root!=null&&g.Matches(key));
                var list=(source.SelectedIndex==0?options:ReadingList.Books.Where(b=>b.Id!="dsmit"&&b.Coverage(M).Count>0))
                    .Where(b=>b.SearchText.IndexOf(key,StringComparison.OrdinalIgnoreCase)>=0||
                        matched!=null&&matched.Guides.Contains(b.Id))
                    .OrderBy(b=>matched==null?0:matched.GuideRank(b.Id)).ToList();
                total=list.Count;
                foreach(var b in list.Skip(offset*8).Take(8)){
                    var saved=b.Record(M);
                    string info=(direction&&b.Focus!=""?b.Focus+"   ·   ":b.Subject+"   ·   ")+b.Authors+
                        (saved==null?"":"   ·   已有记录 "+Model.Percent(saved.Progress));
                    if(direction&&group.Guides.Contains(b.Id))
                        info+="\n"+b.Source+"   ·   覆盖 "+members.Count(t=>b.TopicIds.Contains(t.Id))+" 项";
                    show(b.Title,info,drafts.Any(x=>x.TextbookId==b.Id),()=>add(prepare(b)));
                }
            }
            foreach(var row in results)choices.Children.Add(row);
            if(total==0)choices.Children.Add(U.Margin(U.T("未找到匹配书籍。可切换到全部教材，或添加自定义书籍。",13,U.Muted),0,12,0,0));
            if(total>8){
                choices.Children.Insert(0,U.Margin(U.End(U.T("共 "+total+" 本",12,U.Muted),
                    Pager(total,offset,8,n=>{offset=n;draw();query.BringIntoView();})),0,-5,0,0));
            }
        };
        query.TextChanged+=(s,e)=>{offset=0;draw();};
        source.SelectionChanged+=(s,e)=>{offset=0;draw();};refresh();draw();
        if(goal)d.Extra.Children.Add(U.Flat("仅设目标",()=>{d.DialogResult=true;ChooseGoal(target,true);},U.Aqua));
        if(managing)d.Extra.Children.Add(U.Flat("解散书单",async ()=>{
            if(MessageBox.Show(d,"移除书单？每本书及其进度都会保留，整方向同步将重新计算。","解散书单",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes&&
                await CommitAsync(lib=>Model.RemoveEntry(lib,existing),"书籍已保留在各自的学习列表中。",d))d.DialogResult=true;
        },U.Gold));
        d.SubmitAsync=async ()=>{
            if(drafts.Count==0)return d.Fail("请选择推荐书籍、已有书籍，或添加自定义书籍。");
            if(drafts.Any(b=>string.IsNullOrWhiteSpace(b.Title)))return d.Fail("请填写自定义书名。");
            if(drafts.Any(b=>b.Total<=0)||drafts.Sum(b=>(long)b.Total)>int.MaxValue)return d.Fail("请为每本书填写有效的总页数。");
            if(drafts.Any(b=>b.Topics.Count==0))return d.Fail("请在「调整范围」为每本书选择实际覆盖的知识点。");
            plan.SyncDirection=direction&&sync.IsChecked==true;
            if(plan.SyncDirection&&!drafts.Any(b=>b.Topics.Contains(target.Id)||members.Any(t=>b.Topics.Contains(t.Id))))
                return d.Fail("书单尚未覆盖本方向。请调整知识点范围，或关闭整方向同步。");
            plan.BookIds=drafts.Select(b=>b.Id).ToList();plan.Plan=note.Text.Trim();
            string message=goal?"目标和书单已保存，推荐已重新计算。":"书单已保存，进度按每本书的页数汇总。";
            bool ok=await CommitAsync(lib=>{
                if(goal)lib.FocusTopicId=target.Id;
                foreach(var draft in drafts){
                    var book=draft.CopyForEdit();book.Title=book.Title.Trim();
                    Entry old;originals.TryGetValue(book.Id,out old);
                    if(book.State==0&&now.IsChecked==true)book.State=1;
                    if(old!=null&&old.Total==0&&old.Finished)book.Page=book.Total;
                    if(old!=null&&(old.State==0||old.Topics.Count==0)&&book.Schedule==null&&book.Topics.Count>0){
                        book.Schedule=new PageSchedule();
                        M.SetScope(book,book.Topics);
                    }
                    if(old==null){book.RecordChange(null);lib.Entries.Add(book);}
                    else if(old.State!=book.State||old.Total!=book.Total||old.Schedule==null&&book.Schedule!=null||old.Topics.Count!=book.Topics.Count){
                        book.RecordChange(old);lib.Entries[lib.Entries.IndexOf(old)]=book;
                    }
                }
                if(existing!=null)lib.Entries.Remove(existing);
                lib.Entries.Insert(0,plan);
            },message,d);
            if(ok){
                var result=M.Data.Entries.First(e=>e.Id==plan.Id);
                Toast(message,()=>{
                    Navigate(Model.States[result.State]);
                    librarySearch=result.Title;Render();
                },"查看书单");
            }
            return ok;
        };
        d.ShowDialog();
    }
}
}
