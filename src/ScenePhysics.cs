using System;
using System.Windows;
using System.Windows.Media;

namespace Orbit {
internal sealed partial class SubjectScene {
    static Point Electron(int orbit,double t){
        if(orbit==0)return Orbit(225,128,163,42,-.21,t);
        if(orbit==1)return Orbit(225,128,138,39,.94,t);
        return Orbit(225,128,140,44,-.98,t);
    }
    static void Physics(DrawingContext dc){
        Cosmos(dc,408,"#91313F72","#79354873");
        var rng=new Random(84);
        // Luminous dust in a tilted spiral disk. The arms wind more tightly
        // near the centre, crossing from cold blue to the hot inner region.
        dc.PushTransform(new RotateTransform(-19,225,128));
        Glow(dc,225,128,383,86,"#8E4BB8FF");
        Glow(dc,225,128,225,52,"#CEFF8736");
        for(int i=0;i<120;i++){
            double r=30+rng.NextDouble()*280;
            double angle=5.5*Math.Log(1+r*.012)+Math.PI*(i%2);
            double x=225+Math.Cos(angle)*r,y=128+.32*Math.Sin(angle)*r;
            Glow(dc,x,y,30+rng.NextDouble()*39,12+rng.NextDouble()*14,
                r<130?"#34F98238":i%4==0?"#419CF1FF":"#346078F0");
        }
        string[] heat={"#CCFFFFED","#C0FFCA80","#A2FF9855","#86FFCD95"};
        string[] cold={"#8BFBFAFF","#778AE0FF","#809898FF","#7ABAE2FF"};
        for(int i=0;i<10500;i++){
            double r=rng.NextDouble()*321;
            double a=5.5*Math.Log(1+r*.012)+Math.PI*(i%2)+Noise(rng)*(i%3==0?2.9:.32);
            double x=225+Math.Cos(a)*r,y=128+.32*Math.Sin(a)*r+Noise(rng)*(7+r*.043);
            Dot(dc,x,y,.23+Math.Pow(rng.NextDouble(),5)*.75,(r+rng.Next(60)<164?heat:cold)[i%4]);
        }
        dc.Pop();
        // A distant moon and a much nearer limb anchor the sense of scale.
        Glow(dc,87,58,36,36,"#9859A7FC");
        Dot(dc,87,58,16.4,"#C8F2FF");
        dc.DrawEllipse(Blend("#050F24","#284B7D",32),null,new Point(86,57.4),16.3,16.3);
        Glow(dc,102,61,10,8,"#9976CFFF");
        var center=new Point(467,329);
        for(int i=0;i<8;i++)Ring(dc,467,329,151+i*1.6,"#193AA8FF",5);
        dc.DrawEllipse(new RadialGradientBrush(U.B("#020818").Color,U.B("#102C54").Color),
            Ink("#ABC8F7FF",2),center,151,151);
        for(int i=0;i<1300;i++){
            double r=150-47*rng.NextDouble();
            double a=3.49+1.86*rng.NextDouble();
            Dot(dc,center.X+r*Math.Cos(a),center.Y+r*Math.Sin(a),.32+.49*rng.NextDouble(),i%5==0?"#C889E2FF":"#715987B3");
        }
        Star(dc,376,208,2,"#DB5FDCFF");
        // Rear arcs are behind the star. The three front arcs pass over it.
        for(int i=0;i<3;i++){
            Trace(dc,t=>Electron(i,t),"#4052C6FF",5);
            Trace(dc,t=>Electron(i,t),i==0?"#B8FFE3A7":"#A1A3EAFF",1.2);
        }
        Glow(dc,225,128,95,95,"#EFA33B1A");
        Glow(dc,225,128,77,77,"#FCFF9134");
        for(int i=0;i<46;i++){
            double phase=rng.NextDouble()*Tau;
            double k=25+rng.NextDouble()*17;
            Trace(dc,t=>{
                double a=phase+t*2.3,r=k+3*Math.Sin(phase*2+a*5)+1.6*Math.Sin(phase+a*13);
                return new Point(225+r*Math.Cos(a),128+r*Math.Sin(a));
            },"#79FFAF4D",.92,0,1,48);
        }
        for(int i=0;i<160;i++){
            double angle=rng.NextDouble()*Tau,rx=33+rng.NextDouble()*36;
            var a=new Point(225+rx*Math.Cos(angle),128+rx*Math.Sin(angle));
            Dot(dc,a.X,a.Y,.3+rng.NextDouble(),i%2==0?"#F7FFD979":"#D3FF7320");
        }
        Dot(dc,225,128,25,"#FFB13A");
        Glow(dc,223,126,29,29,"#FFFEFC");
        for(int i=0;i<400;i++){
            double r=rng.NextDouble()*25,a=rng.NextDouble()*Tau;
            Dot(dc,225+r*Math.Cos(a),128+r*Math.Sin(a),1+rng.NextDouble()*3,i%3==0?"#9EFF9A22":"#CBFFED91");
        }
        Glow(dc,225,128,27,27,"#FFFFE3");
        Glow(dc,225,128,131,3.8,"#D2FFEF99");
        Star(dc,225,128,3.8,"#FFFFFC");
        for(int i=0;i<3;i++){
            Trace(dc,t=>Electron(i,t),"#837BECFF",3.5,0,.5);
            Trace(dc,t=>Electron(i,t),i==0?"#FFF2CC":"#E3FCFF",1.35,0,.5);
        }
        Star(dc,358,60,1.55,"#F5FFDFAB");
        Star(dc,132,188,2,"#E2A4D7FD");
    }
    void PhysicsLights(DrawingContext dc){
        for(int i=0;i<3;i++){
            int lane=i;
            double period=lane==0?9.8:lane==1?7.9:8.6;
            for(int tail=0;tail<3;tail++){
                Signal(dc,t=>Electron(lane,t),period,.067+lane*.365-.008*tail,
                    tail==0?lane==0?"#FCFFCB64":"#FF6BE8FF":"#A869B5FE",tail==0?3.35:1.6/Math.Sqrt(tail));
            }
        }
        Spin(dc,225,128,21,g=>{
            for(int i=0;i<6;i++){
                double a=i/6d;
                Trace(g,t=>Orbit(225,128,28+3*Math.Sin(t*38),28,0,t),"#E7FFF486",1.35,a,a+.103,18);
            }
        });
        Breathe(dc,225,128,59,59,"#EDFFCE5C",2.65);
        Breathe(dc,225,128,110,3,"#D8FFFDBC",2.65);
        Breathe(dc,376,208,40,11,"#F979D0FF",3.75);
    }
}
}
