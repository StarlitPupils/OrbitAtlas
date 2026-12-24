using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Orbit {
// Cut long cubic curves into exact subcurves. Each cell owns the pieces
// whose midpoints fall in it. A margin includes crossings with both ends
// off screen, without copying a long diagonal into its entire bounding box.
internal sealed class RouteStrokes {
    const int Cell=136;
    const double Margin=Cell/2+32; // control handles extend 24, glow at most 8
    sealed class Batch {
        internal readonly StreamGeometry[] Lines=new StreamGeometry[4];
        readonly StreamGeometryContext[] writers=new StreamGeometryContext[4];
        internal void Add(int style,Point a,Point b,Point c,Point d){
            var w=writers[style];
            if(w==null){
                Lines[style]=new StreamGeometry();
                w=writers[style]=Lines[style].Open();
            }
            w.BeginFigure(a,false,false);
            w.BezierTo(b,c,d,true,true);
        }
        internal void Seal(){
            for(int i=0;i<writers.Length;i++)if(writers[i]!=null){
                writers[i].Close();writers[i]=null;Lines[i].Freeze();
            }
        }
    }
    readonly Dictionary<long,Batch> cells=new Dictionary<long,Batch>();
    internal bool Lit {get;private set;}
    internal RouteStrokes(IEnumerable<RouteLink> links){
        foreach(var link in links){
            Lit|=link.Lit>0;
            var p=link.Controls(0);
            Split(link.Style,p[0],p[1],p[2],p[3]);
            if(p.Length>4){
                Split(link.Style,p[3],p[3],p[4],p[4]);
                Split(link.Style,p[4],p[5],p[6],p[7]);
            }
        }
        foreach(var batch in cells.Values)batch.Seal();
    }
    static long Key(int x,int y){return ((long)x<<32)|(uint)y;}
    static Point Half(Point a,Point b){return new Point((a.X+b.X)*.5,(a.Y+b.Y)*.5);}
    void Split(int style,Point a,Point b,Point c,Point d){
        if(Math.Abs(a.X-d.X)>Cell||Math.Abs(a.Y-d.Y)>Cell){
            var ab=Half(a,b);var bc=Half(b,c);var cd=Half(c,d);
            var abc=Half(ab,bc);var bcd=Half(bc,cd);var mid=Half(abc,bcd);
            Split(style,a,ab,abc,mid);Split(style,mid,bcd,cd,d);
            return;
        }
        long key=Key((int)((a.X+d.X)/(2*Cell)),(int)((a.Y+d.Y)/(2*Cell)));
        Batch batch;
        if(!cells.TryGetValue(key,out batch))cells.Add(key,batch=new Batch());
        batch.Add(style,a,b,c,d);
    }
    internal static Int32Rect Window(GraphViewer view){
        int left=Math.Max(0,(int)((view.HorizontalOffset-Margin)/Cell));
        int top=Math.Max(0,(int)((view.VerticalOffset-Margin)/Cell));
        int right=(int)((view.HorizontalOffset+view.ViewportWidth+Margin)/Cell);
        int bottom=(int)((view.VerticalOffset+view.ViewportHeight+Margin)/Cell);
        return new Int32Rect(left,top,right-left+1,bottom-top+1);
    }
    internal void Draw(DrawingContext dc,Int32Rect window,Pen[] pens,Pen pulse,bool moving=false){
        for(int i=0;i<4;i++){
            for(int y=window.Y;y<window.Y+window.Height;y++)for(int x=window.X;x<window.X+window.Width;x++){
                Batch batch;
                if(!cells.TryGetValue(Key(x,y),out batch))continue;
                var line=batch.Lines[i];if(line==null)continue;
                if(i==2){
                    dc.PushTransform(shift);dc.DrawGeometry(null,pens[4],line);dc.Pop();
                }
                if(i>=2&&!moving)dc.DrawGeometry(null,pens[i+3],line);
                dc.DrawGeometry(null,pens[i],line);
                if(i>=2&&pulse!=null)dc.DrawGeometry(null,pulse,line);
            }
        }
    }
    static readonly TranslateTransform shift=new TranslateTransform(0,4);
}

// One retained drawing per viewport window. Moving within that window
// only translates the existing visual. No Path, layout or clock per edge.
internal sealed class RouteInk:FrameworkElement {
    readonly GraphViewer viewer;
    readonly RouteStrokes normal;
    RouteStrokes focus;
    Int32Rect window;
    readonly Pen[] bright=Palette(1,1),dim=Palette(.09,.55);
    Motion.Playback playback;
    AnimationClock clock;
    Pen pulse;
    static Pen Stroke(string color,double width,double opacity,bool dashed=false){
        var pen=new Pen(new SolidColorBrush(U.B(color).Color){Opacity=opacity},width);
        if(dashed)pen.DashStyle=new DashStyle(new[]{4.0,4.0},0);
        pen.Freeze();return pen;
    }
    static Pen[] Palette(double plain,double lit){
        return new[]{Stroke("#968EBF",1.2,.48*plain,true),Stroke("#517787",1.2,.68*plain),
            Stroke("#4FF5FF",2.4,.9*lit),Stroke("#4FF5FF",2.4,.9*lit),
            Stroke("#517787",1.4,.8*lit),Stroke("#4FF5FF",4,.14*lit),Stroke("#4FF5FF",8,.14*lit)};
    }
    internal RouteInk(GraphViewer view,IEnumerable<RouteLink> links){
        viewer=view;IsHitTestVisible=false;
        normal=new RouteStrokes(links);
        Loaded+=(s,e)=>{
            Refresh();
            var host=Window.GetWindow(this);
            if(!normal.Lit||!Motion.Enabled||host==null||clock!=null)return;
            playback=Motion.For(host);playback.Changed+=Sync;
            var animation=new DoubleAnimation(20,0,TimeSpan.FromSeconds(.30)){RepeatBehavior=RepeatBehavior.Forever};
            Timeline.SetDesiredFrameRate(animation,24);
            clock=animation.CreateClock();
            pulse=new Pen(U.B("#DBFEFF"),2.6){DashStyle=new DashStyle(new[]{3.0,17.0},0)};
            pulse.DashStyle.ApplyAnimationClock(DashStyle.OffsetProperty,clock);
            Sync();
        };
        Unloaded+=(s,e)=>{
            if(clock==null)return;
            playback.Changed-=Sync;playback=null;
            clock.Controller.Remove();clock=null;pulse=null;
        };
        IsVisibleChanged+=(s,e)=>Sync();
        viewer.MotionChanged+=moving=>{
            RenderOptions.SetEdgeMode(this,moving?EdgeMode.Aliased:EdgeMode.Unspecified);Sync();
        };
    }
    bool Running {get{return clock!=null&&playback.Active&&IsVisible&&!viewer.Moving;}}
    void Sync(object sender=null,EventArgs args=null){
        if(clock!=null){
            if(Running)clock.Controller.Resume();else clock.Controller.Pause();
        }
        InvalidateVisual();
    }
    internal void Refresh(){
        var next=RouteStrokes.Window(viewer);
        if(next==window)return;
        window=next;InvalidateVisual();
    }
    internal void Highlight(IEnumerable<RouteLink> links){
        focus=links==null?null:new RouteStrokes(links);InvalidateVisual();
    }
    protected override void OnRender(DrawingContext dc){
        var laser=Running?pulse:null;
        normal.Draw(dc,window,focus==null?bright:dim,focus==null?laser:null,viewer.Moving);
        if(focus!=null)focus.Draw(dc,window,bright,laser);
    }
}
}
