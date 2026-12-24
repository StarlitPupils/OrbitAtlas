using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Orbit {
internal sealed partial class RouteDiagram {
    sealed class Card : Button {
        readonly TextBlock title=U.T("",13,U.Ink,true),caption=U.T("",10,U.Soft);
        readonly TextBlock sample;
        internal RouteStation Node;
        internal Card(Cards owner,bool overview){
            SetResourceReference(StyleProperty,typeof(Button));
            Width=CardWidth;Height=CardHeight;Padding=new Thickness(9,4,9,4);
            HorizontalContentAlignment=HorizontalAlignment.Stretch;
            title.TextWrapping=TextWrapping.NoWrap;title.TextTrimming=TextTrimming.CharacterEllipsis;
            var labels=U.Col(title);
            if(overview){
                sample=U.T("",11,U.Soft);
                sample.TextWrapping=TextWrapping.NoWrap;sample.TextTrimming=TextTrimming.CharacterEllipsis;
                labels.Children.Add(sample);
            }
            labels.Children.Add(U.Margin(caption,0,2,0,0));Content=labels;
            Click+=(s,e)=>{if(Node!=null)owner.open(Node);};
            MouseEnter+=(s,e)=>owner.Hover(Node);
            MouseLeave+=(s,e)=>owner.Hover(null);
            GotKeyboardFocus+=(s,e)=>{if(Mouse.LeftButton!=MouseButtonState.Pressed)owner.Focus(Node);};
            LostKeyboardFocus+=(s,e)=>owner.Focus(null);
            ToolTipOpening+=(s,e)=>{if(owner.viewer.Moving)e.Handled=true;};
        }
        internal void Bind(RouteStation node){
            Node=node;
            AutomationProperties.SetName(this,node.Title);
            title.Text=node.Title;caption.Text=node.Caption;
            caption.Foreground=U.B(node.Lit>0?U.Aqua:node.Done>0?U.Gold:U.Soft);
            if(sample!=null){
                sample.Text=node.Sample;
                string preview=string.Join("、",node.Topics.Take(3).Select(t=>U.Short(t.Name,21)));
                ToolTip=node.Area+" · "+StageTitle(node.Layer)+"\n"+preview+(node.Topics.Count>3?" 等 "+node.Topics.Count+" 项":"");
            }else ToolTip=node.Title+"\n"+node.Area+" · "+node.Caption;
            Background=U.B(node.Lit>0?"#123840":"#102731");BorderBrush=U.B(BorderColor(node));
            SetValue(Canvas.LeftProperty,node.X);SetValue(Canvas.TopProperty,node.Y);
            Opacity=1;Visibility=Visibility.Visible;
        }
    }

    // A station occupies one grid slot. Retain the visible slots, a small
    // overscan strip and the keyboard-focused card. Reuse controls when
    // moving to another part of the diagram instead of recreating templates.
    sealed class Cards {
        readonly RouteDiagram diagram;
        internal readonly GraphViewer viewer;
        readonly Canvas canvas;
        readonly RouteInk ink;
        internal readonly Action<RouteStation> open;
        readonly Dictionary<Point,RouteStation> slots=new Dictionary<Point,RouteStation>();
        readonly Dictionary<RouteStation,Card> visible=new Dictionary<RouteStation,Card>();
        readonly Stack<Card> unused=new Stack<Card>();
        readonly ILookup<RouteStation,RouteLink> incident;
        readonly DispatcherTimer hover=new DispatcherTimer(DispatcherPriority.Background){
            Interval=TimeSpan.FromMilliseconds(55)};
        RouteStation active,candidate;
        Int32Rect previous;
        internal Cards(RouteDiagram diagram,GraphViewer viewer,Canvas canvas,RouteInk ink,Action<RouteStation> open){
            this.diagram=diagram;this.viewer=viewer;this.canvas=canvas;this.ink=ink;this.open=open;
            foreach(var node in diagram.stations)slots.Add(Slot(node),node);
            incident=diagram.links.SelectMany(link=>new[]{link.From,link.To},(link,node)=>new{link,node})
                .ToLookup(x=>x.node,x=>x.link);
            hover.Tick+=(s,e)=>Focus(candidate);
            viewer.MotionChanged+=moving=>{
                Focus(null);
                if(!moving&&canvas.IsLoaded){
                    var target=visible.Values.FirstOrDefault(c=>c.IsMouseOver);
                    if(target!=null)Hover(target.Node);
                }
            };
            canvas.Loaded+=(s,e)=>Refresh();
            canvas.Unloaded+=(s,e)=>hover.Stop();
            viewer.ScrollChanged+=(s,e)=>{if(e.OriginalSource==viewer)Refresh();};
        }
        static Point Slot(RouteStation n){return new Point((int)(n.X/Column),(int)(n.Y/Row));}
        void Refresh(){
            ink.Refresh();
            int left=Math.Max(0,(int)(viewer.HorizontalOffset/Column)-1);
            int top=Math.Max(0,(int)(viewer.VerticalOffset/Row)-1);
            int right=(int)((viewer.HorizontalOffset+viewer.ViewportWidth)/Column)+1;
            int bottom=(int)((viewer.VerticalOffset+viewer.ViewportHeight)/Row)+1;
            var next=new Int32Rect(left,top,right-left+1,bottom-top+1);
            if(next==previous)return;
            previous=next;
            foreach(var card in visible.Values.ToArray()){
                var slot=Slot(card.Node);
                if(slot.X>=left&&slot.X<=right&&slot.Y>=top&&slot.Y<=bottom)continue;
                if(card.IsKeyboardFocusWithin||card.IsMouseCaptured)continue;
                visible.Remove(card.Node);card.Node=null;card.Visibility=Visibility.Collapsed;
                AutomationProperties.SetName(card,"");card.ToolTip=null;unused.Push(card);
            }
            for(int y=top;y<=bottom;y++)for(int x=left;x<=right;x++){
                RouteStation node;
                if(!slots.TryGetValue(new Point(x,y),out node)||visible.ContainsKey(node))continue;
                Card card;
                if(unused.Count>0)card=unused.Pop();
                else {card=new Card(this,diagram.Overview);canvas.Children.Add(card);}
                card.Bind(node);card.TabIndex=y*(int)(diagram.Width/Column+1)+x;visible.Add(node,card);
            }
            if(active!=null)Focus(null);
        }
        internal void Hover(RouteStation node){
            hover.Stop();
            if(viewer.Moving||!canvas.IsLoaded)return;
            candidate=node;hover.Start();
        }
        internal void Focus(RouteStation node){
            hover.Stop();candidate=null;
            if(viewer.Moving)node=null;
            if(active==node)return;
            active=node;
            if(node==null){
                ink.Highlight(null);
                foreach(var card in visible.Values)card.Opacity=1;
                return;
            }
            var edges=incident[node];
            ink.Highlight(edges);
            var adjacent=new HashSet<RouteStation>{node};
            foreach(var link in edges){adjacent.Add(link.From);adjacent.Add(link.To);}
            foreach(var pair in visible)pair.Value.Opacity=adjacent.Contains(pair.Key)?1:.4;
        }
    }
}
}
