using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Orbit {
internal sealed partial class SubjectScene {
    // The same branching pattern appears twice. The observation spreads
    // through the sky before a smaller echo lights up inside the cortex.
    void Constellation(DrawingContext dc,bool echo){
        var nodes=new[]{
            new Point(259,151),new Point(290,166),new Point(329,132),new Point(367,117),
            new Point(398,129),new Point(424,94),new Point(449,82),
            new Point(318,193),new Point(282,215),new Point(253,198)};
        int[] parents={-1,0,1,2,3,4,5,1,7,8};
        int[] depth={0,1,2,3,4,5,6,2,3,4};
        if(echo)for(int i=0;i<nodes.Length;i++){
            var p=nodes[i];
            nodes[i]=new Point(65+(p.X-253)*.50,65+(p.Y-82)*.49);
        }
        for(int step=0;step<7;step++){
            var group=new DrawingGroup();
            using(var g=group.Open()){
                for(int i=0;i<nodes.Length;i++){
                    if(depth[i]!=step)continue;
                    var b=nodes[i];
                    if(parents[i]>=0){
                        var a=nodes[parents[i]];
                        g.DrawLine(Ink(echo?"#65A2FFFF":"#527CEAFF",echo?1.8:2.4),a,b);
                        g.DrawLine(Ink(echo?"#D4F1FFFF":"#C9BDF6FF",echo?.38:.62),a,b);
                    }
                    bool warm=i==2||i==5||i==8;
                    Star(g,b.X,b.Y,(echo?.61:1)*(warm?2.12:1.32),warm?"#F9FFB958":"#E852EEFF");
                    if(warm&&!echo)Ring(g,b.X,b.Y,5.8,"#BFFFDB97",.55);
                }
            }
            if(Motion.Enabled){
                // Open on an illuminated chart, then repeat the observation.
                double t=(echo?3.2:.35)+step*.342;
                var wave=new DoubleAnimationUsingKeyFrames{
                    Duration=TimeSpan.FromSeconds(11),BeginTime=TimeSpan.FromSeconds(-6.4)};
                Action<double,double> key=(time,value)=>wave.KeyFrames.Add(
                    new LinearDoubleKeyFrame(value,KeyTime.FromTimeSpan(TimeSpan.FromSeconds(time))));
                key(0,.085);key(t,.085);key(t+.44,1);key(t+1.05,.8);
                key(7.8,.8);key(9.8,.085);key(11,.085);
                Track(group,DrawingGroup.OpacityProperty,wave);
            }
            dc.DrawDrawing(group);
        }
    }
    void ComputingLights(DrawingContext dc){
        Constellation(dc,false);Constellation(dc,true);
        // Data arriving from the left, and a mechanical encoder on the temple.
        Signal(dc,t=>new Point(127*t,70-88*t),3.7,.18,"#DF47F6FF",1.26,false,1);
        Signal(dc,t=>new Point(108*t,104-62*t),5.1,.64,"#D98CFAFF",1.05,false,1);
        Signal(dc,t=>new Point(86*t,181-6*t),2.8,.4,"#F03AF6FF",1.38,false,1);
        Spin(dc,118,171,17,g=>{
            for(int k=0;k<3;k++){
                double turn=k/3.0;
                Trace(g,t=>Orbit(118,171,33,33,0,t),"#FFFFD195",1.2,turn,turn+.073,16);
                Ticks(g,118,171,34,9,"#D981F9FF",turn+.09,.14);
            }
        });
        Signal(dc,t=>Orbit(118,171,19,19,0,-t),5.6,.25,"#F0A9FCFF",1.68);
        Breathe(dc,118,171,17,17,"#B7F6FFFF",1.82);
        Breathe(dc,205,123,22,9,"#C897FFFF",2.42);
        Breathe(dc,229,121,78,.67,"#E1D9FFFF",2.42);
        Breathe(dc,339,66,32,25,"#BFFFF1CA",3.2);
        Breathe(dc,384,31,1.25,13,"#DBCBFCFF",2.07);
        Signal(dc,t=>Orbit(401.5,181.8,26,1.95,-.15,t),6.4,.68,"#FFFFB560",1.21);
    }
}
}
