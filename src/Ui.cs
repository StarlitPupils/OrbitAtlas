using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Automation;

namespace Orbit {
internal static class U {
    public const string Bg="#060E1D", Side="#091426", Surface="#0E2035", Field="#0A182B", Edge="#223F59", Ink="#EBF6FF",
        Soft="#BDCEE2", Muted="#91A9C3", Mint="#50E7F1", Aqua="#86EAFB", Gold="#F3C383", Lilac="#B6AEFF";
    public static readonly string[] Colors={Mint,"#87D5E2","#90C9EB","#B1B9EE","#E9B8D3","#92DEEA","#E9CDA3","#8ED9E5"};
    static readonly Dictionary<string,SolidColorBrush> brushes=new Dictionary<string,SolidColorBrush>();
    public static SolidColorBrush B(string color) {
        SolidColorBrush brush;
        if(!brushes.TryGetValue(color,out brush)){
            brush=new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));brush.Freeze();brushes[color]=brush;
        }
        return brush;
    }
    public static TextBlock T(string text,double size=13,string color=Ink,bool bold=false) {
        return new TextBlock{Text=text,FontSize=size,Foreground=B(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
            TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center};
    }
    public static TextBlock Number(string value,double size=27,string color=Ink) {
        var t=T(value,size,color);t.FontFamily=new FontFamily("Bahnschrift, Segoe UI, Microsoft YaHei UI");return t;
    }
    public static TextBlock Icon(string glyph,double size=16,string color=Soft) {
        var t=T(glyph,size,color);t.FontFamily=new FontFamily("Segoe MDL2 Assets");t.TextWrapping=TextWrapping.NoWrap;return t;
    }
    public static T Margin<T>(T v,double l,double t,double r,double b) where T:FrameworkElement {v.Margin=new Thickness(l,t,r,b);return v;}
    public static StackPanel Col(params UIElement[] children) {var p=new StackPanel();foreach(var c in children)if(c!=null)p.Children.Add(c);return p;}
    public static StackPanel Row(params UIElement[] children) {var p=Col(children);p.Orientation=Orientation.Horizontal;p.VerticalAlignment=VerticalAlignment.Center;return p;}
    public static WrapPanel Wrap(params UIElement[] children) {var p=new WrapPanel();foreach(var c in children)if(c!=null)p.Children.Add(c);return p;}
    public static Grid End(UIElement left,UIElement right) {
        var g=new Grid();g.ColumnDefinitions.Add(new ColumnDefinition());g.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        g.Children.Add(left);Grid.SetColumn(right,1);g.Children.Add(right);return g;
    }
    public static Grid Parts(UIElement left,UIElement right,double lhs=1,double rhs=1,double gap=14) {
        var g=new Grid();
        foreach(double w in new[]{lhs,0,rhs})g.ColumnDefinitions.Add(new ColumnDefinition{Width=w==0?new GridLength(gap):new GridLength(w,GridUnitType.Star)});
        g.Children.Add(left);Grid.SetColumn(right,2);g.Children.Add(right);return g;
    }
    public static Border Card(UIElement child,double pad=18,string fill=Surface,string line=Edge,double radius=9) {
        return new Border{Background=B(fill),BorderBrush=B(line),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(radius),
            Padding=new Thickness(pad),Child=child};
    }
    public static Border Line(){return new Border{Height=1,Background=B(Edge)};}
    static Button ActionButton(string title,Action click) {
        var button=new Button{HorizontalContentAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
        button.Click+=(s,e)=>click();AutomationProperties.SetName(button,title);return button;
    }
    public static Button Button(string title,Action click,bool primary=false,string glyph=null) {
        var b=ActionButton(title,click);
        string c=primary?"#092129":Ink;
        var caption=T(title,13,c,true);
        b.Content=glyph==null?(UIElement)caption:Row(Margin(Icon(glyph,15,c),0,0,8,0),caption);
        if(primary){b.Background=B(Mint);b.BorderBrush=B(Mint);}
        return b;
    }
    public static Button Flat(string title,Action click,string color=Soft) {
        return FlatContent(title,click,T(title,12,color));
    }
    // Rich buttons supply their own visual while retaining the accessible name.
    public static Button FlatContent(string title,Action click,UIElement content) {
        var b=ActionButton(title,click);
        b.Content=content;b.Background=Brushes.Transparent;b.BorderBrush=Brushes.Transparent;
        b.Padding=new Thickness(7,5,7,5);return b;
    }
    public static Border Pill(string text,string color=Mint,string bg="#15344A"){
        var b=Card(T(text,11,color),0,bg,bg,4);b.Padding=new Thickness(7,3,7,3);b.HorizontalAlignment=HorizontalAlignment.Left;b.VerticalAlignment=VerticalAlignment.Center;return b;
    }
    public static Border Bar(double ratio,string color=Mint,double height=5) {
        ratio=Math.Max(0,Math.Min(1,ratio));
        var g=new Grid();g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(ratio,GridUnitType.Star)});
        g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1-ratio,GridUnitType.Star)});
        g.Children.Add(new Border{CornerRadius=new CornerRadius(2),Background=B(color)});
        return new Border{Height=height,Background=B("#234158"),CornerRadius=new CornerRadius(2),Child=g};
    }
    public static ComboBox Select(IEnumerable<string> values,int selected=0){
        var cb=new ComboBox{FontSize=13};foreach(string s in values)cb.Items.Add(s);
        if(cb.Items.Count>0)cb.SelectedIndex=Math.Max(0,Math.Min(cb.Items.Count-1,selected));return cb;
    }
    public static TextBox Input(string value="",int limit=160){
        return new TextBox{Text=value??"",MaxLength=limit,FontSize=13,VerticalContentAlignment=VerticalAlignment.Center};
    }
    public static TextBox Memo(string value="",int height=66){
        var t=Input(value,6000);t.AcceptsReturn=true;t.TextWrapping=TextWrapping.Wrap;t.Height=height;t.VerticalContentAlignment=VerticalAlignment.Top;
        t.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;return t;
    }
    public static FrameworkElement Search(TextBox box,string hint) {
        var g=new Grid();var icon=Icon("\uE721",14,Muted);icon.HorizontalAlignment=HorizontalAlignment.Left;icon.Margin=new Thickness(11,0,0,0);
        box.Padding=new Thickness(32,7,8,7);AutomationProperties.SetName(box,hint);g.Children.Add(box);g.Children.Add(icon);icon.IsHitTestVisible=false;
        var mark=Margin(T(hint,12,Muted),32,0,7,0);mark.IsHitTestVisible=false;g.Children.Add(mark);
        Action update=()=>mark.Visibility=box.Text.Length==0?Visibility.Visible:Visibility.Collapsed;box.TextChanged+=(s,e)=>update();update();return g;
    }
    public static StackPanel FieldBox(string label,FrameworkElement control){
        AutomationProperties.SetName(control,label);
        return Margin(Col(Margin(T(label,12,Soft,true),0,0,0,6),control),0,0,0,13);
    }
    public static void SetWindow(Window w,double width,double height,double minWidth=620,double minHeight=480) {
        var wa=SystemParameters.WorkArea;
        w.Width=Math.Min(width,wa.Width);w.Height=Math.Min(height,wa.Height);w.MinWidth=Math.Min(minWidth,wa.Width);w.MinHeight=Math.Min(minHeight,wa.Height);
        w.Background=B(Bg);w.Foreground=B(Ink);w.FontFamily=new FontFamily("Microsoft YaHei UI, Segoe UI");w.FontSize=13;
        w.UseLayoutRounding=true;w.SnapsToDevicePixels=true;w.WindowStartupLocation=WindowStartupLocation.CenterScreen;
        w.SourceInitialized+=(s,e)=>{try{int on=1;DwmSetWindowAttribute(new WindowInteropHelper(w).Handle,20,ref on,4);}catch(DllNotFoundException){}};
    }
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int val,int size);
    public static void Fill(Panel p,params UIElement[] els){p.Children.Clear();foreach(var e in els)p.Children.Add(e);}
    public static string Join(IEnumerable<string> a){return string.Join("、",a);}
    public static string Short(string s,int max){s=(s??"").Replace("\r"," ").Replace("\n"," ");return s.Length<=max?s:s.Substring(0,max-1)+"…";}
}
}
