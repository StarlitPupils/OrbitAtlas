using System;
using System.Windows;
using System.Windows.Media;

namespace Orbit {
// Static geometry is rendered only on layout changes. Small, separate WPF
// layers animate the stars and satellites without repainting the entire sky.
internal sealed class StarField:FrameworkElement {
    public StarField(){IsHitTestVisible=false;ClipToBounds=true;}
    static RadialGradientBrush Halo(string color){
        var c=U.B(color).Color;
        return new RadialGradientBrush(c,Color.FromArgb(0,c.R,c.G,c.B));
    }
    protected override void OnRender(DrawingContext dc){
        double w=ActualWidth,h=ActualHeight;if(w<=0||h<=0)return;
        var random=new Random(1274);
        var blue=Halo("#4A174575");var violet=Halo("#463A307E");
        dc.DrawEllipse(blue,null,new Point(w*.8,h*.14),w*.68,Math.Max(h*.5,150));
        dc.DrawEllipse(violet,null,new Point(w*.19,h*.83),w*.62,h*.56);
        double r=Math.Max(1.35*w,1.5*h);
        var planet=new Point(w*.68,h*.91+r);
        {
            // A grazing, backlit horizon below the subject cards.
            dc.DrawEllipse(Halo("#452D9AD7"),null,new Point(w*.68,h*.96),w*.5,h*.3);
            var shadow=new RadialGradientBrush(U.B("#030919").Color,U.B("#0A2040").Color);
            for(int j=8;j>=1;j--)dc.DrawEllipse(null,new Pen(U.B("#09287FCB"),j*j*1.4),planet,r,r);
            dc.DrawEllipse(shadow,new Pen(U.B("#815BB9E7"),1.3),planet,r,r);
        }
        int count=(int)Math.Min(1900,w*h/1950);
        var shine=Halo("#9A68D7FF");var ray=new Pen(U.B("#887BCBFF"),.65);
        for(int i=0;i<count;i++){
            double x=random.NextDouble()*w,y=random.NextDouble()*h;
            var pos=new Point(x,y);if((pos-planet).LengthSquared<r*r)continue;
            var light=random.NextDouble();
            if(light>.979){
                dc.DrawEllipse(shine,null,pos,8,8);
                dc.DrawLine(ray,new Point(x-4,y),new Point(x+4,y));
                dc.DrawLine(ray,new Point(x,y-4),new Point(x,y+4));
            }
            var dot=light>.86?"#B6C4F7FF":light>.55?"#737AC7F8":"#43589FBF";
            double radius=light>.98?1.4:light>.6?.86:.57;
            dc.DrawEllipse(U.B(dot),null,pos,radius,radius);
        }
        if(w<785)return;
        var constellation=new[]{new Point(.50,87),new Point(.565,77),new Point(.598,104),new Point(.652,86),
            new Point(.693,113),new Point(.724,106),new Point(.756,73)};
        var line=new Pen(U.B("#484B9AD8"),.8);
        for(int i=0;i<constellation.Length;i++){
            var a=constellation[i];a.X*=w;
            if(i>0){var b=constellation[i-1];b.X*=w;dc.DrawLine(line,b,a);}
            dc.DrawEllipse(shine,null,a,6,6);dc.DrawEllipse(U.B("#ACBCEDFF"),null,a,1.5,1.5);
        }
    }
}
}
