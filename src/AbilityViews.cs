using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Orbit {
internal partial class MainWindow {
    // Paths are immutable snapshots. Returning from a knowledge map or
    // rebuilding after a save resolves them against the latest catalog.
    string[] branchPath,overviewPath;
    Action branchUp,overviewUp;
    // Show the third level for every area up front, including dynamically
    // generated groups. The shortcut and chart use the same navigation path.
    FrameworkElement GroupLinks(string area,List<AbilityAxis> groups,Action<string> select,List<Action> highlights){
        var links=U.Wrap();
        foreach(var group in groups){
            string name=group.Name;
            var title=U.T(name,12,U.Soft,true);title.MaxWidth=200;
            var score=U.Number(Model.Points(group.Score),13,U.Aqua);
            var button=U.FlatContent("直接查看 · "+area+" · "+name,()=>select(name),U.Row(title,U.Margin(score,9,0,0,0)));
            button.Padding=new Thickness(10,6,10,6);
            highlights.Add(()=>{
                bool active=selectedArea==area&&branchPath!=null&&branchPath.FirstOrDefault()==name;
                title.Foreground=U.B(active?U.Mint:U.Soft);
                button.Background=U.B(active?"#124058":U.Field);
                button.BorderBrush=U.B(active?"#388DA0":U.Edge);
            });
            links.Children.Add(U.Margin(button,0,0,6,4));
        }
        var label=U.T(area+"  ›",12,U.Aqua,true);
        label.Width=132;label.VerticalAlignment=VerticalAlignment.Top;label.Margin=new Thickness(8,7,0,0);
        var row=new DockPanel();DockPanel.SetDock(label,Dock.Left);
        row.Children.Add(label);row.Children.Add(links);
        return row;
    }
    FrameworkElement AbilityView(List<AbilityAxis> roots,string area,Action<AbilityAxis,bool> visit,Action changed=null){
        bool detail=area!=null;
        var host=U.Col();
        Action<string[],bool> show=null;
        show=(requested,scroll)=>{
            var path=new List<string>();
            var axes=roots;
            AbilityAxis parent=null;
            foreach(string key in requested??new string[0]){
                var node=axes.FirstOrDefault(a=>a.IsGroup&&a.Name==key);
                if(node==null)break;
                path.Add(key);parent=node;axes=node.Children;
            }
            Action back=null;
            if(parent!=null)back=()=>show(path.Take(path.Count-1).ToArray(),true);
            if(detail){branchPath=path.ToArray();branchUp=back;}
            else {overviewPath=path.ToArray();overviewUp=back;}
            if(changed!=null)changed();
            host.Children.Clear();
            if(parent!=null||axes.Any(a=>a.IsGroup)){
                var bar=U.Wrap();
                if(back!=null)bar.Children.Add(U.Margin(U.Flat("← 返回上一级",back,U.Aqua),0,0,7,0));
                string unit=detail?"分支":"维度";
                string title=parent==null?unit+"总览":string.Join("  /  ",path);
                bar.Children.Add(U.Margin(U.T(title,14,U.Ink,true),0,4,12,4));
                int leaves=axes.Sum(a=>a.Leaves().Count());
                string count=axes.Count==leaves?leaves+" 个"+unit:axes.Count+" 维    ·    共 "+leaves+" 个"+unit;
                string info=parent==null?"点击分组展开":("分组得分 "+Model.Points(parent.Score)+" / 100");
                bar.Children.Add(U.Margin(U.T(count+"    ·    "+info,12,U.Soft),0,5,0,4));
                host.Children.Add(U.Line());
                host.Children.Add(U.Margin(bar,0,9,0,10));
            }
            Action<AbilityAxis,bool> open=(a,fromChart)=>{
                if(a.IsGroup)show(path.Concat(new[]{a.Name}).ToArray(),true);
                else visit(a,fromChart);
            };
            var radar=new RadarView(new RadarChart(axes,detail),a=>open(a,true));
            var graph=new Viewbox{Child=Motion.Scope(radar,axes.Count>=3),Stretch=Stretch.Uniform,
                MaxHeight=detail?radar.Height*1.35:328,VerticalAlignment=VerticalAlignment.Center};
            if(detail){
                var rows=U.Col();
                foreach(var axis in axes)rows.Children.Add(AbilityRow(axis,()=>open(axis,false)));
                var content=U.Parts(graph,rows,1.65,1,14);
                content.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
                content.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
                content.SizeChanged+=(s,e)=>{
                    bool compact=e.NewSize.Width<795;
                    Grid.SetColumnSpan(graph,compact?3:1);
                    Grid.SetRow(rows,compact?1:0);Grid.SetColumn(rows,compact?0:2);Grid.SetColumnSpan(rows,compact?3:1);
                };
                host.Children.Add(content);
            }else host.Children.Add(graph);
            if(scroll){
                host.UpdateLayout();
                double top=host.TranslatePoint(new Point(0,0),body).Y+body.Margin.Top;
                if(top<scroller.VerticalOffset||top+graph.ActualHeight+52>scroller.VerticalOffset+scroller.ViewportHeight)
                    scroller.ScrollToVerticalOffset(Math.Max(0,top-12));
            }
        };
        show(detail?branchPath:overviewPath,false);
        return host;
    }
    static FrameworkElement AbilityRow(AbilityAxis axis,Action open){
        var item=U.Button((axis.IsGroup?"展开分组 · ":"查看知识树 · ")+axis.Name,open);
        string info="已学 "+axis.Completed+" / "+axis.Total+"    ·    自测 "+axis.Practiced+"    ·    跨日 "+axis.Repeated;
        if(axis.Shared>0)info+="    ·    跨学科计分 "+axis.Shared;
        if(axis.Gaps>0||axis.Calibrated>0){
            info+="\n"+(axis.Gaps>0?"先修缺口 "+axis.Gaps+"    ":"")+(axis.Calibrated>0?"校准 "+axis.Calibrated+"    ·    记录估分 "+Model.Points(axis.Estimate):"");
        }
        if(axis.Sampled>0)info+=(axis.Gaps>0||axis.Calibrated>0?"    ·    ":"\n")+"计分覆盖 "+AssessmentFormat.Percent(axis.SampleCoverage);
        FrameworkElement name=U.T(axis.Name,13,U.Ink,true);
        if(axis.IsGroup)name=U.End(name,U.Margin(U.Pill(axis.Leaves().Count()+" 个分支"),6,0,4,0));
        var label=U.Col(name,U.Margin(U.T(info,11,U.Muted),0,3,0,0));
        var value=U.Row(U.Number(Model.Points(axis.Score),16,U.Mint),U.Margin(U.Icon("\uE76C",10,axis.IsGroup?U.Aqua:U.Muted),7,0,0,0));
        item.Content=U.End(label,U.Margin(value,6,0,0,0));item.HorizontalContentAlignment=HorizontalAlignment.Stretch;
        item.Background=U.B(axis.IsGroup?"#0D2B3D":U.Field);item.BorderBrush=U.B(axis.IsGroup?"#265269":U.Edge);item.Padding=new Thickness(10,6,10,6);
        return U.Margin(item,0,0,0,4);
    }
}
}
