using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Orbit {
internal partial class MainWindow {
    static string SubjectColor(Model m){
        return m.Data.Custom?"#FFCB84":m.Data.IsMath?"#B7A1FF":m.Data.IsPhysics?"#58E2B9":"#56DCFF";
    }
    static string SubjectLabel(Profile p,bool compact){
        return compact&&!p.M.Data.Custom&&p.M.Data.Curriculum==CurriculumKind.Computing?"计算机与 AI":p.DisplayName;
    }
    static TextBlock SingleLine(string value,double size,string color,bool bold=false){
        var text=U.T(value,size,color,bold);
        text.TextWrapping=TextWrapping.NoWrap;text.TextTrimming=TextTrimming.CharacterEllipsis;
        return text;
    }
    static Border Dot(string color,double diameter=6){
        return new Border{Width=diameter,Height=diameter,CornerRadius=new CornerRadius(diameter),Background=U.B(color),VerticalAlignment=VerticalAlignment.Center};
    }
    static Border TagLabel(string label,string color,bool status=false){
        var value=U.T(label,12,color,true);
        var chip=U.Card(status?(UIElement)U.Row(U.Margin(Dot(color),0,0,7,0),value):value,0,"#18"+color.Substring(1),"#00FFFFFF",status?14:5);
        chip.Padding=new Thickness(9,4,9,4);chip.HorizontalAlignment=HorizontalAlignment.Left;chip.VerticalAlignment=VerticalAlignment.Center;
        return chip;
    }
    static Path Symbol(string data,string color,double pen){
        var geo=Geometry.Parse(data);geo.Freeze();
        return new Path{Data=geo,Stroke=U.B(color),StrokeThickness=pen,StrokeLineJoin=PenLineJoin.Round,
            StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,IsHitTestVisible=false};
    }
    // Line icons use the same color as the corresponding subject in the list.
    static FrameworkElement SubjectMark(Model m){
        string color=SubjectColor(m);
        var plane=new Canvas{Width=28,Height=28};
        if(m.Data.IsPhysics){
            foreach(double angle in new[]{0.0,60,120}){
                var ring=new Ellipse{Width=26,Height=10,Stroke=U.B(color),StrokeThickness=1.4,RenderTransform=new RotateTransform(angle,13,5)};
                Canvas.SetLeft(ring,1);Canvas.SetTop(ring,9);plane.Children.Add(ring);
            }
            var center=Dot(color,4);Canvas.SetLeft(center,12);Canvas.SetTop(center,12);plane.Children.Add(center);
        }else{
            string data=m.Data.IsMath?"M 3,18 L 8,18 13,24 20,5 26,5 M 17,21 L 25,12 M 18,12 L 25,21"
                :m.Data.Custom?"M 2,9 L 14,3 26,9 14,15 Z M 2,14 L 14,20 26,14 M 2,19 L 14,25 26,19"
                :"M 6,6 H 22 V 22 H 6 Z M 10,10 H 18 V 18 H 10 Z M 10,3 V 6 M 14,3 V 6 M 18,3 V 6 M 10,22 V 25 M 14,22 V 25 M 18,22 V 25 M 3,10 H 6 M 3,14 H 6 M 3,18 H 6 M 22,10 H 25 M 22,14 H 25 M 22,18 H 25";
            plane.Children.Add(Symbol(data,color,1.65));
        }
        var tile=U.Card(plane,5,"#18"+color.Substring(1),"#30"+color.Substring(1),10);
        return new Viewbox{Child=tile,Width=36,Height=36,VerticalAlignment=VerticalAlignment.Center};
    }
    static Button Metric(SharingSummary summary,Profile p,int index,int mode,string hint){
        int number=summary.Count(p.M,mode);
        var caption=summary.Mode.Items[mode].ToString();
        var accent=SubjectColor(p.M);
        var value=U.Number(number.ToString(),24,number==0?U.Muted:mode==SharingSummary.Improved?accent:U.Ink);
        var title=U.T(caption,12,U.Soft);
        title.TextAlignment=value.TextAlignment=TextAlignment.Center;
        var button=U.FlatContent(p.DisplayName+" · "+caption,()=>summary.Select(index,mode),
            U.Col(value,U.Margin(title,0,2,0,0)));
        button.Padding=new Thickness(0,3,0,3);
        button.ToolTip=hint+"，共 "+number+" 项。点击筛选相关来源。";
        AutomationProperties.SetHelpText(button,caption+" "+number+" 项");
        Action selected=()=>{
            bool active=summary.Scope.SelectedIndex==index&&summary.Mode.SelectedIndex==mode;
            button.Background=active?U.B("#1E"+accent.Substring(1)):Brushes.Transparent;
            title.Foreground=U.B(active?accent:U.Soft);
        };
        summary.Mode.SelectionChanged+=(s,e)=>selected();
        summary.Scope.SelectionChanged+=(s,e)=>selected();selected();
        button.SizeChanged+=(s,e)=>{
            if(!e.WidthChanged)return;
            value.FontSize=e.NewSize.Width<72?21:24;title.FontSize=e.NewSize.Width<72?11:12;
        };
        return button;
    }
    FrameworkElement SubjectSummary(Profile profile,int index,SharingSummary summary){
        var model=profile.M;
        string accent=SubjectColor(model),rgb=accent.Substring(1);
        var mark=SubjectMark(model);
        var label=SingleLine(profile.DisplayName,15,U.Ink,true);
        var heading=new DockPanel();
        heading.Children.Add(U.Margin(mark,0,0,9,0));heading.Children.Add(label);
        var filter=U.FlatContent("筛选接收学科 "+profile.DisplayName,()=>summary.Select(index,0),heading);
        filter.HorizontalContentAlignment=HorizontalAlignment.Stretch;
        filter.Padding=new Thickness(2,0,0,0);
        var evalLabel=U.Margin(U.T("评估",12,accent),0,0,5,0);
        var eval=U.FlatContent("查看评估  →",()=>OpenSubject(profile,"能力评估"),U.Row(evalLabel,U.Icon("\uE8A7",13,accent)));
        eval.Padding=new Thickness(5);
        eval.ToolTip="查看"+profile.DisplayName+"能力评估";AutomationProperties.SetHelpText(eval,profile.DisplayName);
        var stats=new UniformGrid{Columns=3};
        stats.Children.Add(Metric(summary,profile,index,SharingSummary.Improved,"因其他学科的学习记录而提高进度的知识点"));
        stats.Children.Add(Metric(summary,profile,index,SharingSummary.Completed,"通过同步达到已学状态的知识点"));
        stats.Children.Add(Metric(summary,profile,index,SharingSummary.Assessed,"评估中实际采用其他学科学习证据的知识点"));
        var metrics=new Grid();metrics.Children.Add(stats);
        var separators=new UniformGrid{Columns=3,IsHitTestVisible=false};
        for(int i=0;i<3;i++)separators.Children.Add(new Border{BorderThickness=new Thickness(i==0?0:1,0,0,0),
            BorderBrush=U.B("#41567793"),Margin=new Thickness(0,9,0,7)});
        metrics.Children.Add(separators);
        var surface=U.Card(U.Col(U.End(filter,eval),U.Margin(metrics,0,8,0,0)),0);
        var tint=U.B(accent).Color;
        var gradient=new LinearGradientBrush(new GradientStopCollection{
            new GradientStop(Color.FromRgb((byte)(tint.R*.13+10),(byte)(tint.G*.13+22),(byte)(tint.B*.13+40)),0),
            new GradientStop(U.B("#10273D").Color,.56),new GradientStop(U.B("#0B1B30").Color,1)
        },40);
        gradient.Freeze();surface.Background=gradient;
        Action selected=()=>{
            bool chosen=summary.Scope.SelectedIndex==index;
            surface.BorderBrush=U.B(chosen?accent:"#48"+rgb);
            label.Foreground=chosen?U.B(accent):U.B(U.Ink);
            filter.ToolTip=(chosen?"查看全部接收关联 · ":"筛选接收学科 · ")+profile.DisplayName;
        };
        summary.Scope.SelectionChanged+=(s,e)=>selected();selected();
        surface.SizeChanged+=(s,e)=>{
            if(!e.WidthChanged)return;
            bool small=e.NewSize.Width<267;
            label.Text=SubjectLabel(profile,small);label.FontSize=small?14:15;
            mark.Width=mark.Height=small?26:36;
            surface.Padding=small?new Thickness(6,10,6,7):new Thickness(12,13,12,10);
            evalLabel.Visibility=e.NewSize.Width>=297?Visibility.Visible:Visibility.Collapsed;
        };
        return U.Margin(surface,5,0,5,10);
    }
    void SharingOverview(Panel host,SharingSummary projection){
        bool paused=sharingSettings.Paused;
        var toggle=U.Button(paused?"恢复同步":"暂停同步",async ()=>{
            var next=sharingSettings.Copy();next.Paused=!paused;
            if(await StoreSharingAsync(next)){Render();Toast(next.Paused?"已恢复各学科独立计算。":"已按各学科当前记录重新计算。");}
        },false,paused?"\uE768":"\uE769");
        var create=U.Button("添加关联",NewSubjectLink,true,"\uE710");
        create.IsEnabled=toggle.IsEnabled=sharingError==null;
        var status=TagLabel(paused?"同步已暂停":"本机同步中",paused?U.Gold:"#61E3BD",true);
        var title=U.Row(U.T("跨学科同步",27,U.Ink,true),U.Margin(status,13,0,0,0));
        var actions=U.Row(toggle,U.Margin(create,9,0,0,0));
        var titleBar=U.End(title,actions);
        host.Children.Add(titleBar);
        var summary=U.T(profiles.Count+" 门学科   ·   "+sharing.BuiltInPairs+" 对内置关联   ·   "+sharingSettings.Links.Count+" 条自定义关联",13,U.Soft);
        var help=U.FlatContent("同步规则",SharingHelp,U.Row(U.Icon("\uE946",12,U.Aqua),U.Margin(U.T("同步规则",12,U.Aqua),5,0,0,0)));
        help.Padding=new Thickness(4,2,4,2);
        var subjects=new UniformGrid{Columns=Math.Max(1,profiles.Count),Margin=new Thickness(-5,0,-5,4)};
        Action fold=null;
        var collapse=U.FlatContent("收起概览",()=>{sharingView.Folded=!sharingView.Folded;fold();},null);
        fold=()=>{
            subjects.Visibility=sharingView.Folded?Visibility.Collapsed:Visibility.Visible;
            string text=sharingView.Folded?"展开概览":"收起概览";
            collapse.Content=U.Row(U.T(text,12,U.Soft),U.Margin(U.Icon(sharingView.Folded?"\uE70D":"\uE70E",10,U.Soft),6,2,0,0));
            AutomationProperties.SetName(collapse,text);
        };
        fold();
        collapse.Padding=new Thickness(5,2,2,2);
        var hint=U.Margin(U.T("点击学科名或数字筛选关联",12,U.Muted),0,0,16,0);
        titleBar.SizeChanged+=(s,e)=>hint.Visibility=e.NewSize.Width>=735?Visibility.Visible:Visibility.Collapsed;
        host.Children.Add(U.Margin(U.End(U.Wrap(summary,U.Margin(help,12,0,0,0)),U.Row(hint,collapse)),0,5,0,16));
        if(sharingError!=null)host.Children.Add(U.Margin(U.T(sharingError,13,U.Gold),0,0,0,12));
        else if(paused)host.Children.Add(U.Margin(U.T("各学科正在独立计算。展开关联可预览来源记录，恢复同步后重新计入进度和评估。",13,U.Gold),0,0,0,12));
        for(int i=0;i<profiles.Count;i++)subjects.Children.Add(SubjectSummary(profiles[i],i+1,projection));
        subjects.SizeChanged+=(s,e)=>{
            if(!e.WidthChanged)return;
            int max=e.NewSize.Width<520?2:e.NewSize.Width<920?3:e.NewSize.Width<1300?4:5;
            int rows=(profiles.Count+max-1)/max;
            subjects.Columns=(profiles.Count+rows-1)/rows;
        };
        host.Children.Add(subjects);
    }
    void SharingHelp(){
        var d=new FormWindow(this,"同步规则","只在这台电脑上计算。书籍、页码、笔记和自测明细保留在原学科。",600,565,"关闭");
        d.Fields.Children.Add(U.T("点击概览数字可筛选对应来源。概览按接收知识点去重，列表按关联方向分组，同一知识点可能有多组来源。进度提升包含同步完成，计入评估只统计实际采用的跨学科证据。",13,U.Soft));
        foreach(var kind in new[]{TransferKind.Equivalent,TransferKind.Bundle,TransferKind.Overview,TransferKind.Foundation}){
            var sample=new Connection{Kind=kind};
            d.Fields.Children.Add(U.Margin(TagLabel(sample.Label,RelationColor(kind)),0,15,0,5));
            d.Fields.Children.Add(U.T(SharingRule(kind),13,U.Soft));
        }
        d.Fields.Children.Add(U.Margin(U.T("同一接收知识点有多个来源时，进度取较高值。只有原始记录能作为来源，已同步的进度不会再次转发。",13,U.Aqua),0,16,0,0));
        d.ShowDialog();
    }
    static string RelationColor(TransferKind kind){
        return kind==TransferKind.Equivalent?"#64E5C0":kind==TransferKind.Bundle?"#6BDDFF":kind==TransferKind.Overview?"#C0ACFF":"#F7C887";
    }
    static string SharingRule(TransferKind kind){
        switch(kind){
            case TransferKind.Bundle:return "取来源各项进度的平均值，全部学完才同步完成。";
            case TransferKind.Overview:return "概览进度按一半折算，最多计入 50%，不会直接标记为已学。";
            case TransferKind.Foundation:return "仅用于学习推荐。基础熟悉度由 45% 阅读进度和 55% 学习证据组成，不增加接收方进度。";
            default:return "同一知识点按来源进度同步，接收学科保留较高的进度。";
        }
    }

    // Header and rows share the same column widths. In a narrow window put the
    // type and amount on the next line, leaving both knowledge points visible.
    static Grid LinkGrid(FrameworkElement from,FrameworkElement arrow,FrameworkElement to,
        FrameworkElement relation,FrameworkElement amount,FrameworkElement more,bool header=false){
        var grid=new Grid{Margin=new Thickness(16,9,12,9)};
        grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        var star=new GridLength(1,GridUnitType.Star);
        var progress=new GridLength(.55,GridUnitType.Star);
        foreach(var width in new[]{star,new GridLength(50),star,new GridLength(105),progress,new GridLength(66)})
            grid.ColumnDefinitions.Add(new ColumnDefinition{Width=width});
        var track=grid.ColumnDefinitions[4];track.MinWidth=140;track.MaxWidth=226;
        var cells=new[]{from,arrow,to,relation,amount,more};
        for(int i=0;i<cells.Length;i++){
            Grid.SetColumn(cells[i],i);grid.Children.Add(cells[i]);
        }
        if(!header)grid.MinHeight=43;
        relation.Margin=amount.Margin=new Thickness(14,0,0,0);
        // Let Grid allocate the flexible columns. Move cells only at a breakpoint.
        bool narrow=false;
        grid.SizeChanged+=(s,e)=>{
            if(!e.WidthChanged)return;
            bool small=e.NewSize.Width<715;
            grid.ColumnDefinitions[1].Width=new GridLength(small?34:e.NewSize.Width>1060?76:50);
            if(small==narrow)return;
            narrow=small;
            if(!header)grid.MinHeight=small?0:43;
            grid.ColumnDefinitions[3].Width=new GridLength(small?0:105);
            track.MinWidth=small?0:140;
            track.Width=small?new GridLength(0):progress;
            foreach(var value in new[]{relation,amount}){
                value.Visibility=small&&header?Visibility.Collapsed:Visibility.Visible;
                Grid.SetRow(value,small?1:0);
                Grid.SetColumn(value,small?(value==relation?0:2):(value==relation?3:4));
                value.Margin=new Thickness(small?0:14,small?8:0,0,0);
            }
        };
        return grid;
    }
    static FrameworkElement LinkHeading(){
        var arrow=U.Icon("\uE72A",13,U.Muted);arrow.HorizontalAlignment=HorizontalAlignment.Center;
        var more=U.T("详情",12,U.Muted);more.HorizontalAlignment=HorizontalAlignment.Center;
        return new Border{Background=U.B("#11263E"),CornerRadius=new CornerRadius(10,10,0,0),
            Child=LinkGrid(U.T("来源知识点",12,U.Soft,true),arrow,U.T("接收知识点",12,U.Soft,true),
                U.T("关联方式",12,U.Soft,true),U.T("同步进度",12,U.Soft,true),more,true)};
    }
    static FrameworkElement FlowArrow(Connection c){
        var plane=new Canvas{Width=28,Height=16,IsHitTestVisible=false};
        var path=Symbol("M 3,8 H 25 M 20,3 L 25,8 20,13",U.Muted,1.5);
        var gradient=new LinearGradientBrush(U.B(SubjectColor(c.Source)).Color,U.B(SubjectColor(c.Destination)).Color,0);
        gradient.Freeze();path.Stroke=gradient;plane.Children.Add(path);
        var start=Dot(SubjectColor(c.Source),5);
        Canvas.SetLeft(start,1);Canvas.SetTop(start,5.5);plane.Children.Add(start);
        plane.HorizontalAlignment=HorizontalAlignment.Center;plane.VerticalAlignment=VerticalAlignment.Center;
        plane.Opacity=c.Disabled?.42:1;
        return plane;
    }
    FrameworkElement LinkPoint(Model model,Topic topic,bool source){
        var profile=OwnerOf(model);
        string state=source?LocalLabel(model,topic):model.Status(topic);
        var title=SingleLine(topic.Name,14,U.Ink,true);
        var label=SingleLine(profile.DisplayName,12,SubjectColor(model));
        var jump=Visit(model,topic,topic.Name+"   ·   "+state,content:U.Col(title,U.Margin(label,0,3,0,0)));
        jump.ToolTip=topic.Name+"\n"+profile.DisplayName+"  ·  "+state+"\n打开思维导图";
        jump.Padding=new Thickness(2,1,2,1);
        jump.HorizontalContentAlignment=jump.HorizontalAlignment=HorizontalAlignment.Stretch;
        return jump;
    }
    FrameworkElement LinkProgress(Connection c){
        if(c.Disabled||sharingSettings.Paused){
            var state=U.T(c.Disabled?"已停用":"同步已暂停",12,U.Gold);
            state.ToolTip="展开详情可预览来源进度";return state;
        }
        if(c.Kind==TransferKind.Foundation){
            var hint=U.T("仅用于推荐",12,U.Soft);
            hint.ToolTip="基础熟悉度 "+Model.Percent(c.Familiarity)+"，不计入学习进度";
            return hint;
        }
        var color=c.Completed?"#54E1AC":c.Coverage>0?U.Mint:U.Muted;
        var percent=U.Number(Model.Percent(c.Coverage),14,color);
        percent.MinWidth=54;percent.TextAlignment=TextAlignment.Right;percent.TextWrapping=TextWrapping.NoWrap;
        var bar=U.Bar(c.Coverage,color,5);bar.VerticalAlignment=VerticalAlignment.Center;
        var value=U.End(bar,U.Margin(percent,4,0,0,0));
        value.VerticalAlignment=VerticalAlignment.Center;
        value.ToolTip=TransferText(c)+"\n接收方当前状态  ·  "+c.Destination.Status(c.Target);
        return value;
    }
    FrameworkElement ConnectionDetails(Connection c){
        var from=U.Col(U.T("来源  ·  "+OwnerOf(c.Source).DisplayName+"  /  "+c.Inputs.Length+" 项",12,U.Soft,true));
        foreach(var t in c.Inputs)from.Children.Add(Visit(c.Source,t,t.Name+"   ·   "+LocalLabel(c.Source,t)));
        SourceRecords(from,new[]{c},3);
        var to=U.Col(U.T("接收  ·  "+OwnerOf(c.Destination).DisplayName,12,U.Soft,true),
            Visit(c.Destination,c.Target,c.Target.Name+"   ·   "+c.Destination.Status(c.Target)),
            U.Margin(U.T((c.Disabled||sharingSettings.Paused?"预览  ·  ":"")+TransferText(c),13,U.Ink,true),0,4,0,4),
            U.T(SharingRule(c.Kind),12,U.Soft));
        if(c.Evidence>0)to.Children.Add(U.Margin(U.T("折算证据 "+Model.Percent(c.Evidence)+"，与本学科阅读证据取较高值。",12,U.Soft),0,4,0,0));
        var action=c.Manual!=null?U.Flat("解除关联",()=>RemoveLink(c.Manual),U.Gold):
            U.Flat(c.Disabled?"启用此方向":"停用此方向",()=>ToggleConnection(c),c.Disabled?U.Mint:U.Gold);
        action.IsEnabled=sharingError==null;
        var columns=U.Parts(from,to,1,1,30);
        var divider=new Border{Width=1,Background=U.B(U.Edge)};
        Grid.SetColumn(divider,1);columns.Children.Add(divider);
        string context=c.Manual==null?"内置关联  ·  开关只影响此方向":c.Manual.Equivalent?"自定义关联  ·  解除后停止双向同步":"自定义关联  ·  仅影响推荐";
        var foot=U.End(U.T(context,12,U.Muted),action);
        return new Border{Padding=new Thickness(18,14,14,7),Background=U.B("#0A1B2E"),
            BorderBrush=U.B("#28506B"),BorderThickness=new Thickness(0,1,0,0),
            Child=U.Col(columns,U.Margin(U.Line(),0,10,0,3),foot)};
    }
    FrameworkElement ConnectionRow(Connection c,HashSet<Topic> hits,SharingFilter view,List<Action> refresh){
        // IDs are scoped by subject for custom libraries that share a topic ID.
        string key=OwnerOf(c.Source).Key+"|"+OwnerOf(c.Destination).Key+"|"+c.Rule;
        var primary=hits==null?c.Inputs[0]:c.Inputs.FirstOrDefault(hits.Contains)??c.Inputs[0];
        var left=LinkPoint(c.Source,primary,true);
        var detail=new ContentControl{HorizontalContentAlignment=HorizontalAlignment.Stretch};
        Action expand=null;
        var more=U.FlatContent("展开详情",()=>expand(),null);
        more.Padding=new Thickness(7,7,7,7);
        more.HorizontalAlignment=HorizontalAlignment.Center;
        AutomationProperties.SetHelpText(more,primary.Name+" → "+c.Target.Name);
        var right=LinkPoint(c.Destination,c.Target,false);
        var row=U.Col();
        var section=new Border{Child=row,Tag=c,CornerRadius=new CornerRadius(0,0,8,8)};
        AutomationProperties.SetAutomationId(section,"SubjectConnection");
        expand=()=>{
            view.Expanded=view.Expanded==key?null:key;
            foreach(var update in refresh)update();
            if(view.Expanded==key)Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded,new Action(()=>{
                if(view.Expanded==key&&body.IsAncestorOf(section))section.BringIntoView();
            }));
        };
        if(c.Inputs.Length>1){
            var extra=U.FlatContent("查看全部 "+c.Inputs.Length+" 项来源",expand,U.T("+"+(c.Inputs.Length-1),11,U.Aqua,true));
            extra.Background=U.B("#15364B");extra.Padding=new Thickness(6,2,6,2);
            extra.ToolTip="还有 "+(c.Inputs.Length-1)+" 项来源，点击查看全部";
            left=U.End(left,U.Margin(extra,3,0,0,0));
        }
        var method=TagLabel(c.Manual==null?c.Label:c.Manual.Equivalent?"自定双向":"自定辅助",RelationColor(c.Kind));
        method.ToolTip=(c.Manual==null?"":c.Label+"  ·  ")+SharingRule(c.Kind);
        var line=LinkGrid(left,FlowArrow(c),right,method,LinkProgress(c),more);
        row.Children.Add(line);row.Children.Add(detail);
        Action paint=()=>section.Background=view.Expanded==key?U.B("#102C43"):section.IsMouseOver?U.B("#112840"):Brushes.Transparent;
        section.MouseEnter+=(s,e)=>paint();section.MouseLeave+=(s,e)=>paint();
        bool? last=null;
        Action updateRow=()=>{
            bool open=view.Expanded==key;
            if(last==open)return;
            last=open;
            more.Content=U.Row(U.T(open?"收起":"展开",12,open?U.Mint:U.Soft),U.Margin(U.Icon(open?"\uE70E":"\uE70D",10,U.Aqua),5,1,0,0));
            AutomationProperties.SetName(more,open?"收起详情":"展开详情");
            detail.Content=open?ConnectionDetails(c):null;
            detail.Visibility=open?Visibility.Visible:Visibility.Collapsed;
            paint();
        };
        refresh.Add(updateRow);updateRow();
        return section;
    }
}
}
