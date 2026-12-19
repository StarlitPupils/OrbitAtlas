using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Orbit {
internal sealed class RadarChart {
    public readonly List<AbilityAxis> Axes;
    readonly bool branches;
    readonly double radius;
    public double Width {get{return 2*radius+412;}}
    public double Height {get{return Axes.Count<3?Axes.Count*66+20:2*radius+142;}}
    public RadarChart(List<AbilityAxis> axes,bool detail){
        Axes=axes;branches=detail;
        // Reserve a line for each label and its value even in large custom catalogs.
        radius=Math.Max(104,((axes.Count-1)/2-1)*19);
    }
    Point AxisPoint(int i,double distance){
        double angle=2*Math.PI*i/Axes.Count-Math.PI/2;
        return new Point(Math.Cos(angle)*distance,Math.Sin(angle)*distance);
    }
    Point Label(int i){
        var p=AxisPoint(i,radius+17);
        if(!branches||Math.Abs(p.X)<1)return new Point(p.X,p.Y+(p.Y< -3?-25:p.Y>3?0:-17));
        // Spread long branch names vertically on either side of the polygon.
        int sideCount=(Axes.Count-1)/2;
        int slot=Math.Min(i,Axes.Count-i)-1;
        double y=sideCount<4?AxisPoint(i,radius).Y:radius*(2.0*slot/(sideCount-1)-1);
        return new Point(Math.Sign(p.X)*(radius+23),y-16);
    }
    double BarY(int index){return (index-(Axes.Count-1)/2.0)*66;}
    public int AxisAt(Point position){
        double x=position.X-Width/2,y=position.Y-Height/2;
        if(Axes.Count<3){
            for(int i=0;i<Axes.Count;i++)if(Math.Abs(y-BarY(i))<=27)return i;
            return -1;
        }
        for(int i=0;i<Axes.Count;i++){
            var label=Label(i);
            bool aligned=Math.Abs(label.X)<1?Math.Abs(x)<100:Math.Sign(label.X)*x>=Math.Abs(label.X)-8;
            if(aligned&&Math.Abs(y-label.Y-16)<=18)return i;
        }
        if(x*x+y*y<200)return -1;
        double angle=Math.Atan2(y,x)+Math.PI/2;
        if(angle<0)angle+=Math.PI*2;
        return (int)Math.Round(angle*Axes.Count/(2*Math.PI))%Axes.Count;
    }
    public void Draw(Plot p,double cx,double cy){
        if(Axes.Count<3){
            for(int i=0;i<Axes.Count;i++){
                var a=Axes[i];double y=cy+BarY(i);
                p.Text(cx-255,y-22,U.Short(a.Name,26),15,U.Ink,"start",true);
                p.Text(cx+255,y-22,Model.Points(a.Score)+" / 100",14,U.Mint,"end");
                p.Rect(cx-255,y+7,510,7,U.Edge,3);
                if(a.Score>0)p.Rect(cx-255,y+7,510*a.Score/100,7,U.Mint,3);
                if(a.Sampled>0){
                    p.Line(cx-255+5.1*a.Low,y+10,cx-255+5.1*a.High,y+10,U.Lilac,4);
                    p.Dot(new Point(cx-255+5.1*a.Score,y+10),2.4,U.Ink);
                }
            }
            return;
        }
        var center=new Vector(cx,cy);
        var indexes=Enumerable.Range(0,Axes.Count);
        foreach(int v in new[]{25,50,75,100}){
            p.Polygon(indexes.Select(i=>AxisPoint(i,radius*v/100)+center).ToArray(),v==100?"#64868C":"#334E53");
            var pos=AxisPoint(0,radius*v/100)+center;p.Text(pos.X+4,pos.Y-9,v.ToString(),9,U.Muted);
        }
        foreach(int i in indexes){
            var end=AxisPoint(i,radius)+center;
            p.Line(cx,cy,end.X,end.Y,"#385358");
            var label=Label(i)+center;
            string anchor=Math.Abs(label.X-cx)<1?"middle":label.X<cx?"end":"start";
            if(branches&&anchor!="middle")
                p.Line(end.X,end.Y,label.X+(label.X<cx?7:-7),label.Y+16,"#476974");
            p.Text(label.X,label.Y,U.Short(Axes[i].Name,branches?13:12),branches?13:14,U.Ink,anchor,true);
            p.Text(label.X,label.Y+19,Model.Points(Axes[i].Score),13,U.Mint,anchor);
        }
        var trace=indexes.Select(i=>AxisPoint(i,radius*Axes[i].Score/100)+center).ToArray();
        p.Polygon(trace,U.Mint,U.Mint,2,.28);
        foreach(int i in indexes){
            var a=Axes[i];
            if(a.Sampled==0)continue;
            var low=AxisPoint(i,radius*a.Low/100)+center;
            var high=AxisPoint(i,radius*a.High/100)+center;
            p.Line(low.X,low.Y,high.X,high.Y,U.Lilac,3.4);
            p.Dot(low,2.1,U.Lilac);p.Dot(high,2.1,U.Lilac);
        }
        foreach(var dot in trace)p.Dot(dot,2.8,U.Mint);
    }
}
internal sealed class RadarView:FrameworkElement {
    readonly RadarChart chart;
    public RadarView(RadarChart data,Action<AbilityAxis> select){
        chart=data;Width=data.Width;Height=data.Height;Cursor=Cursors.Hand;
        MouseLeftButtonUp+=(s,e)=>{
            int i=chart.AxisAt(e.GetPosition(this));
            if(i>=0)select(chart.Axes[i]);
        };
    }
    protected override void OnRender(DrawingContext dc){
        // The transparent surface also receives clicks between the thin axis strokes.
        dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,Width,Height));
        chart.Draw(new Plot(Width,Height,dc),Width/2,Height/2);
    }
}
}
