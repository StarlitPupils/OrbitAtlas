using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Orbit {
internal partial class MainWindow {
    static string ReviewText(KnowledgeEvidence e){
        if(e.Days==0)return "尚无自测";
        return "最近一天答对 "+Model.Percent(e.LastAccuracy)+"    ·    "+(e.Due?"已到复习日":"建议复习 "+e.ReviewDay.ToString("yyyy-MM-dd"));
    }
    void PracticeIndex(string area=null,bool due=false){
        var d=new FormWindow(this,"知识点自测","选一个知识点，按验证任务闭卷练习。自测只影响学习证据，不改动页数或已学状态。",720,610,"开始自测");
        var search=U.Input();var areas=new[]{"全部维度"}.Concat(M.Areas).ToArray();
        var dimension=U.Select(areas,Array.IndexOf(areas,area));
        var filter=U.Select(new[]{"全部知识点","已学或在学","已自测","到期复习"},due?3:0);
        d.Fields.Children.Add(U.Search(search,"搜索自测知识点、分支或任务"));
        d.Fields.Children.Add(U.Margin(U.Parts(dimension,filter),0,9,0,9));
        var count=U.T("",12,U.Muted);d.Fields.Children.Add(count);
        var list=new TopicList(297,t=>{
            var e=M.EvidenceFor(t);
            var value=e.Days==0&&e.Reading==0&&!e.Calibrated?"暂无证据":Model.Points(M.AbilityPoints(e.Value))+" 分";
            var title=U.End(U.T(t.Name,13,U.Ink,true),U.Margin(U.T(M.Status(t)+"   ·   "+value,11,U.Aqua),8,0,0,0));
            return U.Margin(U.Col(title,U.Margin(U.T(t.Branch+"    ·    "+ReviewText(e),11,e.Due?U.Gold:U.Muted),0,4,0,0)),10,8,10,8);
        });
        d.Fields.Children.Add(U.Margin(list,0,8,0,0));
        Action populate=()=>{
            string key=search.Text.Trim();
            int f=filter.SelectedIndex;
            var topics=M.Topics.Where(t=>(dimension.SelectedIndex==0||t.Area==Choice(dimension))&&Match(t,key)&&
                (f==0||f==1&&(M.Done(t)||M.Active(t))||f==2&&M.EvidenceFor(t).Days>0||f==3&&M.EvidenceFor(t).Due))
                .OrderByDescending(t=>M.EvidenceFor(t).Due).ThenBy(t=>M.EvidenceFor(t).Due?M.EvidenceFor(t).ReviewDay:DateTime.MaxValue)
                .ThenByDescending(t=>M.Done(t)||M.Active(t)).ThenBy(t=>t.Level);
            list.ItemsSource=topics.ToList();
            count.Text=list.Items.Count>0?list.Items.Count+" 个知识点，优先列出到期复习和已学内容。":"没有匹配的知识点，请调整筛选条件。";
            d.Accept.IsEnabled=list.Items.Count>0;
            if(list.Items.Count>0){list.SelectedIndex=0;list.ScrollIntoView(list.SelectedItem);}
        };
        search.TextChanged+=(s,e)=>populate();filter.SelectionChanged+=(s,e)=>populate();dimension.SelectionChanged+=(s,e)=>populate();populate();
        Topic chosen=null;
        d.Submit=()=>{chosen=list.SelectedItem as Topic;return chosen!=null||d.Fail("请选择知识点。");};
        if(d.ShowDialog()==true&&chosen!=null)LogPractice(chosen);
    }
    void LogPractice(Topic topic){
        var d=new FormWindow(this,"记录知识点自测",topic.Area+"   /   "+topic.Branch,655,715,"保存自测");
        var e=M.EvidenceFor(topic);
        var scores="阅读与验证 "+Model.Points(M.AbilityPoints(e.Reading))+"    ·    记录估分 "+Model.Points(M.AbilityPoints(e.Estimate))+
            (e.Calibrated?"    ·    校准后 "+Model.Points(M.AbilityPoints(e.Value)):"")+"    / 100";
        var task=U.Col(U.T(topic.Name,17,U.Ink,true),U.Margin(U.T(string.IsNullOrWhiteSpace(topic.Outcome)?"先确定本次要验证的任务和评分标准。":topic.Outcome,13,U.Soft),0,6,0,8),
            U.T(scores,12,U.Aqua),U.Margin(U.T(ReviewText(e),12,e.Due?U.Gold:U.Soft),0,5,0,0));
        task.Children.Add(U.Margin(PracticeStats(e),0,9,0,0));
        d.Fields.Children.Add(U.Margin(U.Card(task,14,"#0B293B","#23516A"),0,0,0,13));
        var mode=U.Select(Practice.Modes,1);var correct=U.Input("",4);var total=U.Input("",4);var notes=U.Memo("",62);
        d.Fields.Children.Add(U.FieldBox("自测方式",mode));
        var guidance=U.T("",12,U.Soft);
        Action guide=()=>guidance.Text=new[]{"合上资料，按预先列出的要点逐项核对复述。","独立完成未看答案的习题，核对每题或每个评分点。","换一个情境完成新任务，按事先写好的标准核对结果。"}[mode.SelectedIndex];
        mode.SelectionChanged+=(s,args)=>guide();guide();d.Fields.Children.Add(U.Margin(guidance,0,-6,0,12));
        d.Fields.Children.Add(U.Parts(U.FieldBox("答对数",correct),U.FieldBox("总题数或评分点数",total)));
        d.Fields.Children.Add(U.FieldBox("题目来源与核对结果",notes));
        var hint=U.T(e.Calibrated?"此知识点已同题校准。自测更新记录估分与复习日期，能力图仍采用校准成绩。":
            "同一天最多按 10 题计权，取最近 5 个自测日。建议复习间隔为 1、7 或 21 天。",12,U.Muted);
        d.Fields.Children.Add(hint);
        var log=M.PracticesFor(topic).ToList();Practice editing=null;
        if(log.Count>0){
            var modeLabel=U.T("新增自测",12,U.Aqua,true);
            var reset=U.Flat("改为新增",()=>{editing=null;correct.Clear();total.Clear();notes.Clear();modeLabel.Text="新增自测";},U.Aqua);
            reset.Visibility=Visibility.Collapsed;
            reset.Click+=(s,args)=>reset.Visibility=Visibility.Collapsed;
            d.Fields.Children.Insert(1,U.Margin(U.End(modeLabel,reset),0,0,0,7));
            d.Fields.Children.Add(U.Margin(U.T("自测历史   ·   "+log.Count+" 次",14,U.Ink,true),0,15,0,6));
            foreach(var entry in log){
                var record=entry;
                var edit=U.Flat("更正",()=>{
                    reset.Visibility=Visibility.Visible;editing=record;mode.SelectedIndex=record.Mode;correct.Text=record.Correct.ToString();total.Text=record.Total.ToString();notes.Text=record.Note;
                    modeLabel.Text="更正 "+record.Utc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss")+" 的记录";
                    task.BringIntoView();
                },U.Aqua);
                var line=record.Utc.ToLocalTime().ToString("yyyy-MM-dd HH:mm")+"   ·   "+Practice.Modes[record.Mode]+"   ·   "+record.Correct+" / "+record.Total;
                d.Fields.Children.Add(U.Margin(U.End(U.Col(U.T(line,12,U.Soft,true),U.T(record.Note,12,U.Muted)),edit),0,5,0,6));
            }
        }
        d.SubmitAsync=async ()=>{
            int right,n;
            if(!int.TryParse(total.Text,out n)||n<1||n>1000||!int.TryParse(correct.Text,out right)||right<0||right>n)
                return d.Fail("总数须为 1–1000 的整数，答对数应在 0 到总数之间。");
            if(notes.Text.Trim().Length==0)return d.Fail("请写明题目来源与核对结果。");
            var item=new Practice{TopicId=topic.Id,Mode=mode.SelectedIndex,Correct=right,Total=n,Note=notes.Text.Trim(),Utc=editing==null?DateTime.UtcNow:editing.Utc};
            return await CommitAsync(lib=>{
                if(editing==null)lib.Practices.Add(item);
                else lib.Practices[lib.Practices.IndexOf(editing)]=item;
            },editing==null?"自测已保存，能力评估与推荐已更新":"自测已更正，保留原测试时间",d);
        };
        d.ShowDialog();
    }
    void ReviewReminder(){
        var due=M.Reviews();if(due.Count==0)return;
        var text=U.Col(U.T("到期复习   ·   "+due.Count+" 项",13,U.Gold,true),
            U.Margin(U.T(U.Short(due[0].Name,36)+"   ·   最近一天答对 "+Model.Percent(M.EvidenceFor(due[0]).LastAccuracy),12,U.Soft),0,4,0,0));
        body.Children.Add(U.Margin(U.Card(U.End(text,U.Button("查看复习清单",()=>PracticeIndex(null,true))),12,"#202633","#504538"),0,0,0,10));
    }
}
}
