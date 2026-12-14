using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Orbit {
// The preview and saved record use the same completion rule. This editor owns a
// private draft so changing mode, thresholds or check marks is safe to cancel.
internal sealed class ReadingProgress {
    readonly Model model;
    readonly Entry draft;
    readonly Func<IEnumerable<string>> scope;
    readonly Func<int> state;
    readonly Func<bool> book;
    readonly TextBox total,current;
    readonly StackPanel list=U.Col();
    readonly TextBlock title=U.T("",13,U.Ink,true),hint=U.T("",12,U.Muted);
    readonly ComboBox mode=U.Select(new[]{"按页推算","手动勾选"});
    readonly List<Action> rows=new List<Action>();
    readonly Dictionary<string,TextBox> ends=new Dictionary<string,TextBox>();
    readonly Border panel;
    readonly Button reset;
    bool legacy;
    public ReadingProgress(Model m,Panel host,Entry original,TextBox at,TextBox size,Func<int> status,
        Func<IEnumerable<string>> topics,Func<bool> isBook,bool preserve){
        model=m;draft=original.CopyForEdit();scope=topics;current=at;total=size;state=status;book=isBook;
        legacy=preserve&&draft.Schedule==null;
        if(draft.Schedule==null)draft.Schedule=new PageSchedule();
        if(legacy){
            mode.Items.Add("保留原记录");mode.SelectedIndex=2;
        }else mode.SelectedIndex=draft.Schedule.Manual?1:0;
        AutomationProperties.SetName(mode,"知识点同步方式");
        reset=U.Flat("恢复自动",()=>{
            draft.Schedule.Unread.Clear();draft.ReadTopics.Clear();draft.Schedule.Manual=false;
            mode.SelectedIndex=0;Refresh();
        },U.Aqua);
        var header=U.End(title,U.Row(U.Margin(reset,0,0,5,0),mode));
        panel=U.Card(U.Col(header,U.Margin(hint,0,6,0,8),list),12,U.Field);
        host.Children.Add(U.Margin(panel,0,10,0,12));
        mode.SelectionChanged+=(s,e)=>{
            if(legacy&&mode.SelectedIndex!=2){
                // Once opted in, preserve any checks from the previous edition.
                legacy=false;
                if(mode.SelectedIndex==1&&!draft.Finished)draft.Schedule.Manual=true;
                mode.Items.RemoveAt(2);
            }
            draft.ChangeMode(mode.SelectedIndex==1);
            Refresh();
        };
        current.TextChanged+=(s,e)=>Refresh();
        if(total!=null)total.TextChanged+=(s,e)=>Refresh();
        Refresh();
    }
    public void Refresh(){
        var ids=scope().ToList();
        panel.Visibility=book()&&ids.Count>0?Visibility.Visible:Visibility.Collapsed;
        if(panel.Visibility!=Visibility.Visible)return;
        int n=draft.Total,at=0;
        if(total!=null)int.TryParse(total.Text,out n);
        int.TryParse(current.Text,out at);
        draft.Total=Math.Max(0,n);draft.State=state();
        if(draft.State==2&&string.IsNullOrWhiteSpace(current.Text))at=draft.Total;
        draft.Page=draft.State==0?0:Math.Max(0,Math.Min(draft.Total,at));
        if(draft.State==1&&n>0&&at==n)draft.State=2;
        bool changed=ids.Count!=ends.Count||ids.Any(id=>!ends.ContainsKey(id));
        if(changed){
            model.SetScope(draft,ids);
            BuildRows();
        }
        Preview();
    }
    void BuildRows(){
        list.Children.Clear();rows.Clear();ends.Clear();
        foreach(var id in draft.Topics){
            var t=model.Index[id];
            var box=new CheckBox{Content=U.T(t.Name,13),VerticalAlignment=VerticalAlignment.Center};
            AutomationProperties.SetName(box,t.Name);
            var end=draft.Schedule.Ends.FirstOrDefault(x=>x.Id==id);
            var boundary=U.Input(end==null?"":end.Page.ToString(),9);boundary.Width=72;
            ends.Add(id,boundary);
            AutomationProperties.SetName(boundary,"终页 "+t.Name);
            var tag=U.T("",12,U.Soft);
            var label=U.Row(U.Margin(tag,6,0,9,0),boundary);
            var line=U.End(box,label);
            list.Children.Add(U.Margin(line,0,3,0,3));
            box.Click+=(s,e)=>{draft.SetCheck(id,box.IsChecked==true);Preview();};
            boundary.TextChanged+=(s,e)=>{
                int page;
                draft.Schedule.Ends.RemoveAll(x=>x.Id==id);
                if(int.TryParse(boundary.Text,out page)&&page>0)draft.Schedule.Ends.Add(new TopicEnd{Id=id,Page=page});
                Preview();
            };
            rows.Add(()=>{
                bool done=Done(id),root=id==draft.Schedule.Direction;
                bool manual=draft.Schedule.Manual,changed=draft.ReadTopics.Contains(id)||draft.Schedule.Unread.Contains(id);
                box.IsChecked=done;
                box.IsEnabled=draft.State!=0&&(!legacy||draft.IsTextbook&&!draft.Finished)&&
                    (legacy||!root||draft.Finished&&draft.Topics.Where(x=>x!=id).All(Done));
                boundary.Visibility=root||manual||legacy?Visibility.Collapsed:Visibility.Visible;
                string reason=root?"整方向":legacy?"原记录":manual?"手动":changed?"已校正":boundary.Text.Trim()!=""?"终页":
                    draft.Total>0?"估计第 "+draft.EndPage(id)+" 页":"待填页数";
                double progress=legacy?0:draft.TopicProgress(id);
                tag.Text=(done?"已学":progress>0?"在读 "+Model.Percent(progress):"未学")+"  ·  "+reason;
                tag.Foreground=U.B(done?U.Mint:changed?U.Gold:U.Muted);
            });
        }
    }
    bool Done(string id){
        return legacy?draft.Finished||draft.State!=0&&draft.IsTextbook&&draft.ReadTopics.Contains(id):draft.TopicDone(id);
    }
    void Preview(){
        int read=draft.Topics.Count(Done);
        title.Text="本书已学知识点    "+read+" / "+draft.Topics.Count+"    ·    未学 "+(draft.Topics.Count-read);
        hint.Text=legacy?"保留旧版规则。可切换为按页推算或手动勾选，保存后生效。":
            draft.Schedule.Manual?"只同步勾选项，读完仍保留未勾选项。恢复自动将清除勾选修正。":
            "按覆盖顺序等分全书估算，右侧可填实际终页。勾选或取消会固定该项，恢复自动清除修正并保留终页。";
        if(!legacy&&draft.Schedule.Direction!=null)hint.Text+=" 整方向须读完且本书子项全部已学。";
        reset.Visibility=legacy?Visibility.Collapsed:Visibility.Visible;
        foreach(var update in rows)update();
    }
    public bool Apply(FormWindow d,Entry result){
        if(legacy){
            result.ReadTopics=result.State==0?new List<string>():draft.ReadTopics.ToList();
            return true;
        }
        if(!draft.Schedule.Manual)foreach(var pair in ends){
            int n;
            if(pair.Value.Text.Trim()!=""&&(!int.TryParse(pair.Value.Text,out n)||n<=0||n>result.Total))
                return d.Fail("「"+model.Index[pair.Key].Name+"」的终页应在 1 和总页数之间，留空可自动估算。");
        }
        result.Topics=draft.Topics.ToList();result.Schedule=draft.Schedule.Copy();
        result.ReadTopics=draft.ReadTopics.ToList();
        return true;
    }
}
}
