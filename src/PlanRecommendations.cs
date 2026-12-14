using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;

namespace Orbit {
internal partial class MainWindow {
    void FullRecommendations(){
        Remember();roadTab=1;normalizedRecommendations=false;
        NavigateCore("路线图");
    }
    void AddPlanRecommendations(StackPanel panel){
        var planner=M.Planner;
        var board=planner.Board();
        panel.Margin=new Thickness(0,16,0,12);
        body.Children.Add(panel);
        var heading=U.Row(U.T("下一步推荐",19,U.Ink,true),U.Margin(U.Pill("独立推荐度",U.Aqua,"#123446"),10,0,0,0));
        var all=U.Flat("查看完整推荐  →",FullRecommendations,U.Mint);
        panel.Children.Add(U.End(heading,all));
        if(board.Count==0){
            panel.Children.Add(U.Margin(U.T(M.Topics.Count==0?"添加知识点后即可生成推荐。":"当前目录已学完，可在能力评估中查看复习建议。",13,U.Soft),0,8,0,0));
            return;
        }
        string hint=planner.FocusId==null?"综合先修、进度和学科权重排序":"已按目标「"+M.Index[planner.FocusId].Name+"」调整";
        panel.Children.Add(U.Margin(U.T(hint+"。点击知识点或教材查看详情。",12,U.Soft),0,4,0,11));
        var rows=U.Col();
        int rank=0;
        foreach(var d in board){
            if(rank!=0)rows.Children.Add(U.Line());
            rows.Children.Add(RecommendationLine(d,++rank,planner.FocusId==d.Target.Id));
        }
        panel.Children.Add(U.Card(rows,0,"#0C1D31",U.Edge,10));
    }
    FrameworkElement RecommendationLine(Direction direction,int rank,bool selected){
        var t=direction.Target;
        string color=direction.Ready?U.Mint:U.Gold;
        var num=U.Number(rank.ToString("00"),16,U.Muted);
        var topic=U.FlatContent("查看推荐知识点 "+t.Name,()=>TopicDialog(t),SingleLine(t.Name,14,U.Ink,true));
        topic.ToolTip=t.Name+" · "+Difficulty(t.Level)+" · 查看知识点";
        var book=ReadingList.For(M,t).First();
        var bookTitle=SingleLine(book.Subject+"   ·   "+book.Title,12,U.Aqua,false);
        var read=U.FlatContent("推荐读物 "+book.Title,()=>TextbookDetails(book,t),bookTitle);
        read.ToolTip=book.Citation+"\n查看教材详情";
        foreach(var button in new[]{topic,read}){
            button.Padding=new Thickness(0,1,0,1);button.HorizontalContentAlignment=HorizontalAlignment.Left;
        }
        FrameworkElement next;
        if(!direction.Ready&&direction.FirstStep!=null){
            var first=direction.FirstStep;
            var start=U.FlatContent("先学 "+first.Name,()=>FocusTopic(first),SingleLine("先学 "+first.Name+"  ↗",12,U.Gold,false));
            start.ToolTip="尚缺 "+direction.Missing.Count+" 项先修，点击定位到「"+first.Name+"」";
            start.HorizontalContentAlignment=HorizontalAlignment.Left;start.Padding=new Thickness(0,1,0,1);
            next=start;
        }else{
            next=U.T(M.Active(t)?"在学 "+Model.Percent(M.Progress(t)):"先修已就绪",12,U.Mint);
        }
        var info=U.Col(topic,read);
        var level=U.Margin(U.T(Difficulty(t.Level),11,U.Muted),0,4,0,0);
        var readiness=U.Col(next,level);
        readiness.VerticalAlignment=VerticalAlignment.Center;
        var columns=U.Parts(info,readiness,2.1,1,15);
        var score=U.Number(direction.Percent(false,true),16,color);
        var meter=U.Col(score,U.Margin(U.Bar(direction.PlanFit/100,color,4),0,4,0,0));meter.Width=78;
        var choose=U.Flat(selected?"当前目标":"设为下一步",()=>ChooseGoal(t),selected?U.Mint:U.Aqua);
        choose.IsEnabled=!selected;
        AutomationProperties.SetHelpText(choose,t.Name+" "+score.Text);
        var right=U.Row(meter,U.Margin(choose,12,0,0,0));
        var line=new Grid();
        line.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(35)});
        line.ColumnDefinitions.Add(new ColumnDefinition());
        var content=U.End(columns,U.Margin(right,14,0,0,0));
        Grid.SetColumn(content,1);line.Children.Add(num);line.Children.Add(content);
        columns.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        columns.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        bool narrow=false;
        line.SizeChanged+=(s,e)=>{
            bool small=e.NewSize.Width<740;
            if(narrow==small)return;
            narrow=small;
            Grid.SetColumnSpan(info,small?3:1);
            Grid.SetRow(readiness,small?1:0);
            Grid.SetColumn(readiness,small?0:2);
            Grid.SetColumnSpan(readiness,small?3:1);
            level.Visibility=small?Visibility.Collapsed:Visibility.Visible;
            readiness.Margin=new Thickness(0,small?3:0,0,0);
        };
        AutomationProperties.SetAutomationId(line,"Recommendation:"+t.Id);
        return U.Margin(line,15,8,11,8);
    }
}
}
