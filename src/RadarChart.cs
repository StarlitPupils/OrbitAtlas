using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Windows;
#if !STUDIO
using System.Windows.Input;
using System.Windows.Media;
#endif

namespace Orbit {
internal sealed class RadarChart {
    public readonly List<AbilityAxis> Axes;
    readonly bool branches;
    readonly double radius;
    readonly string[] labels;
    readonly double[] fontSizes;
    public double Width {get{return 2*radius+412;}}
    public double Height {get{return Axes.Count<3?Axes.Count*66+20:2*radius+142;}}
    public RadarChart(List<AbilityAxis> axes,bool detail){
        if(axes.Count>Model.MaxAbilityAxes)throw new ArgumentOutOfRangeException("axes","请先按能力分组，每张图最多 8 维。");
        Axes=axes;branches=detail;radius=detail?112:104;
        labels=new string[axes.Count];fontSizes=new double[axes.Count];
        // Measure the rendered width, so short Latin names such as Jetpack
        // Compose do not lose half their letters to a fixed character limit.
#if STUDIO
        for(int i=0;i<axes.Count;i++){
            double width=axes.Count<3?370:173;
            string text=axes[i].Name;
            double size=Math.Max(11.5,Math.Min(detail?13:14,width/Math.Max(1,text.Sum(c=>c<128?.62:1))));
            var label="";double used=0;
            foreach(var c in text){used+=size*(c<128?.62:1);if(used>width){label=label.Substring(0,label.Length-1)+"…";break;}label+=c;}
            labels[i]=label;fontSizes[i]=size;
        }
#else
        var face=new Typeface(new FontFamily("Microsoft YaHei UI"),FontStyles.Normal,FontWeights.SemiBold,FontStretches.Normal);
        for(int i=0;i<axes.Count;i++){
            string label=axes[i].Name;
            double size=detail?13:14;
            double width=axes.Count<3?370:173;
            var text=new FormattedText(label,CultureInfo.CurrentUICulture,FlowDirection.LeftToRight,face,size,Brushes.White,1.0);
            if(text.Width>width){
                size=Math.Max(11.5,size*width/text.Width);
                text.SetFontSize(size);
                if(text.Width>width+.5)label=U.Short(label,Math.Max(3,(int)((width-12)/size)));
            }
            labels[i]=label;fontSizes[i]=size;
        }
#endif
    }
    Point AxisPoint(int i,double distance){
        double angle=2*Math.PI*i/Axes.Count-Math.PI/2;
        return new Point(Math.Cos(angle)*distance,Math.Sin(angle)*distance);
    }
    Point Label(int i){
        var p=AxisPoint(i,radius+17);
        if(!branches||Math.Abs(p.X)<1)return new Point(p.X,p.Y+(p.Y< -3?-25:p.Y>3?0:-17));
        return new Point(Math.Sign(p.X)*(radius+23),AxisPoint(i,radius).Y-16);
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
                p.Text(cx-255,y-22,labels[i],fontSizes[i],a.IsGroup?U.Aqua:U.Ink,"start",true);
                p.Text(cx+255,y-22,Model.Points(a.Score)+" / 100",14,U.Mint,"end");
                p.Rect(cx-255,y+7,510,7,U.Edge,3);
                if(a.Score>0)p.Rect(cx-255,y+7,510*a.Score/100,7,U.Mint,3);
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
            p.Text(label.X,label.Y,labels[i],fontSizes[i],Axes[i].IsGroup?U.Aqua:U.Ink,anchor,true);
            p.Text(label.X,label.Y+19,Model.Points(Axes[i].Score),13,U.Mint,anchor);
        }
        var trace=indexes.Select(i=>AxisPoint(i,radius*Axes[i].Score/100)+center).ToArray();
        p.Polygon(trace,U.Mint,U.Mint,2,.28);
        foreach(var dot in trace)p.Dot(dot,2.8,U.Mint);
    }
}
#if !STUDIO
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
#endif
}
