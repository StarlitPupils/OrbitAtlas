using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
#if !STUDIO
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
#endif

namespace Orbit {
internal enum NodeKind { Subject, Area, Branch, Topic }
internal class MapNode {
    public NodeKind Kind;
    public string Title, Caption, Area, Branch, Id, Color=U.Aqua;
    public double X,Y,Width=212,Height=66;
    public bool Center;
}
internal class MapEdge {
    public MapNode From, To;
    public bool Dashed;
    public Point Start {get{return new Point(From.X+(To.X>=From.X?From.Width:0),From.Y+From.Height/2);}}
    public Point End {get{return new Point(To.X+(To.X>=From.X?0:To.Width),To.Y+To.Height/2);}}
}
internal sealed class MindMap {
    public double Width=804,Height;
    public readonly List<MapNode> Nodes=new List<MapNode>();
    public readonly List<MapEdge> Edges=new List<MapEdge>();
    static MapNode PointNode(Model m,Topic t,string caption){
        return new MapNode{Kind=NodeKind.Topic,Area=t.Area,Branch=t.Branch,Id=t.Id,Title=t.Name,
            Caption=caption+"   ·   L"+t.Level+"   ·   "+m.Status(t)};
    }
    static MapNode Group(NodeKind kind,string title,string caption,string area=null,string branch=null){
        return new MapNode{Kind=kind,Title=title,Caption=caption,Area=area,Branch=branch};
    }
    static string Coverage(Model m,List<Topic> topics){return topics.Count(m.Done)+" / "+topics.Count+" 项已学";}
    public static MindMap Around(Model m,string area,string branch,string id){
        var left=new List<MapNode>();var right=new List<MapNode>();
        var children=new List<MapNode>();MapNode root;
        if(id!=null&&m.Index.ContainsKey(id)){
            var t=m.Index[id];root=PointNode(m,t,"知识点");
            left.AddRange(t.Needs.Select(n=>PointNode(m,m.Index[n],"必要先修")));
            foreach(string n in t.Helpful){var node=PointNode(m,m.Index[n],"辅助知识");node.Color="#C5B7FC";right.Add(node);}
            right.AddRange(m.Topics.Where(n=>n.Needs.Contains(t.Id)).Select(n=>PointNode(m,n,"后续应用")));
        }else if(area==null){
            root=Group(NodeKind.Subject,m.Data.Name,"学科全景  ·  "+m.Topics.Count+" 个知识点");
            foreach(var a in m.Areas)children.Add(Group(NodeKind.Area,a,Coverage(m,m.Topics.Where(t=>t.Area==a).ToList()),a));
        }else if(branch==null){
            root=Group(NodeKind.Area,area,"专业维度");
            foreach(var group in m.Topics.Where(t=>t.Area==area).GroupBy(t=>t.Branch))
                children.Add(Group(NodeKind.Branch,group.Key,Coverage(m,group.ToList()),area,group.Key));
        }else{
            root=Group(NodeKind.Branch,branch,area,area,branch);
            children.AddRange(m.Topics.Where(t=>t.Area==area&&t.Branch==branch).Select(t=>PointNode(m,t,"知识点")));
        }
        for(int i=0;i<children.Count;i++)(i%2==0?left:right).Add(children[i]);
        var map=new MindMap();
        root.Center=true;root.Width=202;root.Height=74;map.Nodes.Add(root);
        map.left=left;map.right=right;
        foreach(var n in left.Concat(right)){map.Nodes.Add(n);map.Edges.Add(new MapEdge{From=root,To=n,Dashed=n.Caption.StartsWith("辅助知识")});}
        map.Arrange(804,272);
        return map;
    }
    List<MapNode> left,right;
    public double MinHeight {get{return Math.Max(160,Math.Max(left.Count,right.Count)*60+16);}}
    public void Arrange(double width,double height){
        Width=Math.Max(510,width);Height=Math.Max(MinHeight,height);
        var root=Nodes[0];
        root.Width=Math.Min(242,Width*.25);root.X=(Width-root.Width)/2;root.Y=(Height-root.Height)/2;
        for(int side=0;side<2;side++){
            var nodes=side==0?left:right;
            for(int i=0;i<nodes.Count;i++){
                var n=nodes[i];n.Height=Math.Min(66,(Height-16)/nodes.Count-6);n.Width=Math.Min(274,Width*.27);double inset=Width*.035;
                n.X=side==0?inset:Width-inset-n.Width;n.Y=(i+.5)*(Height-16)/nodes.Count+8-n.Height/2;
            }
        }
    }
    public static MindMap Complete(Model m){
        var map=new MindMap{Width=1450};double y=18;
        var root=Group(NodeKind.Subject,m.Data.Name,"学科  ·  "+m.Topics.Count+" 个知识点");root.X=20;root.Center=true;map.Nodes.Add(root);
        foreach(string a in m.Areas){
            var area=Group(NodeKind.Area,a,"专业维度",a);area.X=344;map.Nodes.Add(area);map.Edges.Add(new MapEdge{From=root,To=area});
            double start=y;
            foreach(var family in m.Topics.Where(t=>t.Area==a).GroupBy(t=>t.Branch)){
                var branch=Group(NodeKind.Branch,family.Key,Coverage(m,family.ToList()),a,family.Key);branch.X=684;branch.Width=246;
                map.Nodes.Add(branch);map.Edges.Add(new MapEdge{From=area,To=branch});
                double first=y;
                foreach(var t in family){var node=PointNode(m,t,"知识点");node.X=1065;node.Width=360;node.Y=y;
                    map.Nodes.Add(node);map.Edges.Add(new MapEdge{From=branch,To=node});y+=76;}
                branch.Y=(first+y-76)/2;y+=14;
            }
            if(start==y)y+=80;
            area.Y=(start+y-80)/2;y+=22;
        }
        root.Y=(y-root.Height)/2;map.Height=y+12;return map;
    }
    public Plot Export(string title,string subject){
        var plot=new Plot(Width,Height+100);plot.Rect(0,0,Width,Height+100,U.Bg);plot.Header(title,subject,Width);
        foreach(var edge in Edges){var a=edge.Start;var b=edge.End;plot.Curve(a.X,a.Y+100,b.X,b.Y+100,edge.To.Color,edge.Dashed);}
        foreach(var node in Nodes){
            double y=node.Y+100;
            plot.Rect(node.X,y,node.Width,node.Height,node.Center?"#156071":U.Edge,8);
            plot.Rect(node.X+1,y+1,node.Width-2,node.Height-2,node.Center?"#103944":U.Surface,7);
            var lines=Lines(node.Title,node.Width-18);
            for(int i=0;i<lines.Count;i++)plot.Text(node.X+node.Width/2,y+5+i*18,lines[i],14,U.Ink,"middle",true);
            plot.Text(node.X+node.Width/2,y+node.Height-21,node.Caption,11,node.Color,"middle");
        }
        return plot;
    }
    static List<string> Lines(string text,double width){
        var result=new List<string>();string line="";double used=0;
        foreach(char c in text){
            double unit=c<128?8:14;
            if(used+unit>width&&line.Length>0){result.Add(line);line="";used=0;}
            line+=c;used+=unit;
        }
        result.Add(line);if(result.Count>2){result[1]=U.Short(result[1],Math.Max(2,result[1].Length-1))+"…";result.RemoveRange(2,result.Count-2);}
        return result;
    }
#if !STUDIO
    public Canvas Draw(Action<MapNode> open,out Action layout){
        var positions=new List<Action>();
        var canvas=new Canvas{Width=Width,Height=Height,Background=U.B("#0B1B25")};
        var dots=new GeometryDrawing(U.B("#27424F"),null,new EllipseGeometry(new Point(2,2),.85,.85));
        canvas.Background=new DrawingBrush(dots){TileMode=TileMode.Tile,ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,19,19),ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,19,19)};
        foreach(var e in Edges){
            var segment=new BezierSegment();
            var figure=new PathFigure();figure.Segments.Add(segment);
            var curve=new PathGeometry(new[]{figure});
            canvas.Children.Add(new Path{Data=curve,Stroke=U.B(e.To.Color),StrokeThickness=1.5,Opacity=.65,StrokeDashArray=e.Dashed?new DoubleCollection{4,3}:null,IsHitTestVisible=false});
            positions.Add(()=>{
                var a=e.Start;var b=e.End;double mid=(a.X+b.X)/2;
                figure.StartPoint=a;segment.Point1=new Point(mid,a.Y);segment.Point2=new Point(mid,b.Y);segment.Point3=b;
            });
        }
        foreach(var n in Nodes){
            var name=U.T(n.Title,n.Center?16:14,U.Ink,true);
            name.TextAlignment=TextAlignment.Center;name.LineHeight=20;
            name.LineStackingStrategy=LineStackingStrategy.BlockLineHeight;name.MaxHeight=40;name.TextTrimming=TextTrimming.CharacterEllipsis;
            var cap=U.T(n.Caption,11,n.Color);cap.TextAlignment=TextAlignment.Center;
            FrameworkElement element;
            if(n.Center){
                var box=U.Card(U.Col(name,U.Margin(cap,0,3,0,0)),7,"#103541","#398994",10);box.Child.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);element=box;
            }else{
                var button=U.Button(n.Title,()=>open(n));button.Content=U.Col(name,U.Margin(cap,0,3,0,0));
                button.Background=U.B("#122C38");button.BorderBrush=U.B("#326176");button.Padding=new Thickness(8,3,8,3);element=button;
            }
            if(n.Title.Length>11)element.ToolTip=n.Title;
            canvas.Children.Add(element);
            positions.Add(()=>{
                element.Width=n.Width;element.Height=n.Height;name.Width=n.Width-24;
                Canvas.SetLeft(element,n.X);Canvas.SetTop(element,n.Y);
            });
        }
        layout=()=>{
            canvas.Width=Width;canvas.Height=Height;
            foreach(var position in positions)position();
        };
        layout();
        return canvas;
    }
#endif
}
}
