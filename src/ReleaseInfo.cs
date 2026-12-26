using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

[assembly: AssemblyTitle("OrbitAtlas")]

namespace Orbit {
internal partial class MainWindow {
    void Updates(){Settings(true);}
    void Settings(bool updatesFirst){
        var d=new FormWindow(this,updatesFirst?"版本与更新":"设置","OrbitAtlas    ·    "+ReleaseInfo.Tag,696,644,"关闭");
        var desktop=U.T(Desktop.Installed?"已为当前用户安装":"便携版  ·  快捷方式指向当前位置，移动程序后请重新创建。",12,U.Soft);
        var shortcut=U.Button("创建桌面快捷方式",()=>{
            try{
                string path=Desktop.Shortcut(Desktop.Running);
                desktop.Text="快捷方式已就绪\n"+path;desktop.Foreground=U.B(U.Mint);
            }catch(Exception ex){
                desktop.Text="无法创建快捷方式。"+ex.GetBaseException().Message;desktop.Foreground=U.B(U.Gold);
            }
        },true,"\uE8A7");
        var start=U.Card(U.Col(U.End(U.T("桌面启动",16,U.Ink,true),shortcut),U.Margin(desktop,0,9,0,0),
            U.Margin(U.T(Desktop.Running,12,U.Muted),0,6,0,0)),16);
        var folder=U.Button("打开数据目录",()=>OpenPath(dataDir),false,"\uE838");
        var local=U.Card(U.Col(U.End(U.T("本地学习档案",16,U.Ink,true),folder),
            U.Margin(U.T(dataDir,12,U.Aqua),0,8,0,6),U.T("学习记录、笔记和设置保存在此电脑。更新和卸载都保留此目录。",12,U.Soft)),16);

        var status=U.T("当前版本  "+ReleaseInfo.Tag,15,U.Aqua,true);
        var message=U.T("从 GitHub 获取最新正式版。下载后校验安装包，保留程序位置并重新启动。",12,U.Soft);
        var notes=U.T("",12,U.Soft);
        var check=U.Button("检查新版本",()=>{},true);
        var open=U.Flat("GitHub 发布页  ↗",()=>OpenPath(ReleaseInfo.Releases),U.Aqua);
        var update=U.Button("下载更新并重启",()=>{},true);
        var cancel=U.Flat("取消下载",()=>{},U.Gold);
        update.Visibility=cancel.Visibility=Visibility.Collapsed;
        var progress=U.Col();var commands=U.Wrap(U.Margin(check,0,0,8,5),U.Margin(update,0,0,8,5),cancel,open);
        var box=U.Card(U.Col(U.End(U.T("软件更新",16,U.Ink,true),status),
            U.Margin(message,0,10,0,8),progress,U.Margin(commands,0,5,0,0),notes),16,"#102638","#24536B");
        if(updatesFirst)d.Fields.Children.Add(U.Margin(box,0,3,0,10));
        d.Fields.Children.Add(U.Margin(start,0,3,0,10));
        d.Fields.Children.Add(U.Margin(local,0,0,0,10));
        if(!updatesFirst)d.Fields.Children.Add(box);
        if(EngineBundle.Available)d.Fields.Children.Add(U.Margin(U.Card(U.Col(
            U.End(U.T("OrbitAtlas  ·  Unreal Engine 5.7",15,U.Ink,true),U.Flat("引擎与第三方声明",()=>{
                var info=new FormWindow(d,"引擎与第三方声明","OrbitAtlas  ·  "+ReleaseInfo.Tag,780,640,"关闭");
                foreach(string name in new[]{"engine-terms","engine-licenses"}){
                    using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
                    using(var reader=new StreamReader(stream)){
                        info.Fields.Children.Add(U.Margin(U.T(reader.ReadToEnd(),13,U.Soft),0,8,0,14));
                    }
                }
                info.ShowDialog();
            },U.Aqua)),
            U.Margin(U.T("按住 Shift 启动可进入兼容工作台。AI 导学在本机按学科分类、检索知识点并结合先修条件排序。",12,U.Soft),0,6,0,6),
            U.T("引擎技术仅供在本产品内使用。在适用法律允许的范围内，提供方对该技术不作任何陈述、保证或条件承诺，也不承担相关责任。",12,U.Muted)),16),0,12,0,0));

        OnlineUpdate available=null;CancellationTokenSource work=null;
        bool restarting=false,canceled=false;
        d.Closing+=(s,e)=>{if(restarting){e.Cancel=true;return;}if(work!=null)work.Cancel();};
        cancel.Click+=(s,e)=>{if(work!=null){canceled=true;work.Cancel();}};
        check.Click+=async(s,e)=>{
            if(work!=null)return;
            work=new CancellationTokenSource(TimeSpan.FromSeconds(20));
            check.IsEnabled=false;update.Visibility=Visibility.Collapsed;
            status.Text="正在检查…";notes.Text="";message.Text="正在读取 GitHub 发布信息。";message.Foreground=U.B(U.Soft);
            try{
                available=await OnlineUpdate.Check(work.Token);
                if(!d.IsVisible)return;
                status.Text=available.Newer?"可更新至 "+available.Tag:"当前已是最新版本  "+ReleaseInfo.Tag;
                notes.Text=available.Notes;
                if(!available.Newer)message.Text="无需更新。学习记录保存在本机。";
                else if(available.Package==null)message.Text="此版本缺少可校验的安装包，请查看发布页。";
                else{
                    message.Text="当前 "+ReleaseInfo.Tag+"    ·    下载 "+(available.Package.size/1048576.0).ToString("0.00")+" MB。安装后会自动重启 OrbitAtlas。";
                    update.Visibility=Visibility.Visible;
                }
            }catch(Exception){
                status.Text="暂时无法读取发布信息";message.Foreground=U.B(U.Gold);
                message.Text="请检查网络后重试，或打开 GitHub 发布页。本地记录和程序未更改。";
            }finally{work.Dispose();work=null;check.IsEnabled=true;}
        };
        update.Click+=async(s,e)=>{
            if(work!=null||available==null||!available.Newer||available.Package==null)return;
            canceled=false;work=new CancellationTokenSource(TimeSpan.FromMinutes(3));
            check.IsEnabled=update.IsEnabled=false;cancel.Visibility=Visibility.Visible;
            message.Text="正在下载更新…";message.Foreground=U.B(U.Aqua);
            string token=Guid.NewGuid().ToString("N"),file=Desktop.TempFile(token);
            bool accepted=false,created=false;
            var indicator=new Progress<double>(fraction=>{
                if(work==null||!d.IsVisible||restarting||cancel.Visibility!=Visibility.Visible)return;
                message.Text="正在下载 "+available.Tag+"    ·    "+Model.Percent(fraction);
                U.Fill(progress,U.Margin(U.Bar(fraction),0,0,0,5));
            });
            try{
                using(var stream=new FileStream(file,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None,65536,true)){
                    created=true;
                    await available.Download(stream,indicator,work.Token);
                }
                work.Token.ThrowIfCancellationRequested();
                restarting=true;cancel.Visibility=Visibility.Collapsed;d.Accept.IsEnabled=false;
                message.Text="校验完成，正在准备重启。";
                accepted=await Task.Run(()=>{
                    using(var locked=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.Read)){
                        if("sha256:"+Desktop.Digest(locked)!=available.Package.digest.ToLowerInvariant())throw new InvalidDataException("安装包已更改。");
                        available.VerifyInstaller(file);
                        return OnlineUpdate.PrepareRestart(token);
                    }
                });
                if(!accepted)throw new IOException("安装程序未就绪，请检查程序目录是否可写。");
            }catch(Exception ex){
                message.Foreground=U.B(U.Gold);
                message.Text=canceled?"已取消下载，继续使用当前版本。":
                    "更新未完成，当前版本仍可使用。"+(ex is InvalidDataException||ex is IOException?ex.Message:"请检查网络后重试，或从发布页下载安装包。");
            }finally{
                if(!accepted&&created)Desktop.TryDelete(file);
                work.Dispose();work=null;restarting=false;
                cancel.Visibility=Visibility.Collapsed;progress.Children.Clear();
                check.IsEnabled=update.IsEnabled=d.Accept.IsEnabled=true;
            }
            if(accepted){d.DialogResult=true;Close();}
        };
        if(Desktop.Installed){
            var remove=U.Flat("一键卸载",()=>{
                if(work!=null){d.Fail("请先完成或取消当前更新。");return;}
                try{if(Desktop.AskRemoval()){d.DialogResult=true;Close();}}
                catch(Exception ex){d.Fail(ex.GetBaseException().Message);}
            },U.Gold);
            d.Extra.Children.Add(remove);
        }
        d.ShowDialog();
    }
}
}
