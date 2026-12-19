using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Orbit {
internal static class AssessmentFormat {
    // Round outwards so two close endpoints never look like exact certainty.
    public static string Range(AbilityAxis a){
        if(a.Sampled==0)return a.Practiced>0?"自测项已校准":"暂无自测";
        return (Math.Floor(a.Low*100)/100).ToString("0.##")+" – "+
               (Math.Ceiling(a.High*100)/100).ToString("0.##");
    }
    public static string Percent(double value){
        return value>0&&value<.001?"<0.1%":(100*value).ToString("0.#")+"%";
    }
    public static string Modes(PracticeInterval mode){
        return Practice.Modes[mode.Mode]+"   "+Percent(mode.Accuracy)+"    ·    95% 参考区间 "+
            Percent(mode.Low)+" – "+Percent(mode.High)+"    ·    折算 "+(mode.Count<.01?"<0.01":mode.Count.ToString("0.##"))+" 题";
    }
}
internal partial class MainWindow {
    static bool ExtraBooks(KnowledgeEvidence e){return !e.Shared&&!e.Calibrated&&e.BookGain>0;}
    static bool Discounted(KnowledgeEvidence e){return !e.Calibrated&&e.GapDiscount>0&&e.BeforeGaps>0;}

    static FrameworkElement PracticeStats(KnowledgeEvidence e){
        var panel=U.Col();
        if(e.Days==0){
            panel.Children.Add(U.T("尚无自测，暂时无法估计正确率区间。",12,U.Muted));
            return panel;
        }
        panel.Children.Add(U.T("自测正确率   ·   最近 "+e.Days+" 个自测日",12,U.Soft,true));
        foreach(var mode in e.Intervals)
            panel.Children.Add(U.Margin(U.T(AssessmentFormat.Modes(mode),12,U.Lilac),0,4,0,0));
        panel.Children.Add(U.Margin(U.T("区间按折算题量近似估计，只描述自测正确率。重复做题可能使区间偏窄。",11,U.Muted),0,5,0,0));
        return panel;
    }
    FrameworkElement TopicEvidence(Topic t,Action close){
        var e=M.EvidenceFor(t);
        var title=U.End(U.T("计分依据",14,U.Ink,true),U.T(Model.Points(Model.Compress(e.Value))+" / 100",14,U.Mint,true));
        var panel=U.Col(title,U.Margin(U.T("难度 L"+t.Level+"    ·    先修深度 "+M.Graph.Depth[t.Id]+
            "    ·    必要先修 "+t.Needs.Count+" 项    ·    汇总权重 ×"+e.Importance.ToString("0.00"),12,U.Soft),0,6,0,0));
        if(e.Calibrated)panel.Children.Add(U.Margin(U.T("该项按同题校准计分。下方记录估分仅供对照。",12,U.Gold),0,6,0,0));
        string reading="有效教材 "+e.BookCount+" 本";
        if(e.Shared)reading+="    ·    采用更强的跨学科证据";
        else if(e.BookGain>0)reading+="    ·    多书互补使初始掌握度增加 "+(100*e.BookGain).ToString("0.##")+" 个百分点";
        else if(M.FromDirection(t))reading+="    ·    整方向同步按阅读计入";
        panel.Children.Add(U.Margin(U.T(reading,12,U.Aqua),0,4,0,0));
        string steps="初始掌握度 "+AssessmentFormat.Percent(e.Reading)+"    →    含自测 "+AssessmentFormat.Percent(e.BeforeGaps);
        if(e.GapDiscount>0&&e.BeforeGaps>0)steps+="    →    先修折减后 "+AssessmentFormat.Percent(e.Estimate);
        panel.Children.Add(U.Margin(U.T(steps,12,U.Soft),0,5,0,0));
        if(e.GapTopicId!=null){
            var gap=M.Index[e.GapTopicId];
            var text=e.BeforeGaps>0?"必要先修缺口使掌握度下调 "+AssessmentFormat.Percent(e.GapDiscount):"必要先修尚有缺口";
            panel.Children.Add(U.Margin(U.T(text+"    ·    建议先补 "+gap.Name,12,U.Gold),0,4,0,0));
            if(close!=null){
                var jump=U.Flat("查看先修缺口  ↗",()=>{close();FocusTopic(gap);},U.Aqua);
                jump.HorizontalAlignment=HorizontalAlignment.Left;panel.Children.Add(jump);
            }
        }
        panel.Children.Add(U.Margin(U.T("记录估分 "+Model.Points(Model.Compress(e.Estimate))+" / 100    ·    "+ReviewText(e),12,U.Muted),0,5,0,0));
        panel.Children.Add(U.Margin(U.Line(),0,10,0,10));
        panel.Children.Add(PracticeStats(e));
        return U.Card(panel,13,U.Field);
    }

    // Reuse the virtualized topic list. A large curriculum should not create
    // a visual control for every entry when a student opens the breakdown.
    void AssessmentBreakdown(string area){
        var scope=M.Topics.Where(t=>area==null||t.Area==area).ToList();
        var d=new FormWindow(this,"计分明细",area??M.Data.Name,770,690,"查看知识点");
        var filters=U.Select(new[]{"全部知识点","多教材增益","先修折减","有自测","同题校准"},0);
        var query=U.Input();
        var summary=U.T("",12,U.Soft);
        d.Fields.Children.Add(U.T("选择一项可查看教材贡献、先修缺口、难度权重和自测正确率区间。",13,U.Ink));
        d.Fields.Children.Add(U.Margin(U.Parts(U.Search(query,"搜索知识点或分支"),filters,2,1,10),0,13,0,9));
        d.Fields.Children.Add(summary);
        var list=new TopicList(345,t=>{
            var e=M.EvidenceFor(t);
            string label=t.Branch+"    ·    L"+t.Level+" ×"+e.Importance.ToString("0.00");
            if(ExtraBooks(e))label+="    ·    "+e.BookCount+" 本教材互补";
            if(Discounted(e))label+="    ·    先修折减 "+AssessmentFormat.Percent(e.GapDiscount);
            if(e.Calibrated)label+="    ·    同题校准";
            if(e.Days>0)label+="    ·    自测 "+e.Days+" 天";
            var points=e.Reading==0&&e.Days==0&&!e.Calibrated?"暂无证据":Model.Points(Model.Compress(e.Value))+" 分";
            return U.Margin(U.Col(U.End(U.T(t.Name,13,U.Ink,true),U.Margin(U.T(points,12,U.Mint),10,0,0,0)),
                U.Margin(U.T(label,11,U.Soft),0,4,0,0)),10,8,10,8);
        });
        d.Fields.Children.Add(U.Margin(list,0,9,0,8));
        d.Fields.Children.Add(U.T("仅统计实际计分的增益和折减。已校准的知识点保留记录估分，可在详情中对照。",12,U.Muted));
        Action refresh=()=>{
            int f=filters.SelectedIndex;
            string key=query.Text.Trim();
            var matches=scope.Where(t=>{
                var e=M.EvidenceFor(t);
                return (key.Length==0||Match(t,key))&&(f==0||f==1&&ExtraBooks(e)||f==2&&Discounted(e)||f==3&&e.Days>0||f==4&&e.Calibrated);
            }).OrderByDescending(t=>M.EvidenceFor(t).Value).ThenBy(t=>t.Level).ToList();
            list.ItemsSource=matches;
            summary.Text=matches.Count==0?"没有符合条件的知识点。":"共 "+matches.Count+" 项    ·    按知识点得分排序";
            d.Accept.IsEnabled=matches.Count>0;
            if(matches.Count>0){list.SelectedIndex=0;list.ScrollIntoView(matches[0]);}
        };
        filters.SelectionChanged+=(s,args)=>refresh();query.TextChanged+=(s,args)=>refresh();refresh();
        Topic selected=null;
        d.Submit=()=>{selected=list.SelectedItem as Topic;return selected!=null;};
        if(d.ShowDialog()==true&&selected!=null)OpenTopic(selected,true);
    }
}
}
