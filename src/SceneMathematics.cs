using System;
using System.Windows;
using System.Windows.Media;

namespace Orbit {
internal sealed partial class SubjectScene {
    // Same oblique projection and half-twist as mathematics.glsl. Increasing
    // t by one turn swaps the two sides. Two turns close a single boundary.
    static Point Strip(double turn,double side){
        double t=turn*Tau,u=t/2+.17,r=1+side*Math.Cos(u);
        double x=r*Math.Cos(t),y=.6*r*Math.Sin(t)+.8*side*Math.Sin(u);
        double c=Math.Cos(-.285),s=Math.Sin(-.285);
        return new Point(240+111*(x*c-y*s),135+111*(x*s+y*c));
    }
    static Point Lissajous(double t){
        return new Point(80+31*Math.Cos(3*Tau*t),192+25*Math.Sin(2*Tau*t));
    }
    void MathLights(DrawingContext dc){
        const string white="#F3F4F0FF";
        const string fine="#7995DDFF";
        // Euler's identity and the Basel sum; use real superscripts and limits.
        Label(dc,"e",35,36,24,white);
        Label(dc,"iπ",47,31,15,white);
        Label(dc,"+ 1 = 0",65,37,21,white);
        dc.PushTransform(new MatrixTransform(.88,0,0,.88,50,0));
        Label(dc,"∞",378,22,15,white);
        Label(dc,"∑",375,33,26,white);
        Label(dc,"n=1",374,61,11,white);
        Label(dc,"1",406,29,16,white);
        Line(dc,400,46,420,46,white,.86);
        Label(dc,"n²",402,47,16,white);
        Label(dc,"=",424,34,19,white);
        Label(dc,"π²",441,29,16,white);
        Line(dc,439,46,459,46,white,.86);
        Label(dc,"6",444,47,16,white);
        dc.Pop();
        Label(dc,"x² + y² = r²",350,210,17,white);
        // A small 3:2 phase portrait and a rotating polar construction.
        Line(dc,39,192,121,192,fine,.54);
        Line(dc,80,157,80,227,fine,.54);
        Trace(dc,Lissajous,"#C5A5E7FF",.88,0,1,240);
        Signal(dc,Lissajous,12,.12,"#FF81EEFF",2.08,true,240);
        Spin(dc,411,176,-26,g=>{
            Ring(g,411,176,21,"#92B8BAFF",.66);
            for(int i=0;i<5;i++){
                Point a=Orbit(411,176,21,21,0,i*.2);
                Point b=Orbit(411,176,21,21,0,i*.2+.4);
                g.DrawLine(Ink("#B3DAAEFF",.8),a,b);
                Dot(g,a.X,a.Y,1.2,white);
            }
        });
        // Two pulses run half a loop apart on the same boundary.
        Signal(dc,t=>Strip(2*t,.396),17,.032,"#FFFDAD51",3.37,true,432);
        Signal(dc,t=>Strip(2*t,.396),17,.532,"#FF34EBFF",3.07,true,432);
        Breathe(dc,186,82,52,37,"#9758B4FF",3.54);
        Breathe(dc,307,182,41,44,"#9EAE56FF",2.64);
        Breathe(dc,240,19,21,1,"#DCFFDDFF",2.31);
        Breathe(dc,240,251,21,1,"#BCC6FCFF",3.8);
    }
}
}
