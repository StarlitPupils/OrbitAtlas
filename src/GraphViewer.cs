using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Orbit {
// One pan gesture for both diagrams. Coordinates stay relative to the fixed
// viewer, so a slow arrange or a skipped mouse sample cannot compound drift.
internal sealed class GraphViewer : ScrollViewer {
    readonly DispatcherTimer settle=new DispatcherTimer(DispatcherPriority.Background){
        Interval=TimeSpan.FromMilliseconds(115)};
    Point start,origin,pending;
    MouseButton? pressed;
    bool dragging,thumb,queued;
    internal bool Moving {get;private set;}
    internal event Action<bool> MotionChanged;

    internal GraphViewer(){
        AddHandler(Thumb.DragStartedEvent,new DragStartedEventHandler((s,e)=>{thumb=true;StartMotion();}),true);
        AddHandler(Thumb.DragCompletedEvent,new DragCompletedEventHandler((s,e)=>{thumb=false;Settle();}),true);
        settle.Tick+=(s,e)=>{settle.Stop();if(!dragging&&!thumb)SetMoving(false);};
        Unloaded+=(s,e)=>{
            CancelFrame();pressed=null;dragging=thumb=false;
            if(IsMouseCaptured)ReleaseMouseCapture();
            ClearValue(CursorProperty);settle.Stop();SetMoving(false);
        };
    }
    void SetMoving(bool value){
        if(Moving==value)return;
        Moving=value;
        if(MotionChanged!=null)MotionChanged(value);
    }
    void StartMotion(){settle.Stop();SetMoving(true);}
    void Settle(){
        if(dragging||thumb)return;
        settle.Stop();settle.Start();
    }
    protected override void OnScrollChanged(ScrollChangedEventArgs e){
        if(e.HorizontalChange!=0||e.VerticalChange!=0){StartMotion();Settle();}
        base.OnScrollChanged(e);
    }
    protected override void OnPreviewMouseDown(MouseButtonEventArgs e){
        base.OnPreviewMouseDown(e);
        if(e.Handled||pressed!=null||(e.ChangedButton!=MouseButton.Left&&e.ChangedButton!=MouseButton.Middle)||
           (ScrollableWidth<=0&&ScrollableHeight<=0))return;
        var root=Content as Visual;
        var target=e.OriginalSource as Visual;
        if(root==null||target==null||!(target==root||root.IsAncestorOf(target)))return;
        pressed=e.ChangedButton;start=e.GetPosition(this);origin=new Point(HorizontalOffset,VerticalOffset);
        // Let a card handle an ordinary click. Steal its capture only when
        // movement crosses the system drag threshold, cancelling that click.
        if(pressed==MouseButton.Middle||target==root){
            if(CaptureMouse())e.Handled=true;
            else pressed=null;
        }
    }
    internal static Point Destination(Point origin,Vector delta,double width,double height){
        return new Point(Math.Min(width,Math.Max(0,origin.X-delta.X)),Math.Min(height,Math.Max(0,origin.Y-delta.Y)));
    }
    protected override void OnPreviewMouseMove(MouseEventArgs e){
        base.OnPreviewMouseMove(e);
        if(pressed==null)return;
        if((pressed==MouseButton.Left?e.LeftButton:e.MiddleButton)!=MouseButtonState.Pressed){Finish();return;}
        var delta=e.GetPosition(this)-start;
        if(!dragging){
            if(Math.Abs(delta.X)<SystemParameters.MinimumHorizontalDragDistance&&
               Math.Abs(delta.Y)<SystemParameters.MinimumVerticalDragDistance)return;
            if(!IsMouseCaptured&&!CaptureMouse()){pressed=null;return;}
            dragging=true;Cursor=Cursors.SizeAll;StartMotion();
        }
        e.Handled=true;
        QueuePan(Destination(origin,delta,ScrollableWidth,ScrollableHeight));
    }
    internal void QueuePan(Point point){
        pending=point;
        if(queued)return;
        queued=true;
        CompositionTarget.Rendering+=Flush;
    }
    void CancelFrame(){
        if(!queued)return;
        CompositionTarget.Rendering-=Flush;queued=false;
    }
    void Flush(object sender,EventArgs args){
        if(!queued)return;
        CancelFrame();
        // Submit the two axes to the same presenter in one layout pass.
        var info=ScrollInfo;
        if(info==null)return;
        info.SetHorizontalOffset(pending.X);
        info.SetVerticalOffset(pending.Y);
    }
    void Finish(){
        pressed=null;
        if(dragging){
            Flush(null,null);dragging=false;
            ClearValue(CursorProperty);Settle();
        }
        if(IsMouseCaptured)ReleaseMouseCapture();
    }
    protected override void OnPreviewMouseUp(MouseButtonEventArgs e){
        if(e.ChangedButton==pressed){
            if(dragging){
                QueuePan(Destination(origin,e.GetPosition(this)-start,ScrollableWidth,ScrollableHeight));
                e.Handled=true;
            }
            Finish();
        }
        base.OnPreviewMouseUp(e);
    }
    protected override void OnLostMouseCapture(MouseEventArgs e){
        base.OnLostMouseCapture(e);
        if(e.OriginalSource==this&&!IsMouseCaptured)Finish();
    }
}
}
