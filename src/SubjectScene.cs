using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace Orbit {
// A shared 480 x 270 coordinate system for the offline lighting pass and
// the live vector layers. Only the small card images are cached globally.
internal sealed partial class SubjectScene : FrameworkElement {
    internal readonly CurriculumKind Subject;
    readonly DrawingGroup moving=new DrawingGroup();
    readonly ParallelTimeline tracks=new ParallelTimeline();
    readonly List<Action<AnimationClock>> bindings=new List<Action<AnimationClock>>();
    ClockGroup clock;
    Motion.Playback playback;
    bool? running;
    BitmapSource backdrop;
    readonly ScrollViewer viewport;
    internal bool Playing {get{return clock!=null&&!clock.IsPaused;}}
    const double Tau=2*Math.PI;
    static readonly Dictionary<CurriculumKind,BitmapSource> cards=new Dictionary<CurriculumKind,BitmapSource>();
    static readonly Dictionary<string,Pen> pens=new Dictionary<string,Pen>();
    static readonly Dictionary<string,Brush> halos=new Dictionary<string,Brush>();
    static readonly Rect stage=new Rect(0,0,480,270);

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
        if(playback!=null||!Motion.Enabled)return;
        var host=Window.GetWindow(this);
        if(host==null)return;
        playback=Motion.For(host);
        playback.Changed+=SyncPlayback;
        if(viewport!=null)viewport.ScrollChanged+=SyncPlayback;
        Timeline.SetDesiredFrameRate(tracks,viewport==null?24:16);
        clock=tracks.CreateClock(true) as ClockGroup;
        for(int i=0;i<bindings.Count;i++)bindings[i]((AnimationClock)clock.Children[i]);
        SyncPlayback();
    }
    void SyncPlayback(object sender=null,EventArgs args=null){
        if(clock==null)return;
        bool visible=IsVisible&&playback.Active&&Motion.Enabled;
        if(visible&&viewport!=null){
            double y=TranslatePoint(new Point(),viewport).Y;
            visible=y<viewport.ActualHeight&&y+ActualHeight>0;
        }
        if(visible==running)return;
        running=visible;
        if(visible)clock.Controller.Resume();
        else clock.Controller.Pause();
    }
    void Detach(object sender,RoutedEventArgs e){
        if(playback!=null)playback.Changed-=SyncPlayback;
        if(viewport!=null)viewport.ScrollChanged-=SyncPlayback;
        playback=null;running=null;backdrop=null;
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
    // One path clock gives both the position and tangent of a travelling
    // light. The little wake rotates with it. Open paths fade at each end.
    void Signal(DrawingContext dc,Func<double,Point> at,double period,double offset,string color,double size,bool closed=true,int samples=192){
        var initial=at(offset);
        var shift=new MatrixTransform(1,0,0,1,initial.X,initial.Y);
        var light=new DrawingGroup{Transform=shift};
        using(var g=light.Open()){
            if(Motion.Enabled){
                var wake=Blend("#00E8FFFF",color,0);
                g.DrawEllipse(wake,null,new Point(-4*size,0),4*size,size*.55);
            }
            Glow(g,0,0,size*6.8,size*6.8,color);
            Glow(g,0,0,size*2.8,size*2.8,color);
            Dot(g,0,0,size,"#FAFFFF");
        }
        dc.DrawDrawing(light);
        if(!Motion.Enabled)return;
        var points=new PointCollection(samples);
        for(int i=1;i<=samples;i++)points.Add(at((double)i/samples));
        var figure=new PathFigure{StartPoint=at(0),IsClosed=closed,IsFilled=false};
        figure.Segments.Add(new PolyLineSegment(points,true));
        var path=new PathGeometry(new[]{figure});path.Freeze();
        var time=TimeSpan.FromSeconds(period);
        var delay=TimeSpan.FromSeconds(-period*offset);
        Track(shift,MatrixTransform.MatrixProperty,new MatrixAnimationUsingPath{
            PathGeometry=path,DoesRotateWithTangent=true,Duration=time,BeginTime=delay});
        if(!closed){
            var fade=new DoubleAnimationUsingKeyFrames{Duration=time,BeginTime=delay};
            foreach(double t in new[]{0,.085,.86,1})
                fade.KeyFrames.Add(new LinearDoubleKeyFrame(t==0||t==1?0:1,KeyTime.FromPercent(t)));
            Track(light,DrawingGroup.OpacityProperty,fade);
        }
    }
    BitmapSource Backdrop(){
        if(backdrop!=null)return backdrop;
        bool card=viewport!=null;
        if(card&&cards.TryGetValue(Subject,out backdrop))return backdrop;
        string id=Subject==CurriculumKind.Physics?"physics":Subject==CurriculumKind.Mathematics?"mathematics":"computing";
        var image=new BitmapImage();
        using(var stream=typeof(SubjectScene).Assembly.GetManifestResourceStream("scene-"+id)){
            image.BeginInit();
            image.CacheOption=BitmapCacheOption.OnLoad;
            if(card)image.DecodePixelWidth=600;
            image.StreamSource=stream;
            image.EndInit();
        }
        image.Freeze();
        if(card)cards[Subject]=image;
        return backdrop=image;
    }
    protected override void OnRender(DrawingContext dc){
        double w=ActualWidth,h=ActualHeight;
        if(w<2||h<2)return;
        // Fill ordinary cards, but limit cropping on ultrawide or tall windows.
        double scale=Math.Min(Math.Max(w/480,h/270),Math.Min(w/442,h/250));
        dc.PushTransform(new MatrixTransform(scale,0,0,scale,w*.5-240*scale,h*.5-135*scale));
        bool wide=w/scale>480.01,tall=h/scale>270.01;
        if(wide||tall){
            var random=new Random(72);
            double u=w/scale,v=h/scale;
            for(int i=0;i<u*v/355;i++){
                double x=240+(random.NextDouble()-.5)*u,y=135+(random.NextDouble()-.5)*v;
                if(!stage.Contains(new Point(x,y)))Dot(dc,x,y,i%7==0?.87:.5,"#809DC8F4");
            }
        }
        dc.DrawImage(Backdrop(),stage);
        if(wide){
            dc.DrawRectangle(Blend("#050F22","#00050F22",0),null,new Rect(0,0,45,270));
            dc.DrawRectangle(Blend("#00050F22","#050F22",0),null,new Rect(435,0,45,270));
        }
        if(tall){
            dc.DrawRectangle(Blend("#050F22","#00050F22",90),null,new Rect(0,0,480,21));
            dc.DrawRectangle(Blend("#00050F22","#050F22",90),null,new Rect(0,249,480,21));
        }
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
}
}
