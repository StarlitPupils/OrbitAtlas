using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace Orbit {
internal partial class MainWindow {
    const string ScoreMethod=
        "学习证据按知识点计算。完成比例乘以证据系数（阅读 0.28、复述 0.43、解题 0.62、项目 0.78），未完成再乘 0.65。按页码推算的章节和整方向继承只计阅读。手动勾选优先。\n\n"+
        "多本教材以最强记录为起点。教材库按原名和作者去重，自定义书籍按书名合并，每本取最高值。除最强教材外，每本书依其证据比例补足剩余增益，所有补充教材最多填补原有差距的 18%。书单、课程和整方向继承不算额外教材。跨科取来源本地学习与自测的估计值 × 0.8，组合取平均，反向概览再减半。与本地证据取较高值，先修折减只按接收学科计算。\n\n"+
        "自测按知识点和本地日期汇总，取最近 5 个自测日，每天至多计 10 题。闭卷复述、独立解题、迁移应用的答对数分别乘 0.55、0.80、0.95，除以当天总题数。学习记录按 4 题的初始权重参与平均。最近一天正确率低于 70% 时建议次日复习。最近两天各至少 5 题且正确率均达到 85% 时建议 21 天后复习，其余为 7 天。\n\n"+
        "必要先修的缺口按完成进度与折减前掌握度中较高者的剩余比例计算。向前每多隔一层，影响减半。最强缺口占 60%，直接先修的平均缺口占 40%，合计最多下调 24% 的掌握度。辅助知识不扣分。\n\n"+
        "各分支和维度汇总全部知识点，未学无证据计 0。L1 至 L5 的基础权重从 1 到 3 等比递增，先修深度和多项直接先修分别再增加至多 15% 和 10% 的基础权重。难度加权平均后取 1.6 次幂，乘 100 得分。综合分为各维度等权平均。\n\n"+
        "按自测方式分别使用折算题数估计 Wilson 95% 正确率参考区间。评分时保持阅读、先修和校准不变，分别代入区间两端，得到自测波动范围。它只反映已有自测的影响，不代表真实能力有 95% 的概率落在其中。未测内容、重复题和题目质量的不确定性未计入。自测计分覆盖按参与估分的知识点权重计算，综合页各维度等权。\n\n"+
        "满分参照 "+Orbit.Measure.Standard+"。同题校准范围优先使用双方成绩之比，上限为 1。旧版本校准仅保留历史。学习权重、复习间隔和分数折算为经验设置。";
    void TopicDialog(Topic t){OpenTopic(t,false);}
    void OpenTopic(Topic t,bool showScoreFirst){
        var d=new FormWindow(this,"知识点详情",t.Area+"  /  "+t.Branch,600,630,"关闭");
        d.Fields.Children.Add(TopicDetails(t,()=>d.DialogResult=true,showScoreFirst));d.ShowDialog();
    }
    FrameworkElement TopicDetails(Topic t,Action close,bool showScoreFirst=false){
        var p=U.Col(U.T(t.Area+"   /   "+t.Branch,11,U.Muted),U.Margin(U.T(t.Name,19,U.Ink,true),0,6,0,8),
            U.Wrap(U.Margin(U.Pill(Difficulty(t.Level),U.Gold,"#373123"),0,0,7,0),U.Margin(U.Pill(t.StageName,U.Aqua),0,0,7,0),U.Pill(M.Status(t),U.Mint)),U.Margin(U.Line(),0,14,0,12),
            U.T("验证任务",13,U.Ink,true),U.Margin(U.T(t.Outcome,13,U.Soft),0,4,0,11),U.T("先修知识",13,U.Ink,true));
        if(t.Scope!=null)p.Children.Insert(3,U.Margin(GroupLink(t.Scope,close),0,10,0,0));
        foreach(var parent in t.Parents)p.Children.Insert(3,U.Margin(GroupLink(parent,close),0,10,0,0));
        string url=Frontier.ArticleUrl(t);
        if(url!=null){
            var source=U.Flat("arXiv "+t.PaperId+(t.Revision>0?"v"+t.Revision:"")+"   ↗",()=>OpenPath(url),U.Aqua);
            p.Children.Insert(3,U.Wrap(U.T("预印本公告 "+t.Announced,12,U.Muted),U.Margin(source,6,0,0,0)));
        }
        if(t.Needs.Count==0)p.Children.Add(U.Margin(U.T("可直接开始",12,U.Mint),0,4,0,7));
        else foreach(string id in t.Needs){var need=M.Index[id];
            var b=U.Flat(need.Name+"  ·  "+M.Status(need)+(M.Done(need)&&!M.Graph.Continuous.Contains(id)?"（前序有缺口）":""),()=>{if(close!=null)close();FocusTopic(need);},M.Done(need)?U.Mint:U.Aqua);b.HorizontalAlignment=HorizontalAlignment.Left;p.Children.Add(b);}
        var later=M.Topics.Where(n=>n.Needs.Contains(t.Id)).ToList();
        if(t.Helpful.Count>0){p.Children.Add(U.Margin(U.T("有助于学习的知识",13,U.Ink,true),0,9,0,3));p.Children.Add(U.T(U.Join(t.Helpful.Select(id=>M.Index[id].Name)),12,U.Soft));}
        if(later.Count>0){p.Children.Add(U.Margin(U.T("后续知识点",13,U.Ink,true),0,9,0,3));p.Children.Add(U.T(U.Join(later.Select(x=>x.Name)),12,U.Muted));}
        p.Children.Add(BookSuggestion(t,close,true));
        AddSubjectDetails(p,t,close);
        var linked=M.For(t).OrderByDescending(e=>e.State).ToList();
        if(linked.Count>0){p.Children.Add(U.Margin(U.T("关联学习记录",13,U.Ink,true),0,13,0,3));
            foreach(var e in linked){var capture=e;var b=U.Flat(e.Title+"  ·  "+Model.States[e.State]+(Model.Inherited(e,t)?"  ·  整方向同步":""),()=>{if(close!=null)close();EditEntry(capture.State,capture);},U.Aqua);b.HorizontalAlignment=HorizontalAlignment.Left;p.Children.Add(b);}}
        var add=U.Button(linked.Count==0?"加入学习计划":"添加关联记录",()=>{if(close!=null)close();PickReadingPlan(t);},true,"\uE710");add.HorizontalAlignment=HorizontalAlignment.Left;
        var actions=U.Wrap(U.Margin(add,0,0,8,0));if(close!=null)actions.Children.Add(U.Flat("定位到思维导图",()=>{close();FocusTopic(t);},U.Aqua));if(!M.Done(t))actions.Children.Add(U.Button("设为下一步",()=>{if(close!=null)close();ChooseGoal(t);}));
        actions.Children.Add(U.Flat("记录自测",()=>{if(close!=null)close();LogPractice(t);},U.Aqua));
        p.Children.Add(U.Margin(actions,0,14,0,0));
        var evidence=U.Margin(TopicEvidence(t,close),0,12,0,0);
        if(showScoreFirst)p.Children.Insert(3,evidence);
        else p.Children.Add(evidence);
        return p;
    }
    void Assessment(){
        var testButton=U.Button("知识点自测",()=>PracticeIndex(),true,"\uE9D5");testButton.IsEnabled=M.Topics.Count>0;
        Heading("能力评估","选择一个维度，查看分支得分与自测覆盖。",U.Row(U.Margin(testButton,0,0,8,0),U.Button("导出能力图",()=>Export("多维能力图",()=>Charts.Assessment(M)),false,"\uE74E")));
        ReviewReminder();
        if(selectedArea==null||!M.Areas.Contains(selectedArea))selectedArea=M.Areas[0];
        var details=U.Col();var selectors=new UniformGrid{Columns=4};Action<string,bool> select=null;
        var overview=M.AbilityAxes();
        var radar=new RadarView(new RadarChart(overview,false),axis=>select(axis.Name,true));
        var view=new Viewbox{Child=Motion.Scope(radar,overview.Count>=3),Stretch=System.Windows.Media.Stretch.Uniform,MaxHeight=328};
        var overall=Model.Overall(overview);
        var headline=U.Col(U.T("综合能力分",14,U.Soft,true),U.Margin(U.Row(U.Number(Model.Points(overall.Score),48,U.Mint),U.Margin(U.T(" / 100",13,U.Soft),4,18,0,0)),0,1,0,4),
            U.T("满分参照  ·  "+Orbit.Measure.Standard,12,U.Soft),U.Margin(U.Line(),0,12,0,10),
            U.T("自测波动范围",12,U.Lilac,true),
            U.Margin(U.Number(AssessmentFormat.Range(overall),19,U.Ink),0,3,0,5),
            U.End(U.T("自测计分覆盖",12,U.Soft),U.T(AssessmentFormat.Percent(overall.SampleCoverage),12,U.Aqua)),
            U.Margin(U.Bar(overall.SampleCoverage,U.Lilac,4),0,6,0,11),
            U.T("已学 "+overall.Completed+" / "+overall.Total+" 项    ·    自测 "+overall.Practiced+" 项",12,U.Soft),
            U.Margin(U.T("跨日复测 "+overall.Repeated+" 项    ·    先修缺口 "+overall.Gaps+" 项",12,U.Soft),0,5,0,4),
            U.T("跨学科计分 "+overall.Shared+" 项    ·    校准 "+M.Data.Measures.Count(v=>v.Current)+" / "+M.Areas.Length+" 维",12,U.Muted));
        headline.VerticalAlignment=VerticalAlignment.Center;
        var radarBody=U.Parts(view,headline,2.45,1,14);
        radarBody.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        radarBody.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        radarBody.SizeChanged+=(s,e)=>{
            bool compact=e.NewSize.Width<655;
            Grid.SetColumnSpan(view,compact?3:1);
            Grid.SetRow(headline,compact?1:0);Grid.SetColumn(headline,compact?0:2);Grid.SetColumnSpan(headline,compact?3:1);
            headline.Margin=new Thickness(compact?14:0,0,0,0);selectors.Columns=compact?2:4;
        };
        var explanation=U.Col(
            U.T("多教材增益 "+overall.Supplemented+" 项    ·    先修折减 "+overall.Discounted+" 项",13,U.Aqua,true),
            U.Margin(U.T(overall.Sampled>0?"紫色线段表示已有自测带来的分数波动。覆盖较少时，范围窄也可能是因为缺少数据。":
                "添加未校准知识点的自测后，可查看分数波动范围。",12,U.Muted),0,4,8,0));
        var links=U.End(explanation,U.Button("查看计分明细",()=>AssessmentBreakdown(null)));
        body.Children.Add(U.Card(U.Col(U.End(U.T("多维能力图",16,U.Ink,true),U.Flat("评分口径  ↗",Sources,U.Aqua)),
            radarBody,U.Margin(U.Line(),0,8,0,12),links),16));
        if(M.Data.Measures.Any(v=>!v.Current)){
            var message=U.T("满分参照已更新。旧版校准仅保留在历史中，未重新校准的知识点按学习记录与自测估分。",12,U.Soft);
            body.Children.Add(U.Margin(U.End(message,U.Flat("查看旧版校准",CalibrationHistory,U.Aqua)),0,8,0,0));
        }
        var unlinked=M.Data.Entries.Count(e=>e.Topics.Count==0&&e.State!=0);
        if(unlinked>0)body.Children.Add(U.Margin(U.T(unlinked+" 条已学或在学记录尚未关联知识点，可编辑记录补充。",12,U.Gold),0,9,0,0));
        body.Children.Add(U.Margin(U.T("维度明细",17,U.Ink,true),0,19,0,9));body.Children.Add(selectors);body.Children.Add(U.Margin(details,0,8,0,0));
        select=(area,scroll)=>{
            selectedArea=area;selectors.Children.Clear();details.Children.Clear();
            foreach(var axis in overview){string a=axis.Name;bool active=a==area;var btn=U.Button(a,()=>select(a,true));
                btn.Content=U.End(U.T(a,12,active?U.Mint:U.Soft,true),U.Margin(U.Number(Model.Points(axis.Score),13,active?U.Mint:U.Muted),5,0,0,0));btn.HorizontalContentAlignment=HorizontalAlignment.Stretch;
                btn.Background=U.B(active?"#124058":U.Field);btn.BorderBrush=U.B(active?"#387C96":U.Edge);btn.Padding=new Thickness(9,8,9,8);
                selectors.Children.Add(U.Margin(btn,0,0,6,5));}
            details.Children.Add(BranchAssessment(area));
            if(scroll){
                details.UpdateLayout();
                var target=scroller.ViewportHeight<670?(FrameworkElement)details:selectors;
                scroller.ScrollToVerticalOffset(target.TranslatePoint(new Point(0,0),body).Y+body.Margin.Top-10);
            }
        };select(selectedArea,false);
    }
    FrameworkElement BranchAssessment(string area){
        var axes=M.AbilityAxes(area);
        var group=M.Topics.Where(t=>t.Area==area).ToList();
        var dimension=M.Assess(group);
        var test=M.Data.CurrentMeasure(area);
        var actions=U.Wrap();
        if(axes.Count>0)actions.Children.Add(U.Margin(U.Button("导出分支图",()=>Export("分支能力图",()=>Charts.Assessment(M,area)),false,"\uE74E"),0,0,7,0));
        actions.Children.Add(U.Button(test==null?"录入同题校准":"编辑同题校准",()=>Calibrate(area)));
        var title=U.T(area+" · 分支能力图",17,U.Ink,true);
        var panel=U.Col(U.End(title,actions));
        if(axes.Count==0){
            panel.Children.Add(U.Margin(U.T("这一维度尚无知识点，可在路线图中添加。",13,U.Muted),0,14,0,0));
            return U.Card(panel,15);
        }
        int done=group.Count(M.Done),active=group.Count(M.Active);
        string status="维度得分 "+Model.Points(dimension.Score)+" / 100    ·    已学习 "+done+"    ·    在学 "+active+"    ·    待学 "+(group.Count-done-active);
        if(test!=null)status+="    ·    记录估分 "+Model.Points(dimension.Estimate);
        panel.Children.Add(U.Margin(U.T(status,12,U.Soft),0,6,0,4));
        if(test!=null)panel.Children.Add(U.Margin(U.T("同题校准覆盖 "+test.Topics.Count+" / "+group.Count+" 个知识点  ·  我的成绩 "+test.Own+"，"+Orbit.Measure.Standard+" 成绩 "+test.Reference+"。测评记录  "+test.Test,12,U.Muted),0,3,0,5));
        var summary=U.T("自测波动范围   "+AssessmentFormat.Range(dimension)+"    ·    自测计分覆盖 "+
            AssessmentFormat.Percent(dimension.SampleCoverage),12,U.Lilac);
        panel.Children.Add(U.Margin(U.End(summary,U.Flat("查看维度明细",()=>AssessmentBreakdown(area),U.Aqua)),0,3,0,0));
        var effects=U.T("多教材增益 "+dimension.Supplemented+" 项    ·    先修折减 "+dimension.Discounted+
            " 项    ·    跨科计分 "+dimension.Shared+" 项    ·    自测 "+dimension.Practiced+" / "+dimension.Total+" 项",12,U.Aqua);
        panel.Children.Add(U.End(effects,U.Flat("在此维度自测",()=>PracticeIndex(area),U.Aqua)));
        var radar=new RadarView(new RadarChart(axes,true),axis=>MapTo(area,axis.Name,null));
        var graph=new Viewbox{Child=Motion.Scope(radar,axes.Count>=3),Stretch=System.Windows.Media.Stretch.Uniform,MaxHeight=radar.Height,VerticalAlignment=VerticalAlignment.Center};
        var rows=U.Col();
        foreach(var axis in axes){
            var item=U.Button("查看知识树 · "+axis.Name,()=>FocusTopic(axis.Next));
            string info="已学 "+axis.Completed+" / "+axis.Total+"    ·    自测 "+axis.Practiced+"    ·    跨日 "+axis.Repeated;
            if(axis.Shared>0)info+="    ·    跨学科计分 "+axis.Shared;
            if(axis.Gaps>0||axis.Calibrated>0){
                info+="\n"+(axis.Gaps>0?"先修缺口 "+axis.Gaps+"    ":"")+(axis.Calibrated>0?"校准 "+axis.Calibrated+"    ·    记录估分 "+Model.Points(axis.Estimate):"");
            }
            if(axis.Sampled>0)info+="\n自测波动 "+AssessmentFormat.Range(axis)+"    ·    计分覆盖 "+AssessmentFormat.Percent(axis.SampleCoverage);
            var label=U.Col(U.T(axis.Name,13,U.Ink,true),U.Margin(U.T(info,11,U.Muted),0,3,0,0));
            var value=U.Row(U.Number(Model.Points(axis.Score),16,U.Mint),U.Margin(U.Icon("\uE76C",10,U.Muted),7,0,0,0));
            item.Content=U.End(label,U.Margin(value,6,0,0,0));item.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            item.Background=U.B(U.Field);item.BorderBrush=U.B(U.Edge);item.Padding=new Thickness(10,6,10,6);
            rows.Children.Add(U.Margin(item,0,0,0,4));
        }
        var content=U.Parts(graph,rows,1.65,1,14);
        content.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        content.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        content.SizeChanged+=(s,e)=>{
            bool compact=e.NewSize.Width<795;
            Grid.SetColumnSpan(graph,compact?3:1);
            Grid.SetRow(rows,compact?1:0);Grid.SetColumn(rows,compact?0:2);Grid.SetColumnSpan(rows,compact?3:1);
        };
        panel.Children.Add(U.Margin(content,0,10,0,0));
        return U.Card(panel,15);
    }
}
}
