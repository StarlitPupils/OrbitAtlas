using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Orbit {
internal partial class MainWindow {
    static string SceneColor(Library data){
        return data.IsPhysics?"#FFD199":data.IsMath?"#CFBAFF":"#6BF2F4";
    }
    static string SceneLabel(Library data){
        return data.IsPhysics?"PHYSICS":data.IsMath?"MATHEMATICS":"COMPUTER SCIENCE  /  AI";
    }
    void InspectScene(Profile profile){
        var data=profile.M.Data;
        string question=data.IsPhysics?"从一颗原子到一片星系，尺度变了，哪些规律依然成立？":
            data.IsMath?"沿着莫比乌斯带的边缘前行，要绕几圈才能回到起点？":"当星光变成数据，机器能从中看出怎样的宇宙？";
        var d=new Window{Title=profile.DisplayName+" · OrbitAtlas",Owner=this,ShowInTaskbar=false};
        U.SetWindow(d,1050,688,490,340);
        d.WindowStartupLocation=WindowStartupLocation.CenterOwner;
        var exit=U.Button("返回",()=>d.DialogResult=false,false,"\uE72B");
        exit.IsCancel=true;
        var info=U.Col(U.T(profile.DisplayName,18,U.Ink,true),U.Margin(U.T(question,13,SceneColor(data)),0,5,0,0));
        var footer=U.Margin(U.End(info,U.Margin(exit,16,0,0,0)),25,15,25,18);
        var content=new DockPanel{Background=U.B("#050F22")};
        DockPanel.SetDock(footer,Dock.Bottom);content.Children.Add(footer);
        content.Children.Add(new SubjectScene(data.Curriculum));
        d.Content=content;
        var playback=Motion.For(this);
        playback.Covered=true;
        try{d.ShowDialog();}
        finally{playback.Covered=false;}
    }
    FrameworkElement SceneButton(Profile profile,bool banner){
        var stage=new Grid{Height=banner?140:178,Background=U.B("#050F22"),ClipToBounds=true};
        stage.Children.Add(new SubjectScene(profile.M.Data.Curriculum,scroller));
        if(!banner){
            var shade=new LinearGradientBrush(Color.FromArgb(0,9,24,46),U.B("#09182E").Color,90);
            stage.Children.Add(new Border{Height=31,Background=shade,VerticalAlignment=VerticalAlignment.Bottom});
        }
        var button=U.FlatContent("放大画面 "+profile.DisplayName,()=>InspectScene(profile),stage);
        button.Padding=new Thickness(0);button.BorderThickness=new Thickness(0);
        button.HorizontalContentAlignment=HorizontalAlignment.Stretch;
        var expand=U.Card(U.Icon("\uE740",13,U.Ink),5,"#AD0A1A30","#506DA9CD",5);
        expand.VerticalAlignment=VerticalAlignment.Bottom;expand.HorizontalAlignment=HorizontalAlignment.Right;
        expand.Opacity=.65;stage.Children.Add(U.Margin(expand,0,0,8,8));
        button.MouseEnter+=(s,e)=>expand.Opacity=1;
        button.MouseLeave+=(s,e)=>expand.Opacity=.65;
        stage.SizeChanged+=(s,e)=>{
            double h=banner?Math.Min(180,Math.Max(126,e.NewSize.Width*.39)):Math.Max(160,Math.Min(296,e.NewSize.Width*.556));
            if(Math.Abs(h-stage.Height)>.8)stage.Height=Math.Round(h);
        };
        button.ToolTip="放大查看 · "+profile.DisplayName;
        return button;
    }
    FrameworkElement SubjectHeading(StackPanel title,FrameworkElement action){
        var button=SceneButton(subject,true);
        var blend=new LinearGradientBrush();
        blend.GradientStops.Add(new GradientStop(Colors.Transparent,0));
        blend.GradientStops.Add(new GradientStop(Colors.Black,.25));
        blend.GradientStops.Add(new GradientStop(Colors.Black,.97));
        button.OpacityMask=blend;
        if(action!=null){
            action.HorizontalAlignment=HorizontalAlignment.Left;
            title.Children.Add(U.Margin(action,0,13,0,0));
        }
        title.VerticalAlignment=VerticalAlignment.Center;
        var grid=U.Parts(U.Margin(title,18,11,0,12),button,1.21,1,4);
        grid.ClipToBounds=true;
        grid.SizeChanged+=(s,e)=>grid.Clip=new RectangleGeometry(new Rect(e.NewSize),10,10);
        return U.Margin(U.Card(grid,0,"#0B1B32","#23415F",10),0,-6,0,16);
    }
}
}
