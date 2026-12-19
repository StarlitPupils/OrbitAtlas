using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace Orbit {
internal static class Motion {
    public static bool Effects=true;
    public static bool Enabled {get{return Effects&&SystemParameters.ClientAreaAnimation;}}
    public static void Arrive(FrameworkElement element){
        if(!Enabled)return;
        var lift=new TranslateTransform();element.RenderTransform=lift;
        lift.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(6,0,TimeSpan.FromMilliseconds(210)){
            EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop});
        element.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.85,1,TimeSpan.FromMilliseconds(210)){FillBehavior=FillBehavior.Stop});
    }
    // One visibility gate for all the looping effects in a window. A modal
    // preview has its own gate, so it can move while its owner is paused.
    internal sealed class Playback {
        public event EventHandler Changed;
        public bool Active {get;private set;}
        readonly Window window;
        bool covered;
        public bool Covered {
            get{return covered;}
            set{covered=value;Refresh();}
        }
        public Playback(Window host){
            window=host;
            window.StateChanged+=Refresh;
            window.IsVisibleChanged+=(s,e)=>Refresh();
            Refresh();
        }
        void Refresh(object sender=null,EventArgs e=null){
            bool active=!covered&&window.IsVisible&&window.WindowState!=WindowState.Minimized;
            if(Active==active)return;
            Active=active;
            if(Changed!=null)Changed(this,EventArgs.Empty);
        }
    }
    static readonly DependencyProperty PlaybackProperty=DependencyProperty.RegisterAttached(
        "PlaybackState",typeof(Playback),typeof(Motion));
    internal static Playback For(Window host){
        var state=(Playback)host.GetValue(PlaybackProperty);
        if(state==null)host.SetValue(PlaybackProperty,state=new Playback(host));
        return state;
    }
    static void Loop(FrameworkElement owner,Animatable transform,DependencyProperty property,AnimationTimeline effect,int fps=20){
        if(!Enabled)return;
        effect.RepeatBehavior=RepeatBehavior.Forever;
        Timeline.SetDesiredFrameRate(effect,fps);
        Playback state=null;
        AnimationClock clock=null;
        EventHandler sync=(s,e)=>{
            if(state.Active)clock.Controller.Resume();
            else clock.Controller.Pause();
        };
        owner.Loaded+=(s,e)=>{
            var host=Window.GetWindow(owner);
            if(!Enabled||host==null||state!=null)return;
            state=For(host);
            clock=effect.CreateClock();
            transform.ApplyAnimationClock(property,clock);
            state.Changed+=sync;
            sync(null,null);
        };
        owner.Unloaded+=(s,e)=>{
            if(state==null)return;
            state.Changed-=sync;
            clock.Controller.Remove();
            transform.ApplyAnimationClock(property,null);
            clock=null;state=null;
        };
    }
    static Ellipse Circle(Canvas plane,double x,double y,double r,Brush fill){
        var dot=new Ellipse{Width=2*r,Height=2*r,Fill=fill};Canvas.SetLeft(dot,x-r);Canvas.SetTop(dot,y-r);
        plane.Children.Add(dot);return dot;
    }
    static RadialGradientBrush Glow(string color){
        var c=U.B(color).Color;
        return new RadialGradientBrush(c,Color.FromArgb(0,c.R,c.G,c.B));
    }
    public static Grid Sky(){
        var sky=new Grid{IsHitTestVisible=false,ClipToBounds=true};
        sky.Children.Add(new StarField());
        if(!Enabled)return sky;
        var lights=new Canvas{Width=1200,Height=800};
        var random=new Random(812);
        // Share six slow fades among the stars. Their positions stay fixed.
        for(int i=0;i<6;i++){
            var shine=Glow(i%3==0?"#C8A1ABFF":"#AE85F7FF");
            for(int j=0;j<4;j++)Circle(lights,random.Next(60,1190),random.Next(10,785),j==0?5:3,shine);
            Loop(lights,shine,Brush.OpacityProperty,new DoubleAnimation(.15,.95,TimeSpan.FromSeconds(1.3+random.NextDouble()*2)){
                AutoReverse=true,BeginTime=TimeSpan.FromSeconds(random.NextDouble()*2)},10);
        }
        sky.Children.Add(new Viewbox{Child=lights,Stretch=Stretch.Fill});return sky;
    }
    static Point Orbit(double rx,double ry,double tilt,double a){
        double x=rx*Math.Cos(a),y=ry*Math.Sin(a);
        return new Point(x*Math.Cos(tilt)-y*Math.Sin(tilt),x*Math.Sin(tilt)+y*Math.Cos(tilt));
    }
    static void Satellite(Canvas layer,double x,double y,double rx,double ry,double angle,double period,double phase,string color,double size){
        var dot=new Canvas();layer.Children.Add(dot);
        Circle(dot,0,0,4*size,Glow(color));Circle(dot,0,0,size,U.B("#E4FDFF"));
        var path=new PathGeometry();
        var start=Orbit(rx,ry,angle,phase);
        var figure=new PathFigure{StartPoint=start,IsClosed=true,IsFilled=false};
        var points=new PointCollection(96);
        for(int i=1;i<=96;i++)points.Add(Orbit(rx,ry,angle,phase+2*Math.PI*i/96));
        figure.Segments.Add(new PolyLineSegment(points,true));
        path.Figures.Add(figure);path.Freeze();
        Canvas.SetLeft(dot,x);Canvas.SetTop(dot,y);
        var travel=new MatrixTransform(1,0,0,1,start.X,start.Y);dot.RenderTransform=travel;
        Loop(dot,travel,MatrixTransform.MatrixProperty,new MatrixAnimationUsingPath{PathGeometry=path,Duration=TimeSpan.FromSeconds(period)});
    }
    public static Viewbox Atom(double size){
        var plane=new Canvas{Width=100,Height=100,IsHitTestVisible=false};
        Circle(plane,50,50,49,Glow("#992281B7"));
        for(int i=0;i<3;i++){
            double a=-25+i*60;string color=i==1?U.Lilac:U.Mint;
            var track=new Ellipse{Width=91,Height=32,Stroke=U.B(color),StrokeThickness=2.1,Opacity=.83,RenderTransform=new RotateTransform(a,45.5,16)};
            Canvas.SetLeft(track,4.5);Canvas.SetTop(track,34);plane.Children.Add(track);
            Satellite(plane,50,50,45.5,16,a*Math.PI/180,4.4+i*.83,i*2.05,color,4.2);
        }
        Circle(plane,50,50,18,Glow(U.Mint));Circle(plane,50,50,7.4,U.B("#CFEDFF"));
        return new Viewbox{Child=plane,Width=size,Height=size,IsHitTestVisible=false};
    }
    public static Grid Gauge(double fraction,string text,string color){
        var view=new Grid{Width=81,Height=81,IsHitTestVisible=false};
        var plane=new Canvas{Width=80,Height=80};view.Children.Add(plane);
        Circle(plane,40,40,40,Glow("#54316A9F"));
        var track=Circle(plane,40,40,34,null);track.Stroke=U.B("#25415D");track.StrokeThickness=3.4;
        var ticks=Circle(plane,40,40,39,null);ticks.Stroke=U.B("#6197B8");ticks.StrokeThickness=1.5;
        ticks.StrokeDashArray=new DoubleCollection{.75,2.50};
        if(fraction>0){
            var arc=Circle(plane,40,40,34,null);arc.Stroke=U.B(color);arc.StrokeThickness=3.4;
            double length=(68-arc.StrokeThickness)*Math.PI/arc.StrokeThickness;
            arc.StrokeDashArray=new DoubleCollection{length*Math.Min(1,fraction),length+1};
            arc.RenderTransform=new RotateTransform(-90,34,34);
            if(Enabled)arc.BeginAnimation(Shape.StrokeDashOffsetProperty,new DoubleAnimation(length*fraction,0,TimeSpan.FromMilliseconds(450)){
                EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop});
        }
        var label=U.Number(text,17,color);label.HorizontalAlignment=HorizontalAlignment.Center;
        view.Children.Add(label);return view;
    }
#if !SETUP
    public static FrameworkElement Scope(RadarView radar,bool polygon){
        if(!polygon)return radar;
        double r=(radar.Height-142)*.5,x=radar.Width*.5,y=radar.Height*.5;
        var grid=new Grid{Width=radar.Width,Height=radar.Height};
        var plane=new Canvas{IsHitTestVisible=false};
        Circle(plane,x,y,r*1.32,Glow("#48207591"));
        var dial=Circle(plane,x,y,r+6,null);
        dial.Stroke=U.B("#7B5491AE");dial.StrokeThickness=2;dial.StrokeDashArray=new DoubleCollection{.65,3.25};
        var turn=new RotateTransform(0,r+6,r+6);dial.RenderTransform=turn;
        Loop(dial,turn,RotateTransform.AngleProperty,new DoubleAnimation(0,360,TimeSpan.FromSeconds(105)));
        grid.Children.Add(plane);grid.Children.Add(radar);return grid;
    }
#endif
}
}
