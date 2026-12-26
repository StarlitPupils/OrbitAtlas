using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using Microsoft.Win32;

namespace Orbit {
// The application and the per-user installer share the same paths. Neither the
// installer nor the uninstaller needs access to the learning repository.
internal static class Desktop {
    internal static readonly string DefaultFolder=Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","OrbitAtlas");
    internal const string FileName="OrbitAtlas.exe";
    internal static string ResolveTarget(string folder){
        string path=(folder??"").Trim().Trim('"');
        if(path.Length<3||!char.IsLetter(path[0])||path[1]!=':'||(path[2]!='\\'&&path[2]!='/')||path.IndexOf(':',2)!=-1)
            throw new ArgumentException("请选择本机磁盘上的完整目录，如 D:\\Apps\\OrbitAtlas。");
        path=Path.GetFullPath(path);
        if(File.Exists(path))throw new ArgumentException("请选择文件夹，而非文件。");
        return Path.Combine(path,FileName);
    }
    internal static string ApplicationPath {
        get {
            using(var key=Registry.CurrentUser.OpenSubKey(Key)){
                if(key==null)return null;
                string folder=key.GetValue("InstallLocation") as string;
                if(string.IsNullOrEmpty(folder))return null;
                string file;
                try{file=ResolveTarget(folder);}catch(ArgumentException){return null;}catch(IOException){return null;}
                string command=key.GetValue("UninstallString") as string;
                return File.Exists(file)&&command=="\""+file+"\" --uninstall"?file:null;
            }
        }
    }
    internal static string Running {get{return Assembly.GetExecutingAssembly().Location;}}
    internal static bool Installed {get{return Same(Running,ApplicationPath);}}
    const string Key=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\OrbitAtlas";
    static string Programs {get{return Environment.GetFolderPath(Environment.SpecialFolder.Programs);}}
    static string DesktopFolder {get{return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);}}
    internal static bool Same(string first,string second){
        return !string.IsNullOrEmpty(first)&&!string.IsNullOrEmpty(second)&&
            string.Equals(Path.GetFullPath(first),Path.GetFullPath(second),StringComparison.OrdinalIgnoreCase);
    }
    internal static string Digest(Stream input){
        using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").ToLowerInvariant();
    }
    internal static string Digest(string path){
        using(var stream=File.OpenRead(path))return Digest(stream);
    }
    internal static Version CheckApplication(string path){
        var app=AssemblyName.GetAssemblyName(path);
        if((app.Name!="OrbitAtlas"&&app.Name!="SCIpower")||FileVersionInfo.GetVersionInfo(path).ProductName!=app.Name)
            throw new InvalidDataException("目标文件不是 OrbitAtlas，已停止操作。");
        return app.Version;
    }
    internal static bool IsRunning(){
        Mutex mutex;
        if(!Mutex.TryOpenExisting(ReleaseInfo.DesktopMutex,out mutex))return false;
        mutex.Dispose();return true;
    }
    // Use Windows known folders, including redirected desktops. Never overwrite
    // a shortcut belonging to another program or another portable installation.
    internal static string Link(string folder,string target,bool remove,bool removalLink=false){
        if(string.IsNullOrWhiteSpace(folder)||!Directory.Exists(folder)){
            if(remove)return null;
            throw new DirectoryNotFoundException("找不到 Windows 快捷方式目录。");
        }
        var type=Type.GetTypeFromProgID("WScript.Shell",true);
        dynamic shell=Activator.CreateInstance(type);
        try {
            string available=null;
            string arguments=removalLink?"--uninstall":"";
            var names=removalLink?new[]{"卸载 OrbitAtlas.lnk","Uninstall OrbitAtlas.lnk"}:
                new[]{"OrbitAtlas.lnk","OrbitAtlas (当前用户).lnk","OrbitAtlas (2).lnk"};
            foreach(var name in names){
                var path=Path.Combine(folder,name);
                if(!File.Exists(path)){if(available==null)available=path;continue;}
                dynamic old=shell.CreateShortcut(path);
                bool ours;
                try{ours=Same((string)old.TargetPath,target)&&((string)old.Arguments??"")==arguments;}
                finally{Marshal.FinalReleaseComObject(old);}
                if(!ours)continue;
                if(remove){File.Delete(path);continue;}
                return path;
            }
            if(remove)return null;
            if(available==null)throw new IOException("同名快捷方式已由其他程序使用。");
            dynamic link=shell.CreateShortcut(available);
            try{
                link.TargetPath=target;link.Arguments=arguments;link.WorkingDirectory=Path.GetDirectoryName(target);
                link.IconLocation=target+",0";link.Description=removalLink?"卸载 OrbitAtlas":"OrbitAtlas · 科学学习工作台";link.Save();
            }finally{Marshal.FinalReleaseComObject(link);}
            if(!File.Exists(available))throw new IOException("快捷方式未能保存。");
            return available;
        }finally{Marshal.FinalReleaseComObject(shell);}
    }
    internal static string Shortcut(string target){return Link(DesktopFolder,target,false);}
    internal static void Register(string file){
        using(var key=Registry.CurrentUser.CreateSubKey(Key)){
            key.SetValue("DisplayName","OrbitAtlas");
            key.SetValue("DisplayVersion",ReleaseInfo.Current.ToString(3));
            key.SetValue("Publisher","StarlitPupils");
            key.SetValue("InstallLocation",Path.GetDirectoryName(file));
            key.SetValue("DisplayIcon","\""+file+"\",0");
            key.SetValue("UninstallString","\""+file+"\" --uninstall");
            key.SetValue("URLInfoAbout","https://github.com/StarlitPupils/OrbitAtlas");
            key.SetValue("EstimatedSize",(int)((new FileInfo(file).Length+1023)/1024),RegistryValueKind.DWord);
            key.SetValue("NoModify",1,RegistryValueKind.DWord);
            key.SetValue("NoRepair",1,RegistryValueKind.DWord);
        }
    }
    internal static void StartMenu(string file){Link(Programs,file,false);}
    internal static void RemovalShortcut(string file){Link(Path.GetDirectoryName(file),file,false,true);}
    internal static void RemoveLinks(string target){
        Link(DesktopFolder,target,true);Link(Programs,target,true);
        Link(Path.GetDirectoryName(target),target,true,true);
    }
    internal static string TempFile(string token){
        Guid id;
        if(!Guid.TryParseExact(token,"N",out id))throw new ArgumentException("安装标识无效。");
        return Path.Combine(Path.GetTempPath(),"OrbitAtlas-"+id.ToString("N")+".exe");
    }
    internal static string EventName(string token){
        return @"Local\OrbitAtlas.Ready."+Guid.ParseExact(token,"N").ToString("N");
    }
    internal static void TryDelete(string path){
        try{File.Delete(path);}catch(IOException){}catch(UnauthorizedAccessException){}
    }
    internal static void RemoveInstalled(string target){
        if(!Same(target,ApplicationPath)||IsRunning())throw new IOException("请先退出 OrbitAtlas，并确认安装位置未改变。");
        CheckApplication(target);
        RemoveLinks(target);
        File.Delete(target);
#if ORBIT_ENGINE
        EngineBundle.RemoveCache();
#endif
        Registry.CurrentUser.DeleteSubKey(Key,false);
        // A custom directory can contain any number of unrelated user files.
        // Never delete the directory chosen by the user.
    }
#if !SETUP
    internal static bool AskRemoval(){
        if(!Installed)throw new IOException("请从已安装的 OrbitAtlas 发起卸载。");
#if STUDIO
        if(System.Windows.Forms.MessageBox.Show("退出并卸载 OrbitAtlas？本地学习记录会保留。","卸载 OrbitAtlas",
            System.Windows.Forms.MessageBoxButtons.YesNo,System.Windows.Forms.MessageBoxIcon.Question,
            System.Windows.Forms.MessageBoxDefaultButton.Button2)!=System.Windows.Forms.DialogResult.Yes)return false;
        return BeginRemoval();
    }
    internal static bool BeginRemoval(){
#else
        if(System.Windows.MessageBox.Show("退出并卸载 OrbitAtlas 和对应的快捷方式？\n\n"+Running+
            "\n\n本地学习记录、笔记、设置和导出文件都会保留。","卸载 OrbitAtlas",
            System.Windows.MessageBoxButton.YesNo,System.Windows.MessageBoxImage.Question,
            System.Windows.MessageBoxResult.No)!=System.Windows.MessageBoxResult.Yes)return false;
#endif
        var token=Guid.NewGuid().ToString("N");
        var copy=TempFile(token);
        File.Copy(Running,copy);
        try{
            using(var self=Process.GetCurrentProcess())
            using(var child=Process.Start(new ProcessStartInfo(copy,"--uninstall "+token+" "+self.Id){UseShellExecute=false})){
                if(child==null)throw new IOException("卸载程序无法启动。");
            }
            return true;
        }catch{TryDelete(copy);throw;}
    }
    // A running EXE cannot remove itself. Ask Windows PowerShell to release
    // only this generated temporary copy after exit. No installation path,
    // registry value, or user input is interpolated into the command.
    static void CleanTemporaryCopy(string token){
        const string cleanup=@"$ErrorActionPreference='Stop'
$token=[Guid]::ParseExact($env:OrbitAtlasTempId,'N').ToString('N')
$file=Join-Path ([IO.Path]::GetTempPath()) ('OrbitAtlas-'+$token+'.exe')
$parent=Get-Process -Id ([int]$env:OrbitAtlasParent) -ErrorAction SilentlyContinue
if($parent -and !$parent.WaitForExit(15000)){exit 1}
$sha=[Security.Cryptography.SHA256]::Create()
try{$hash=[BitConverter]::ToString($sha.ComputeHash([IO.File]::ReadAllBytes($file))).Replace('-','')}
finally{$sha.Dispose()}
if($hash -eq $env:OrbitAtlasTempHash){
    Remove-Item -LiteralPath $file
}";
        try{
            var ps=Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe");
            var command=new ProcessStartInfo(ps,"-NoLogo -NoProfile -NonInteractive -Command \""+cleanup+"\""){
                UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,
                WorkingDirectory=Environment.SystemDirectory};
            command.EnvironmentVariables["OrbitAtlasTempId"]=token;
            command.EnvironmentVariables["OrbitAtlasTempHash"]=Digest(Running);
            using(var self=Process.GetCurrentProcess())command.EnvironmentVariables["OrbitAtlasParent"]=self.Id.ToString();
            using(var process=Process.Start(command)){}
        }catch(Exception){ /* A restricted Windows policy can leave the copy in TEMP. */ }
    }
    internal static void Uninstall(string[] args){
        if(args.Length==1){
            if(IsRunning())throw new IOException("请先退出 OrbitAtlas，再卸载。");
            AskRemoval();return;
        }
        int id;
        if(args.Length!=3||!Same(Running,TempFile(args[1]))||!int.TryParse(args[2],out id))
            throw new IOException("请从 Windows 设置中卸载 OrbitAtlas。");
        var target=ApplicationPath;
        if(target==null||Digest(Running)!=Digest(target))throw new IOException("安装文件已改变，请重试。");
        try{
            using(var parent=Process.GetProcessById(id)){
                if(!parent.WaitForExit(15000))throw new IOException("程序未退出，已取消卸载。");
            }
        }catch(ArgumentException){ /* The original process has already exited. */ }
        bool owner;
        using(var mutex=new Mutex(true,ReleaseInfo.SetupMutex,out owner)){
            if(!owner||IsRunning())throw new IOException("请先退出 OrbitAtlas 和安装程序。");
            if(Digest(Running)!=Digest(target))throw new IOException("安装文件已变化，请重试。");
            RemoveInstalled(target);
        }
#if STUDIO
        System.Windows.Forms.MessageBox.Show("已卸载 OrbitAtlas，本地学习数据已保留。","OrbitAtlas");
#else
        System.Windows.MessageBox.Show("已卸载 OrbitAtlas，本地学习数据已保留。","OrbitAtlas");
#endif
        CleanTemporaryCopy(args[1]);
    }
#endif
}
}
