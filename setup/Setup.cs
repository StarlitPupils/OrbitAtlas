using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;

[assembly: AssemblyTitle("OrbitAtlas 安装程序")]

namespace Orbit {
internal sealed class Setup : Window {
    readonly Button install,browse,remove;
    readonly TextBox folder;
    readonly string previous=Desktop.ApplicationPath;
    readonly TextBlock feedback;
    readonly CheckBox shortcut;
    bool busy;
    internal Setup(){
        Title="OrbitAtlas  ·  安装与卸载  "+ReleaseInfo.Tag;
        U.SetWindow(this,636,581,480,420);
        ResizeMode=ResizeMode.CanMinimize;
        var frame=new Grid{Background=U.B(U.Bg)};
        var sky=Motion.Sky();sky.Opacity=.68;frame.Children.Add(sky);
        var panel=U.Col();
        var name=U.Col(U.Number("OrbitAtlas",32,U.Ink),U.Margin(U.T("科学学习工作台    /    "+ReleaseInfo.Tag,13,U.Aqua,true),0,4,0,5),
            U.T("计算机科学与人工智能     /     数学     /     物理学",12,U.Soft));
        panel.Children.Add(U.Margin(U.End(name,Motion.Atom(86)),0,0,0,19));
        folder=U.Input(previous==null?Desktop.DefaultFolder:Path.GetDirectoryName(previous),1024);
        System.Windows.Automation.AutomationProperties.SetName(folder,"安装位置");
        browse=U.Button("浏览…",Browse);
        var installBox=U.Card(U.Col(
            U.End(U.T("安装位置",15,U.Ink,true),U.T("当前 Windows 用户",12,U.Aqua)),
            U.Margin(U.End(folder,U.Margin(browse,8,0,0,0)),0,10,0,7),
            U.T("可输入或选择文件夹。程序将保存为此目录下的 OrbitAtlas.exe。",12,U.Soft),
            U.Margin(U.Line(),0,15,0,13),
            U.T("学习数据保存在本机",14,U.Mint,true),
            U.Margin(U.T("已有档案可直接使用。更换安装位置、更新和卸载都会保留学习记录。",12,U.Soft),0,5,0,0)),17,"#ED0E2235","#24536B");
        panel.Children.Add(installBox);
        shortcut=new CheckBox{Content=U.T("创建桌面快捷方式",13,U.Ink),IsChecked=true};
        panel.Children.Add(U.Margin(shortcut,1,19,0,0));
        feedback=U.T("安装后将启动 UE5 星图，首次启动需解压本地资源。",12,U.Soft);
        panel.Children.Add(U.Margin(feedback,0,13,0,14));
        install=U.Button(previous!=null?"更新或修复并启动":"一键安装并启动",Install,true);
        install.MinHeight=43;install.IsDefault=true;
        panel.Children.Add(install);
        remove=U.Flat("一键卸载",Remove,U.Gold);
        remove.IsEnabled=previous!=null;
        panel.Children.Add(U.Margin(U.End(U.T(previous==null?"尚未安装":("已安装   "+previous),11,U.Soft),U.Margin(remove,6,0,0,0)),0,12,0,0));
        folder.TextChanged+=(s,e)=>{
            if(previous==null)return;
            feedback.Text=string.Equals(folder.Text.Trim(),Path.GetDirectoryName(previous),StringComparison.OrdinalIgnoreCase)?"安装后将启动 UE5 星图，首次启动需解压本地资源。":"更换目录时，原程序会作为独立副本保留。";
        };
        var content=U.Margin(panel,29,28,29,20);
        frame.Children.Add(new ScrollViewer{Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        Content=frame;Closing+=(s,e)=>e.Cancel=busy;
    }
    void Browse(){
        using(var picker=new System.Windows.Forms.FolderBrowserDialog()){
            picker.Description="选择 OrbitAtlas 安装文件夹";
            picker.ShowNewFolderButton=true;
            if(Directory.Exists(folder.Text))picker.SelectedPath=folder.Text;
            if(picker.ShowDialog()==System.Windows.Forms.DialogResult.OK)folder.Text=picker.SelectedPath;
        }
    }
    void Remove(){
        if(previous==null||busy)return;
        if(Desktop.IsRunning()){feedback.Text="请先退出 OrbitAtlas，再卸载。";return;}
        if(MessageBox.Show(this,"卸载已安装的 OrbitAtlas 及对应快捷方式？\n\n"+previous+
            "\n\n本地学习档案和文件夹中的其他文件将保留。","卸载 OrbitAtlas",
            MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        try{
            Desktop.RemoveInstalled(previous);
            MessageBox.Show(this,"已卸载 OrbitAtlas，本地学习档案已保留。","OrbitAtlas");Close();
        }catch(Exception ex){feedback.Text="卸载未完成。"+ex.GetBaseException().Message;feedback.Foreground=U.B(U.Gold);}
    }
    async void Install(){
        if(busy)return;
        if(Desktop.IsRunning()){feedback.Text="OrbitAtlas 正在运行，请先退出再安装。";return;}
        busy=true;folder.IsEnabled=browse.IsEnabled=remove.IsEnabled=shortcut.IsEnabled=install.IsEnabled=false;
        feedback.Text="正在校验安装包并安装 OrbitAtlas…";feedback.Foreground=U.B(U.Mint);
        try{
            string target=Desktop.ResolveTarget(folder.Text);
            await Task.Run(()=>{
                using(var deploy=new Deployment(target,false))deploy.Apply(Deployment.Launch);
            });
            string warning=Deployment.Integrate(target,shortcut.IsChecked==true);
            if(previous!=null&&!Desktop.Same(previous,target)&&Desktop.Same(Desktop.ApplicationPath,target)){
                try{Desktop.RemoveLinks(previous);}catch(Exception ex){warning+="\n请检查旧快捷方式。"+ex.Message;}
            }
            if(warning!="")MessageBox.Show(this,warning,"OrbitAtlas 已安装");
            busy=false;Close();
        }catch(Exception ex){
            feedback.Foreground=U.B(U.Gold);feedback.Text="安装未完成。"+ex.GetBaseException().Message;
        }finally{
            busy=false;folder.IsEnabled=browse.IsEnabled=shortcut.IsEnabled=install.IsEnabled=true;
            remove.IsEnabled=previous!=null;
        }
    }
    [STAThread] public static int Main(string[] args){
        try{
            bool owner;
            using(var mutex=new Mutex(true,ReleaseInfo.SetupMutex,out owner)){
                if(!owner)throw new InvalidOperationException("OrbitAtlas安装程序已在运行。");
                int id;
                if(args.Length==3&&args[0]=="--update"&&int.TryParse(args[1],out id)){
                    string warning=Deployment.Update(id,args[2]);
                    if(warning!="")MessageBox.Show(warning,"OrbitAtlas已更新");
                    return 0;
                }
                if(args.Length!=0)throw new InvalidOperationException("安装参数无效，请直接打开安装包。");
                var app=new Application();
                using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("theme"))
                    app.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Load(stream));
                return app.Run(new Setup());
            }
        }catch(Exception ex){
            MessageBox.Show("安装或更新未完成。\n"+ex.GetBaseException().Message+"\n请从 GitHub 发布页下载正式版重试。","OrbitAtlas",MessageBoxButton.OK,MessageBoxImage.Warning);return 1;
        }
    }
}
}
