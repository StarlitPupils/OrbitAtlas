using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace Orbit {
// Mathematics and physics use a 480 x 260 stage with compositor layers.
// Computing shares a single decoder across the card, header and large view.
internal sealed partial class SubjectScene : FrameworkElement {
    internal readonly CurriculumKind Subject;
    readonly DrawingGroup moving=new DrawingGroup();
    readonly ParallelTimeline tracks=new ParallelTimeline();
    readonly List<Action<AnimationClock>> bindings=new List<Action<AnimationClock>>();
    ClockGroup clock;
    Window host;
    readonly ScrollViewer viewport;
    internal bool Playing {get{return clock!=null&&!clock.IsPaused;}}
    const double Tau=2*Math.PI;
    static readonly Dictionary<CurriculumKind,BitmapSource> backgrounds=new Dictionary<CurriculumKind,BitmapSource>();
    static readonly Dictionary<string,Pen> pens=new Dictionary<string,Pen>();
    static readonly Dictionary<string,Brush> halos=new Dictionary<string,Brush>();
    static readonly Rect stage=new Rect(-180,0,840,260);

    internal SubjectScene(CurriculumKind kind,ScrollViewer viewer=null){
        Subject=kind;viewport=viewer;
        ClipToBounds=true;IsHitTestVisible=false;
        RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.HighQuality);
        using(var dc=moving.Open()){
            if(kind==CurriculumKind.Mathematics)MathLights(dc);
            else if(kind==CurriculumKind.Physics)PhysicsLights(dc);
            else ComputingLights(dc);
        }
        Loaded+=Attach;Unloaded+=Detach;IsVisibleChanged+=(s,e)=>SyncPlayback();
    }
    void Attach(object sender,RoutedEventArgs e){
        if(host!=null||!Motion.Enabled)return;
        host=Window.GetWindow(this);
        if(host==null)return;
        host.StateChanged+=SyncPlayback;
        if(viewport!=null)viewport.ScrollChanged+=SyncPlayback;
        Timeline.SetDesiredFrameRate(tracks,24);
        clock=tracks.CreateClock(true) as ClockGroup;
        for(int i=0;i<bindings.Count;i++)bindings[i]((AnimationClock)clock.Children[i]);
        SyncPlayback();
    }
    void SyncPlayback(object sender=null,EventArgs args=null){
        if(clock==null)return;
        bool visible=IsVisible&&host.WindowState!=WindowState.Minimized&&Motion.Enabled;
        if(visible&&viewport!=null){
            double y=TranslatePoint(new Point(),viewport).Y;
            visible=y<viewport.ActualHeight&&y+ActualHeight>0;
        }
        if(visible)clock.Controller.Resume();
        else clock.Controller.Pause();
        if(Subject==CurriculumKind.Computing)ObserverLoop.SetVisible(this,visible);
    }
    void Detach(object sender,RoutedEventArgs e){
        if(Subject==CurriculumKind.Computing)ObserverLoop.SetVisible(this,false);
        if(host!=null)host.StateChanged-=SyncPlayback;
        if(viewport!=null)viewport.ScrollChanged-=SyncPlayback;
        host=null;
        if(clock==null)return;
        clock.Controller.Remove();
        foreach(var apply in bindings)apply(null);
        clock=null;
    }
    void Track(Animatable target,DependencyProperty property,AnimationTimeline animation){
        if(!Motion.Enabled)return;
        animation.RepeatBehavior=RepeatBehavior.Forever;
        tracks.Children.Add(animation);
        bindings.Add(c=>target.ApplyAnimationClock(property,c));
    }
    void Breathe(DrawingContext dc,double x,double y,double rx,double ry,string tint,double seconds){
        var group=new DrawingGroup{Opacity=.78};
        using(var g=group.Open())Glow(g,x,y,rx,ry,tint);
        Track(group,DrawingGroup.OpacityProperty,new DoubleAnimation(.2,1,TimeSpan.FromSeconds(seconds)){
            AutoReverse=true,EasingFunction=new SineEase{EasingMode=EasingMode.EaseInOut}});
        dc.DrawDrawing(group);
    }
    void Spin(DrawingContext dc,double x,double y,double period,Action<DrawingContext> paint){
        var rotation=new RotateTransform(0,x,y);
        Track(rotation,RotateTransform.AngleProperty,new DoubleAnimation(0,period>0?360:-360,TimeSpan.FromSeconds(Math.Abs(period))));
        dc.PushTransform(rotation);paint(dc);dc.Pop();
    }
    // Head and tail sample the same mathematical curve. An open signal fades
    // at the terminals, so the return to its origin is never visible.
    void Signal(DrawingContext dc,Func<double,Point> at,double period,double offset,string color,double size,bool closed=true){
        var initial=at(offset%1);
        var shift=new TranslateTransform(initial.X,initial.Y);
        var light=new DrawingGroup{Transform=shift};
        using(var g=light.Open()){
            Glow(g,0,0,size*6,size*6,color);
            Glow(g,0,0,size*2.4,size*2.4,color);
            Dot(g,0,0,size,"#F5FFFF");
        }
        dc.DrawDrawing(light);
        if(!Motion.Enabled)return;
        int samples=closed?180:72;
        double phase=closed?offset:0;
        var points=new PointCollection(samples);
        for(int i=1;i<=samples;i++)points.Add(at(phase+(double)i/samples));
        var figure=new PathFigure{StartPoint=at(phase),IsClosed=closed,IsFilled=false};
        figure.Segments.Add(new PolyLineSegment(points,true));
        var path=new PathGeometry(new[]{figure});path.Freeze();
        var time=TimeSpan.FromSeconds(period);
        var delay=TimeSpan.FromSeconds(closed?0:-period*offset);
        foreach(bool x in new[]{true,false})Track(shift,x?TranslateTransform.XProperty:TranslateTransform.YProperty,
            new DoubleAnimationUsingPath{PathGeometry=path,Source=x?PathAnimationSource.X:PathAnimationSource.Y,Duration=time,BeginTime=delay});
        if(!closed){
            var fade=new DoubleAnimationUsingKeyFrames{Duration=time,BeginTime=delay};
            foreach(double t in new[]{0,.1,.88,1})
                fade.KeyFrames.Add(new LinearDoubleKeyFrame(t==0||t==1?0:1,KeyTime.FromPercent(t)));
            Track(light,DrawingGroup.OpacityProperty,fade);
        }
    }
    BitmapSource Backdrop(){
        BitmapSource art;
        if(backgrounds.TryGetValue(Subject,out art))return art;
        var visual=new DrawingVisual();
        using(var dc=visual.RenderOpen()){
            dc.PushTransform(new MatrixTransform(2,0,0,2,360,0));
            if(Subject==CurriculumKind.Mathematics)Mathematics(dc);
            else Physics(dc);
            // Feather just the extended sky. The subject always keeps its aspect ratio.
            var rim=Blend("#050F22","#00050F22",0);
            dc.DrawRectangle(rim,null,new Rect(stage.Left,0,104,stage.Height));
            dc.DrawRectangle(Blend("#00050F22","#050F22",0),null,new Rect(stage.Right-104,0,104,stage.Height));
            dc.Pop();
        }
        var bitmap=new RenderTargetBitmap(1680,520,96,96,PixelFormats.Pbgra32);
        bitmap.Render(visual);bitmap.Freeze();
        return backgrounds[Subject]=bitmap;
    }
    protected override void OnRender(DrawingContext dc){
        double w=ActualWidth,h=ActualHeight;
        if(w<2||h<2)return;
        if(Subject==CurriculumKind.Computing){
            RenderObserver(dc,w,h);
            return;
        }
        double scale=Math.Min(w/444,h/260);
        dc.PushTransform(new MatrixTransform(scale,0,0,scale,w*.5-240*scale,h*.5-130*scale));
        if(w>stage.Width*scale){
            var random=new Random(72);
            double margin=(w/scale-stage.Width)*.5;
            for(int i=0;i<margin*.72;i++){
                double distance=random.NextDouble()*margin;
                double x=i%2==0?stage.Left-distance:stage.Right+distance;
                Dot(dc,x,random.NextDouble()*260,i%7==0?.9:.55,"#7E9ACAEF");
            }
        }
        dc.DrawImage(Backdrop(),stage);
        dc.DrawDrawing(moving);
        dc.Pop();
    }
    static Pen Ink(string color,double width=1){
        string key=color+"/"+width;
        Pen p;
        if(pens.TryGetValue(key,out p))return p;
        p=new Pen(U.B(color),width){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
        p.Freeze();return pens[key]=p;
    }
    static Brush Halo(string color){
        Brush brush;
        if(halos.TryGetValue(color,out brush))return brush;
        var c=U.B(color).Color;
        var gradient=new RadialGradientBrush();
        gradient.GradientStops.Add(new GradientStop(c,0));
        gradient.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(c.A*.45),c.R,c.G,c.B),.35));
        gradient.GradientStops.Add(new GradientStop(Color.FromArgb(0,c.R,c.G,c.B),1));
        gradient.Freeze();return halos[color]=gradient;
    }
    static Brush Blend(string a,string b,double angle){
        return new LinearGradientBrush(U.B(a).Color,U.B(b).Color,angle);
    }
    static void Glow(DrawingContext dc,double x,double y,double rx,double ry,string tint){
        dc.DrawEllipse(Halo(tint),null,new Point(x,y),rx,ry);
    }
    static void Dot(DrawingContext dc,double x,double y,double r,string color){
        dc.DrawEllipse(U.B(color),null,new Point(x,y),r,r);
    }
    static void Line(DrawingContext dc,double x,double y,double u,double v,string color,double width=1){
        dc.DrawLine(Ink(color,width),new Point(x,y),new Point(u,v));
    }
    static void Ring(DrawingContext dc,double x,double y,double radius,string color,double width=1){
        dc.DrawEllipse(null,Ink(color,width),new Point(x,y),radius,radius);
    }
    static void Shape(DrawingContext dc,string path,Brush fill,string color=null,double width=1){
        dc.DrawGeometry(fill,color==null?null:Ink(color,width),Geometry.Parse(path));
    }
    static void Trace(DrawingContext dc,Func<double,Point> curve,string color,double width=1,double from=0,double to=1,int steps=128){
        var path=new StreamGeometry();
        using(var g=path.Open()){
            g.BeginFigure(curve(from),false,false);
            for(int i=1;i<=steps;i++)g.LineTo(curve(from+(to-from)*i/steps),true,true);
        }
        path.Freeze();
        dc.DrawGeometry(null,Ink(color,width),path);
    }
    static Point Orbit(double x,double y,double rx,double ry,double angle,double t){
        double a=rx*Math.Cos(t*Tau),b=ry*Math.Sin(t*Tau);
        return new Point(x+a*Math.Cos(angle)-b*Math.Sin(angle),y+a*Math.Sin(angle)+b*Math.Cos(angle));
    }
    static void Ticks(DrawingContext dc,double x,double y,double radius,int n,string color,double start=0,double span=1){
        for(int i=0;i<n;i++){
            double a=(start+i*span/n)*Tau,cos=Math.Cos(a),sin=Math.Sin(a);
            double r=radius+(i%5==0?6:2);
            Line(dc,x+radius*cos,y+radius*sin,x+r*cos,y+r*sin,color,i%5==0?1.2:.8);
        }
    }
    static void Label(DrawingContext dc,string text,double x,double y,double size,string color,string family="Cambria Math"){
        var type=new Typeface(new FontFamily(family),FontStyles.Normal,FontWeights.Normal,FontStretches.Normal);
        dc.DrawText(new FormattedText(text,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,type,size,U.B(color),1.0),new Point(x,y));
    }
    static void Star(DrawingContext dc,double x,double y,double r,string tint){
        Glow(dc,x,y,9*r,9*r,tint);
        Glow(dc,x,y,17*r,.65*r,tint);
        Glow(dc,x,y,.46*r,6*r,tint);
        Dot(dc,x,y,r*.8,"#FFFDF5");
    }
    static double Noise(Random rng){
        return rng.NextDouble()+rng.NextDouble()+rng.NextDouble()+rng.NextDouble()-2;
    }
    static void Cosmos(DrawingContext dc,int seed,string color,string accent){
        dc.DrawRectangle(Blend("#050F22","#071224",90),null,stage);
        Glow(dc,257,131,382,206,color);
        Glow(dc,102,72,225,170,accent);
        var random=new Random(seed);
        for(int i=0;i<1320;i++){
            double x=random.NextDouble()*840-180,y=random.NextDouble()*260,l=random.NextDouble();
            if(l>.99)Star(dc,x,y,.6+random.NextDouble()*.65,"#A78BD8FF");
            else Dot(dc,x,y,l>.94?.83:l>.7?.56:.35,l>.94?"#D6E1F7FF":l>.7?"#948ED9FF":"#6886BCFF");
        }
    }
}
}
