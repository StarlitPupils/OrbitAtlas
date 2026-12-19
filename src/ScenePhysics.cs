using System;
using System.Windows;
using System.Windows.Media;

namespace Orbit {
internal sealed partial class SubjectScene {
    // A visual analogy across scales, not a model of electron trajectories.
    // The center, radii and inclinations match the offline orbital lines.
    void PhysicsLights(DrawingContext dc){
        const double x=232,y=134;
        Signal(dc,t=>Orbit(x,y,164,42,-.18,t),9.8,.39,"#FF03DFFF",4.19,true,256);
        Signal(dc,t=>Orbit(x,y,138,43,.94,-t),7.65,.81,"#FFFF9F2F",4.0,true,224);
        Signal(dc,t=>Orbit(x,y,138,44,-.98,t),11.3,.115,"#FF906DFF",4.11,true,224);
        // Slowly rotating, offset arcs suggest the corona. A bright point
        // and thin fan on each edge are confined to the inner 80 stage units.
        Spin(dc,x,y,22,g=>{
            for(int i=0;i<6;i++){
                double a=i*.1666667,r=31+i%3;
                Trace(g,t=>Orbit(x,y,r,r,0,t),"#C8FFDB80",.68,a,a+.104,22);
                Point b=Orbit(x,y,r,r,0,a);
                Star(g,b.X,b.Y,i%2==0?1.37:.86,"#FFFFAA54");
                for(int j=0;j<5;j++){
                    double u=a+.007*j;
                    g.DrawLine(Ink("#B9FFEAC8",.48),Orbit(x,y,30,30,0,u),Orbit(x,y,37-j,37-j,0,u));
                }
            }
        });
        Breathe(dc,x,y,47,47,"#73FFAC42",2.84);
        Breathe(dc,85,67,27,1.3,"#FDFFD595",4.08);
        Breathe(dc,405,228,24,24,"#CE76E8FF",3.56);
        Breathe(dc,405,228,47,1.05,"#CDFCFFFF",3.56);
        Breathe(dc,121,199,1.46,11,"#A5BCF8FF",2.36);
    }
}
}
