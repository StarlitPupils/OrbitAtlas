using System;
using System.Windows;
using System.Windows.Media;

namespace Orbit {
internal sealed partial class SubjectScene {
    // Crown, brow, bridge, lips, chin and jaw in profile. The mesh follows
    // this contour over curved cross sections, dissolving at the rear.
    static readonly double[,] profile={
        {20,186,186},{23,165,211},{29,148,227},{39,132,243},{54,120,255},
        {71,112,263},{86,108,267},{94,106,269},{104,105,265},{111,105,269},
        {123,106,281},{127,107,282},{130,108,278},{133,109,270},{139,111,270},
        {143,113,273},{146,115,272},{148,116,267},{151,118,271},{155,121,269},
        {160,124,265},{168,131,268},{175,137,266},{180,143,261},{185,151,245},
        {191,165,221},{194,179,207},{196,188,197}
    };
    static Point Surface(int row,int count,double t){
        int fraction=count/(profile.GetLength(0)-1);
        int k=Math.Min(row/fraction,profile.GetLength(0)-2);
        double u=(double)row/fraction-k;
        double y=(1-u)*profile[k,0]+u*profile[k+1,0];
        double left=(1-u)*profile[k,1]+u*profile[k+1,1];
        double right=(1-u)*profile[k,2]+u*profile[k+1,2];
        double z=Math.Sin(t*Math.PI),mid=.5*(left+right);
        double warp=Math.Sin((y-86)*.035)*z*6;
        return new Point(mid+(right-mid)*Math.Cos(t*Math.PI),y+warp);
    }
    static void Hologram(DrawingContext dc,Random rng){
        int rows=(profile.GetLength(0)-1)*3;
        var mesh=Ink("#5B54CDF9",.65);var thin=Ink("#3989F8FF",.55);
        for(int i=0;i<rows;i++){
            for(int j=0;j<80;j++){
                double t=(j+(i%2)*.5)/80;
                var p=Surface(i,rows,t);
                if(t>.62&&rng.NextDouble()<Math.Pow((t-.62)*2.4,1.8))continue;
                var q=Surface(i,rows,t+.0125);
                if(i%2==0||t<.27)dc.DrawLine(mesh,p,q);
                if(j%3==0&&i%2==0){
                    var b=Surface(Math.Min(rows,i+2),rows,t);
                    dc.DrawLine(mesh,p,b);
                    if(j<53&&i+2<=rows)dc.DrawLine(thin,p,Surface(i+2,rows,t+.0375));
                }
                double light=rng.NextDouble();
                double rim=t<.19||i<15?.25:0;
                Dot(dc,p.X,p.Y,.34+light*.55,light+rim>1?"#DEDBFFFF":light>.81?"#BF69FFF9":"#7254C9FF");
                if(t>.65&&light>.93){
                    double u=rng.NextDouble();
                    Line(dc,p.X,p.Y,p.X-5-53*u*u,p.Y,"#8160DDF9",.85);
                }
            }
        }
        Trace(dc,t=>Surface((int)(t*rows),rows,0),"#A354EBFF",3,0,1,rows);
        Trace(dc,t=>Surface((int)(t*rows),rows,0),"#DDC8FFFF",1,0,1,rows);
    }
    static Point Circuit(double t,int i){
        double x=14+178*t;
        double start=48+24*i,end=107+9*i;
        double blend=Math.Max(0,Math.Min(1,(x-67-i*7)/50));
        return new Point(x,start+(end-start)*blend);
    }
    static void Computing(DrawingContext dc){
        Cosmos(dc,137,"#9530559C","#6A045A89");
        var rng=new Random(954);
        Glow(dc,207,94,146,137,"#A916CFCB");
        Glow(dc,348,78,142,102,"#79472882");
        // Distant spiral and a single observation target.
        dc.PushTransform(new RotateTransform(-21,370,51));
        Glow(dc,370,51,169,31,"#60A89EFF");
        for(int i=0;i<2900;i++){
            double t=rng.NextDouble(),a=4.6*t+(i%2)*Math.PI+.43*Noise(rng);
            double x=370+125*t*Math.Cos(a),y=51+24*t*Math.Sin(a)+Noise(rng)*3.7;
            Dot(dc,x,y,.27+.54*rng.NextDouble(),i%7==0?"#A2FFE6B5":"#7073C3FF");
        }
        dc.Pop();
        Ring(dc,370,51,26,"#649BDFFC",.72);Ring(dc,370,51,41,"#4069B4E2",.7);
        Star(dc,370,51,3.1,"#F9FFD799");
        for(int i=0;i<6;i++){
            double a=i*Tau/6;
            Line(dc,370+24*Math.Cos(a),51+24*Math.Sin(a),370+31*Math.Cos(a),51+31*Math.Sin(a),"#A7FFE1BC");
        }
        for(int i=0;i<14;i++){
            int digits=rng.Next(5,12);
            string code="";
            for(int j=0;j<digits;j++)code+=rng.Next(2);
            Label(dc,code,i%4==0?rng.Next(26,60):rng.Next(-35,74),19+15*i,rng.Next(8,12),
                i%4==0?"#9279EAFF":"#514DA3D8","Consolas");
        }
        for(int i=0;i<7;i++){
            Trace(dc,t=>Circuit(t,i),"#6037DDFF",.85);
            var start=Circuit(0,i);Dot(dc,start.X,start.Y,1.4,"#A7A2F9FF");
        }
        // The clavicle, actuator bundles and the circular joint stay anchored
        // while the head tilts up to the source.
        Shape(dc,"M 60,270 Q 82,236 120,227 L 154,210 160,148 224,166 219,218 293,264 Z",
            Blend("#135376","#020F23",14),"#8DDFFFFF",1.2);
        for(int i=0;i<15;i++){
            double x=151+4.8*i;
            Trace(dc,t=>new Point(x+12*Math.Sin(t*3.5)-54*t*t+(i/14.0)*103*t*t,143+t*122),
                i%4==0?"#CF5ADFF7":"#BB367BAB",i%4==0?2:1);
        }
        Shape(dc,"M 72,246 L 136,216 166,203 181,213 158,244 147,270 39,270 Z",
            Blend("#15547C","#051127",68),"#6D6DDFF7",1.3);
        for(int i=0;i<14;i++)Line(dc,95+4*i,255,130+3.4*i,223-1.1*i,"#519BEAFF",1.5);
        dc.PushTransform(new RotateTransform(-14,204,124));
        Shape(dc,"M 109,125 Q 95,40 171,22 Q 235,11 260,66 L 266,93 258,113 266,168 253,181 193,196 132,169 Z",
            Blend("#04172F","#106789",-45));
        Glow(dc,220,67,59,49,"#CA1488AE");
        Hologram(dc,rng);
        // Segmented ceramic jaw, visor, bevels and recessed eye.
        Shape(dc,"M 163,150 L 183,132 214,137 238,162 263,166 257,177 218,191 191,189 Z",
            Blend("#051C31","#1F6891",112),"#96ADECFD",1.3);
        Shape(dc,"M 189,144 L 208,147 232,171 253,171 217,184 204,179 Z",U.B("#061B35"),"#BA45CCE8",1);
        for(int i=0;i<7;i++)Line(dc,200+i*2.3,151+i*2,207+i*2.3,165+i*2,"#B871D8EF",1.1);
        Shape(dc,"M 177,113 L 215,102 238,119 258,114 249,127 227,143 205,129 181,132 Z",
            Blend("#112942","#2587AD",8),"#AE67E0FF",1.1);
        Shape(dc,"M 179,108 L 222,83 268,94 265,105 244,116 219,111 Z",U.B("#041127"),"#70A8FDFF",1);
        Shape(dc,"M 200,100 L 224,90 264,97 240,101 235,104 Z",U.B("#367CA7"),"#886FF9FF");
        Shape(dc,"M 229,103 L 262,100 253,106 241,106 Z",U.B("#ACFFFF"));
        Glow(dc,250,103,18,9,"#F009F9FF");
        Star(dc,250,103,1.65,"#CEF9FFFF");
        Line(dc,258,82,225,73,"#CEF3FFFF",1.2);
        Line(dc,225,73,196,90,"#75BDEEFF");
        Line(dc,251,128,260,135,"#E493FCFF");
        Line(dc,256,146,271,146,"#BC06162C",2);
        // Temporal sensor linked to the cortical network.
        for(int i=0;i<16;i++){
            double a=i*Tau/16;
            var p=Orbit(170,117,29,29,0,i/16d);
            var q=Orbit(170,117,43,43,0,i/16d);
            var z=new Point(q.X+Math.Cos(a+.55)*18,q.Y+Math.Sin(a+.55)*18);
            dc.DrawLine(Ink("#B541CDE5",1.2),p,q);dc.DrawLine(Ink("#974FC3E7",1.2),q,z);
            Dot(dc,z.X,z.Y,1.65,"#DEC2FCFD");
        }
        Dot(dc,170,117,33,"#FF061A32");
        Ring(dc,170,117,33,"#68DFFF",1.1);
        Ring(dc,170,117,25,"#4489AC",3);
        Ring(dc,170,117,15,"#76FCFE",2);
        Ring(dc,170,117,9,"#8AD2FD",1);
        Glow(dc,170,117,27,27,"#AD0CE8F4");
        Dot(dc,170,117,4,"#DBFFFD");
        dc.Pop();
        for(int i=0;i<240;i++){
            double x=40+96*rng.NextDouble(),y=40+180*rng.NextDouble();
            double s=1.7*rng.NextDouble();
            dc.DrawRectangle(i%3==0?U.B("#AE71F9FC"):U.B("#7B299BD6"),null,new Rect(x,y,2*s,s));
        }
        Line(dc,250,92,370,51,"#6AF8E6B4",.65);
        var stars=new[]{new Point(315,157),new Point(347,128),new Point(394,143),new Point(415,109),new Point(457,133)};
        for(int i=0;i<stars.Length;i++){
            var p=stars[i];
            if(i>0)dc.DrawLine(Ink("#5971BDFF",.85),stars[i-1],p);
            Star(dc,p.X,p.Y,i%2==0?1:1.9,"#CE68CCFF");
        }
    }
    void ComputingLights(DrawingContext dc){
        for(int i=0;i<7;i+=2){
            int rail=i;
            Signal(dc,t=>Circuit(t,rail),2.9+i*.13,.1+i*.31,"#DD42EBFF",1.8,false);
        }
        dc.PushTransform(new RotateTransform(-14,204,124));
        Spin(dc,170,117,16,g=>{
            Ticks(g,170,117,26,34,"#ABE5FEFF",.03,.68);
            Trace(g,t=>Orbit(170,117,20,20,0,t),"#5DEFFF",2.2,.24,.64);
            Trace(g,t=>Orbit(170,117,20,20,0,t),"#5DEFFF",2.2,.75,.91);
        });
        Breathe(dc,250,103,34,5,"#D554FFFF",1.8);
        Breathe(dc,170,117,23,23,"#B58EFFFF",2.4);
        dc.Pop();
        Signal(dc,t=>new Point(250+120*t,92-41*t),4.5,.47,"#FFFCE0A0",1.65,false);
        Breathe(dc,370,51,48,35,"#D7FFBD68",2.7);
        Spin(dc,370,51,-29,g=>Ticks(g,370,51,38,22,"#B79DEAFF",.1,.53));
    }
}
}
