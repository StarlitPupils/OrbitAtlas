using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Orbit {
internal sealed partial class SubjectScene {
    // The half twist swaps the two sides after one lap. The rim therefore
    // closes only after two turns, including for the moving marker.
    static Point Strip(double turn,double side){
        double a=turn*Tau,twist=a*.5-.42;
        double r=1+side*Math.Cos(twist);
        double x=r*Math.Cos(a),y=.54*r*Math.Sin(a)+.842*side*Math.Sin(twist);
        return new Point(229+113*(.96*x+.28*y),133+113*(.96*y-.28*x));
    }
    static void Formulae(DrawingContext dc){
        const string white="#E8F0E6FF",violet="#B3BEACFC";
        Label(dc,"e",43,19,23,white);
        Label(dc,"iπ",55,15,14,white);
        Label(dc,"+ 1 = 0",71,20,21,white);
        Label(dc,"x² + y² = r²",313,210,16,"#CEEBDDFF");
        dc.PushTransform(new MatrixTransform(.9,0,0,.9,27,-4));
        Label(dc,"∞",383,23,15,white);
        Label(dc,"∑",380,34,26,white);
        Label(dc,"n=1",379,61,11,white);
        Label(dc,"1",411,30,15,white);
        Line(dc,405,48,425,48,white,.9);
        Label(dc,"n²",407,47,15,white);
        Label(dc,"=",429,35,19,white);
        Label(dc,"π²",447,30,15,white);
        Line(dc,445,48,464,48,white,.9);
        Label(dc,"6",450,47,15,white);
        dc.Pop();
        Label(dc,"π",144,175,17,violet);
        Label(dc,"θ",239,90,17,violet);
        Label(dc,"φ",351,126,19,violet);
    }
    static void Mathematics(DrawingContext dc){
        Cosmos(dc,1873,"#B23F248C","#88344298");
        Glow(dc,225,127,186,130,"#AA845DEC");
        Glow(dc,365,114,180,126,"#704F54AE");
        var rng=new Random(4183);
        for(int i=0;i<2100;i++){
            double t=rng.NextDouble(),v=Noise(rng);
            double x=78+355*t,y=135+84*Math.Sin(8.4*t-1)+17*v;
            Dot(dc,x,y,.24+rng.NextDouble()*.54,i%3==0?"#9CF4C1FF":"#887CB9FF");
        }
        // Polar construction and a small phase plot, with no moving labels.
        for(int i=-9;i<10;i++){
            Line(dc,240+i*22,0,240+i*22,260,"#23499EE2",.6);
            Line(dc,0,126+i*22,480,126+i*22,"#23499EE2",.6);
        }
        for(int i=0;i<5;i++)Ring(dc,233,130,49+i*23,"#596BA5FF",.7);
        for(int i=0;i<12;i++){
            var a=Orbit(233,130,117,117,0,i/12d);
            var b=Orbit(233,130,117,117,0,(i+5)/12d);
            dc.DrawLine(Ink("#5F8CCEFE",.74),a,b);
            Dot(dc,a.X,a.Y,1.6,"#96EECDFF");
        }
        Line(dc,30,194,124,194,"#978DA2E8");Line(dc,77,142,77,240,"#978DA2E8");
        Ring(dc,77,194,32,"#859EB4E8");
        Trace(dc,t=>new Point(77+32*Math.Cos(Tau*3*t),194+32*Math.Sin(Tau*2*t)),"#DABCA3FF",1.14);
        Trace(dc,t=>Orbit(233,130,217,72,.29,t),"#75CBC1FF",.85);
        Trace(dc,t=>Orbit(233,130,201,66,-.38,t),"#659EDAFF",.87);
        Formulae(dc);
        // Render ruled bands in depth order, with separate bright boundary threads.
        const int count=212;
        for(int i=-1;i<=1;i+=2){
            double v=.4*i;
            Trace(dc,t=>Strip(t,v),"#358055F9",13);
            Trace(dc,t=>Strip(t,v),"#6474B4FF",5);
        }
        foreach(int i in Enumerable.Range(0,count).OrderBy(j=>Math.Sin((j+.5)*Tau/count))){
            double a=(double)i/count,b=(double)(i+1)/count;
            double light=.5+.5*Math.Cos((a-.18)*Tau*2);
            var edge=Ink(light>.6?"#F2CEC0FF":"#D589EEFF",1.68);
            var grid=Ink(light>.6?"#ACCE9FFF":light>.25?"#A5A897FF":"#AE71CEFF",.88);
            var patch=new StreamGeometry();
            using(var g=patch.Open()){
                g.BeginFigure(Strip(a,-.4),true,true);
                g.LineTo(Strip(a,.4),true,true);
                g.LineTo(Strip(b,.4),true,true);
                g.LineTo(Strip(b,-.4),true,true);
            }
            dc.DrawGeometry(U.B(light>.6?"#C23E267E":"#CD1B225F"),null,patch);
            dc.DrawLine(Ink("#A79D9EF0",.8),Strip(a,-.4),Strip(a,.4));
            for(int k=-11;k<=11;k++){
                double side=.4*k/11;
                var u=Strip(a,side);
                var v=Strip(b,side);
                dc.DrawLine(Math.Abs(k)==11?edge:grid,u,v);
                if(i%6==0&&k%3==0)Dot(dc,u.X,u.Y,.9,"#E2F1FF");
            }
        }
        for(int i=0;i<9;i++){
            var p=Strip(i/4.5,.4);
            Star(dc,p.X,p.Y,i%3==0?1.8:1.1,"#BCDBACFF");
        }
        Star(dc,384,161,1.5,"#BCBFF4FF");
        Star(dc,130,96,1.75,"#C5C2BFFF");
    }
    void MathLights(DrawingContext dc){
        Spin(dc,233,130,-48,g=>{
            Ticks(g,233,130,105,45,"#978BC3FF",.08,.36);
            Ticks(g,233,130,105,45,"#939689F7",.58,.36);
        });
        Signal(dc,t=>Strip(2*t,.4),14,.045,"#FBE8B4FF",3);
        Signal(dc,t=>Strip(2*t,.4),14,.54,"#EA73F7FF",2.5);
        Signal(dc,t=>Orbit(233,130,217,72,.29,t),19,.38,"#DF9887FF",1.9);
        Signal(dc,t=>new Point(77+32*Math.Cos(Tau*3*t),194+32*Math.Sin(Tau*2*t)),10,.06,"#D7A3E3FF",1.7);
        Breathe(dc,165,71,42,45,"#B8659DFC",3.6);
        Breathe(dc,297,172,57,47,"#B17653F0",2.8);
    }
}
}
