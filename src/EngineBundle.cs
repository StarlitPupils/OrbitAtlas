using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Orbit {
internal static class EngineBundle {
    const string Game=@"OrbitAtlasUE\Binaries\Win64\OrbitAtlasUE-Win64-Shipping.exe";
    static readonly Assembly Source=typeof(EngineBundle).Assembly;
    internal static bool Available {get{return Source.GetManifestResourceNames().Contains("atlas.cab");}}
    static string Text(string resource){
        using(var s=Source.GetManifestResourceStream(resource))
        using(var r=new StreamReader(s))return r.ReadToEnd().Trim();
    }
    static Dictionary<string,string> Manifest(){
        return Text("atlas.index").Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)
            .ToDictionary(line=>line.Substring(65),line=>line.Substring(0,64),StringComparer.OrdinalIgnoreCase);
    }
    internal static string Root {
        get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "OrbitAtlas","UE5",ReleaseInfo.Tag+"-"+Text("atlas.hash").Substring(0,12));}
    }
    static void CheckDir(string dir){
        if(Directory.Exists(dir)&&(File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("引擎缓存路径不可用。");
    }
    static string Within(string root,string relative){
        string path=Path.GetFullPath(Path.Combine(root,relative));
        if(!path.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("引擎资源路径无效。");
        for(string folder=Path.GetDirectoryName(path);folder.Length>=root.Length;folder=Path.GetDirectoryName(folder))
            CheckDir(folder);
        if(File.Exists(path)&&(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("无法校验链接文件。");
        return path;
    }
    static bool Complete(string root,Dictionary<string,string> manifest){
        foreach(var pair in manifest){
            var file=Within(root,pair.Key);
            if(!File.Exists(file)||Desktop.Digest(file)!=pair.Value)return false;
        }
        return manifest.ContainsKey(Game);
    }
    // Use a bounded file stream on cold launch. Reading the whole managed
    // manifest stream faults the embedded cabinet into the host image for the
    // rest of the session. Its unique prefix identifies the data offset. Both
    // the cabinet digest and the complete expanded manifest are still checked.
    static void CopyCabinet(Stream resource,Stream dest){
        const int prefix=64;
        var key=new byte[prefix];
        int length=resource.Read(key,0,key.Length);
        resource.Position=0;
        if(length!=prefix||string.IsNullOrEmpty(Source.Location)){resource.CopyTo(dest);return;}
        using(var image=new FileStream(Source.Location,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete,65536,FileOptions.SequentialScan)){
            var buffer=new byte[65536];
            long latest=image.Length-resource.Length;
            while(image.Position<=latest){
                long start=image.Position;
                int count=image.Read(buffer,0,buffer.Length);
                if(count<prefix)break;
                for(int n=0;n<=count-prefix&&start+n<=latest;n++){
                    if(buffer[n]!=key[0])continue;
                    int j=1;while(j<prefix&&buffer[n+j]==key[j])j++;
                    if(j!=prefix)continue;
                    image.Position=start+n;
                    long left=resource.Length;
                    while(left>0){
                        int got=image.Read(buffer,0,(int)Math.Min(buffer.Length,left));
                        if(got<=0)throw new EndOfStreamException("引擎资源包不完整。");
                        dest.Write(buffer,0,got);left-=got;
                    }
                    return;
                }
                image.Position=start+count-prefix+1;
            }
        }
        resource.CopyTo(dest);
    }
    internal static string Prepare(string root){
        root=Path.GetFullPath(root);
        var manifest=Manifest();
        CheckDir(Path.GetDirectoryName(root));CheckDir(root);
        if(!Complete(root,manifest)){
            // Only expand the embedded cabinet into a new, private directory.
            string stage=root+"-"+Guid.NewGuid().ToString("N");
            Directory.CreateDirectory(stage);
            string cabinet=Path.Combine(stage,"atlas.cab");
            try{
                using(var s=Source.GetManifestResourceStream("atlas.cab"))
                using(var dest=new FileStream(cabinet,FileMode.CreateNew,FileAccess.Write))CopyCabinet(s,dest);
                if(Desktop.Digest(cabinet)!=Text("atlas.hash"))throw new InvalidDataException("引擎资源包校验失败。");
                using(var extract=Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"expand.exe"),
                    "-F:* \""+cabinet+"\" \""+stage+"\""){UseShellExecute=false,CreateNoWindow=true,
                        WindowStyle=ProcessWindowStyle.Hidden,WorkingDirectory=stage})){
                    if(!extract.WaitForExit(120000)||extract.ExitCode!=0)throw new IOException("请检查本地缓存空间。");
                }
                if(!Complete(stage,manifest))throw new InvalidDataException("引擎文件校验失败。");
                foreach(string name in manifest.Keys){
                    string target=Within(root,name),input=Within(stage,name);
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    if(File.Exists(target)){
                        if(Desktop.Digest(target)!=manifest[name])File.Replace(input,target,null);
                    }else File.Move(input,target);
                }
            }finally{Desktop.TryDelete(cabinet);ClearFiles(stage,manifest);}
        }
        return Within(root,Game);
    }
    static void ClearFiles(string root,Dictionary<string,string> manifest){
        // Do not recursively remove a directory or touch unrelated files.
        foreach(var name in manifest.Keys){
            var path=Within(root,name);
            if(File.Exists(path)&&Desktop.Digest(path)==manifest[name])Desktop.TryDelete(path);
            for(string folder=Path.GetDirectoryName(path);folder.Length>=root.Length;folder=Path.GetDirectoryName(folder)){
                if(!Directory.Exists(folder)||Directory.EnumerateFileSystemEntries(folder).Any())break;
                try{Directory.Delete(folder);}catch(IOException){break;}
            }
        }
    }
    internal static void RemoveCache(){
        try{CheckDir(Path.GetDirectoryName(Root));ClearFiles(Root,Manifest());}
        catch(IOException){}catch(UnauthorizedAccessException){}
    }
}
}
