using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Orbit {
internal sealed partial class SubjectScene {
    static BitmapImage observerPoster;
    static BitmapImage ObserverPoster(){
        if(observerPoster!=null)return observerPoster;
        var image=new BitmapImage();
        using(var stream=typeof(SubjectScene).Assembly.GetManifestResourceStream("observer-poster")){
            image.BeginInit();
            image.CacheOption=BitmapCacheOption.OnLoad;
            image.StreamSource=stream;
            image.EndInit();
        }
        image.Freeze();
        return observerPoster=image;
    }
    // These small foreground particles also keep the poster alive on Windows
    // editions without a media decoder. The motion switch controls both layers.
    void ComputingLights(DrawingContext dc){
        if(!Motion.Enabled)return;
        for(int i=0;i<7;i++){
            int n=i;
            Signal(dc,t=>new Point(278+27*n+6*Math.Sin(t*Tau+n),243-t*223),
                9+n*.58,n*.152,"#6657B9DF",n%3==0?.46:.27,false);
        }
        Breathe(dc,329,73,45,27,"#14FFBF74",4.3);
    }
    void RenderObserver(DrawingContext dc,double width,double height){
        // Preserve both focal points. Crop at most 4.1% per edge,
        // even in a very narrow card or an ultrawide subject banner.
        double scale=Math.Min(Math.Min(width/426,height/240),Math.Max(width/464,height/261));
        var frame=new Rect((width-464*scale)*.5,(height-261*scale)*.5,464*scale,261*scale);
        dc.DrawRectangle(U.B("#050F22"),null,new Rect(0,0,width,height));
        var image=ObserverLoop.ForView(this);
        if(image==null)dc.DrawImage(ObserverPoster(),frame);
        else{
            if(ObserverLoop.Flip)dc.PushTransform(new MatrixTransform(1,0,0,-1,0,height));
            dc.DrawImage(image,frame);
            if(ObserverLoop.Flip)dc.Pop();
        }
        dc.PushTransform(new MatrixTransform(scale,0,0,scale,frame.Left,frame.Top));
        dc.DrawDrawing(moving);
        dc.Pop();
        if(frame.X>1){
            double fade=Math.Min(35*scale,frame.X+1);
            dc.DrawRectangle(Blend("#050F22","#00050F22",0),null,new Rect(frame.X-1,0,fade+1,height));
            dc.DrawRectangle(Blend("#00050F22","#050F22",0),null,new Rect(frame.Right-fade,0,fade+1,height));
        }
        if(frame.Y>1){
            double fade=Math.Min(15*scale,frame.Y+1);
            dc.DrawRectangle(Blend("#050F22","#00050F22",90),null,new Rect(0,frame.Y-1,width,fade+1));
            dc.DrawRectangle(Blend("#00050F22","#050F22",90),null,new Rect(0,frame.Bottom-fade,width,fade+1));
        }
    }

    // One clock and one writable texture for all visible instances. A modal
    // preview temporarily replaces the small stream with the full-size one.
    static class ObserverLoop {
        static readonly HashSet<SubjectScene> views=new HashSet<SubjectScene>();
        static WriteableBitmap image;
        static CancellationTokenSource current;
        static bool large,failed;
        static long position;
        internal static bool Flip {get;private set;}
        internal static BitmapSource ForView(SubjectScene scene){
            return views.Contains(scene)?image:null;
        }
        internal static async void SetVisible(SubjectScene view,bool show){
            if(!(show?views.Add(view):views.Remove(view)))return;
            view.InvalidateVisual();
            bool full=views.Any(scene=>scene.viewport==null);
            if(current!=null){
                if(views.Count>0&&large==full)return;
                current.Cancel();
                current=null;
            }
            if(views.Count==0||failed){
                image=null;
                return;
            }
            large=full;
            var ui=view.Dispatcher;
            using(var source=new CancellationTokenSource()){
                current=source;
                var token=source.Token;
                try{
                    // Avoid opening a stream for intermediate navigation states.
                    await Task.Delay(65,token);
                    long start=position;
                    await Task.Factory.StartNew(()=>Play(ui,full,start,token),token,
                        TaskCreationOptions.LongRunning,TaskScheduler.Default);
                }catch(OperationCanceledException){
                    // Hidden, unloaded or switched between card and detail.
                }catch(Exception error){
                    if(current==source){
                        // N editions or a missing codec retain the animated poster.
                        System.Diagnostics.Trace.WriteLine(error);
                        failed=true;
                        image=null;
                        foreach(var scene in views)scene.InvalidateVisual();
                    }
                }finally{
                    if(current==source)current=null;
                }
            }
        }
        static void Play(Dispatcher ui,bool full,long start,CancellationToken token){
            int w=full?1920:768,h=full?1080:432;
            var rect=new Int32Rect(0,0,w,h);
            string name=full?"observer-loop":"observer-card";
            using(var data=typeof(SubjectScene).Assembly.GetManifestResourceStream(name))
            using(var decoder=new ObserverDecoder(data,w,h)){
                var clock=new Stopwatch();
                long frame=0;
                int skipped=0;
                // SourceReader seeks to an earlier keyframe. Decode forward
                // without displaying it so switching sizes keeps the same shot.
                if(start>=TimeSpan.FromSeconds(24).Ticks)start=0;
                if(start>0)decoder.Seek(start);
                Action<long,IntPtr,int,bool> present=(time,bits,stride,flip)=>{
                    // Cap preroll at one two-second GOP, even if a codec
                    // reports different timestamps for the two renditions.
                    if(!clock.IsRunning&&time<start&&skipped++<48)return;
                    if(!clock.IsRunning)clock.Start();
                    ui.Invoke(DispatcherPriority.Background,new Action(()=>{
                        if(token.IsCancellationRequested)return;
                        bool resize=image==null||image.PixelWidth!=w||Flip!=flip;
                        if(resize)image=new WriteableBitmap(w,h,96,96,PixelFormats.Bgr32,null);
                        image.WritePixels(rect,bits,checked(stride*(h-1)+w*4),stride);
                        position=time;
                        if(resize){
                            Flip=flip;
                            foreach(var scene in views)scene.InvalidateVisual();
                        }
                    }));
                    frame++;
                };
                while(!token.IsCancellationRequested){
                    decoder.Read(present);
                    double delay=frame*1000.0/24-clock.Elapsed.TotalMilliseconds;
                    if(delay>0&&token.WaitHandle.WaitOne((int)Math.Ceiling(delay)))break;
                    // A busy dispatcher must not build up a queue of old frames.
                    if(delay< -84){clock.Restart();frame=0;}
                }
            }
        }
    }
}
}
