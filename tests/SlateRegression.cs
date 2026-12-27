using System;
using System.Threading;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using Orbit;

internal static partial class Checks {
    static Session run;
    static string folder;
    static int pid;
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr handle);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr handle,int command);
    static async Task Until(Func<bool> ready,string reason,int ms=15000){
        var clock=Stopwatch.StartNew();
        while(!ready()){
            if(run.engine==null){
                if(clock.ElapsedMilliseconds>ms)throw new Exception(reason);
                await Task.Delay(70);continue;
            }
            run.engine.Refresh();
            if(run.engine.HasExited&&reason!="Release tray resources"&&reason!="Sleep in editor")throw new Exception("Engine quit during "+reason);
            if(!run.engine.HasExited&&reason!="Minimize before closing"&&IsIconic(run.engine.MainWindowHandle))ShowWindowAsync(run.engine.MainWindowHandle,4);
            if(clock.ElapsedMilliseconds>ms)throw new Exception(reason+" / current page: "+run.db.Title+" "+run.db.Message);
            await Task.Delay(70);
        }
    }
    static async Task Frame(string command,int after=400){
        run.engine.Refresh();
        if(IsIconic(run.engine.MainWindowHandle))ShowWindowAsync(run.engine.MainWindowHandle,4);
        var path=run.FileAt("frame");
        File.WriteAllText(path+".next",command);
        File.Move(path+".next",path);
        await Until(()=>{
            if(!File.Exists(path))return true;
            if(IsIconic(run.engine.MainWindowHandle))ShowWindowAsync(run.engine.MainWindowHandle,4);
            return false;
        },"Unable to render "+command);
        await Task.Delay(after);
    }
    // Check actual output pixels in the "正在学习" navigation label. Exclude the
    // icon and count. Require multiple foreground pixels per scanline to ignore
    // antialiasing fringes, without tying the test to a particular font file.
    static void CheckSmallText(System.Drawing.Bitmap image){
        double scale=Math.Min(image.Width/1480.0,image.Height/900.0);
        double x=(image.Width-1480*scale)/2,y=(image.Height-900*scale)/2;
        int first=image.Height,last=-1,ink=0;
        for(int j=(int)(y+398*scale);j<y+445*scale;j++){
            int row=0;
            for(int i=(int)(x+75*scale);i<x+194*scale;i++)
                if(image.GetPixel(i,j).G>120)row++;
            if(row>=2){first=Math.Min(first,j);last=j;ink+=row;}
        }
        Console.WriteLine("Navigation ink at {0} px: {1} rows, {2} bright pixels",image.Width,last-first+1,ink);
        Check(last-first+1>=12&&ink>=135,"Undersized or missing CJK navigation text");
    }
    // The capture driver consumes one command per Slate tick and invalidates
    // paint. Let the resize and a subsequent redraw finish before readback,
    // including when the inactive settings page is ticking at one FPS.
    static async Task SnapAfterResize(string name){
        await Frame("settle",0);
        await Frame("settle",0);
        await Snap(name);
    }
    static async Task Snap(string name){
        await Frame("snap",180);
        var file=run.FileAt("screen.png");
        await Until(()=>File.Exists(file),"No screenshot "+name);
        await Task.Delay(230);
        string dest=Path.Combine(folder,name+".png");
        File.Move(file,dest);
        using(var bitmap=new System.Drawing.Bitmap(dest)){
            Console.WriteLine("UE5 "+name+"   "+bitmap.Width+" x "+bitmap.Height);
            Check(bitmap.Width>=900&&bitmap.Height>=500&&new FileInfo(dest).Length>30000,"Blank screen "+name);
            if(name=="4k")Check(bitmap.Width==3840&&bitmap.Height==2160,"4K output size");
            if(name=="fullscreen")Check(bitmap.Size==Screen.PrimaryScreen.Bounds.Size,"Native fullscreen failed");
            if(name=="windowed")Check(bitmap.Width<Screen.PrimaryScreen.Bounds.Width&&bitmap.Height<Screen.PrimaryScreen.Bounds.Height,"Window restore");
            if(name=="compact"||name=="compact80"||name=="compact150"){
                Check(bitmap.Width==960&&bitmap.Height==540,"Compact output size");
                CheckSmallText(bitmap);
            }
            if(name=="resized"||name=="fractional")CheckSmallText(bitmap);
            if(name=="resized")Check(bitmap.Width==1280&&bitmap.Height==720,"Resize failed");
        }
        Check(!run.engine.HasExited&&pid==run.engine.Id&&Application.OpenForms.Count==0,"Unexpected workbench window");
    }
    static async Task Select(string command,string title){
        int stamp=run.db.View;
        await Frame(command,180);
        await Until(()=>run.db.View>stamp&&run.db.Title==title,"Missing "+title+", current: "+run.db.Title+" "+run.db.Message);
        await Until(()=>!File.Exists(run.FileAt("reply.json")),"UE did not consume "+title);
        await Task.Delay(310);
    }
    static async Task Press(string text,string title){await Select("do-"+ActionId(run.db,text),title);}
    // Detect the validation colour, the progress fill and the first solid row
    // of the save button. The preview must change without moving that button.
    static int PreviewPixels(string name,bool invalid){
        using(var image=new System.Drawing.Bitmap(Path.Combine(folder,name+".png"))){
            double s=Math.Min(image.Width/1480.0,image.Height/900.0);
            int left=(int)((image.Width-1480*s)/2+310*s),top=(int)((image.Height-900*s)/2);
            int save=-1,warm=0,blue=0;
            for(int y=top+(int)(310*s);y<top+(int)(858*s);y++){
                int solid=0,fill=0;
                for(int x=left+(int)(9*s);x<left+(int)(208*s);x++){
                    var c=image.GetPixel(x,y);
                    if(c.R>210&&c.G>115&&c.B<165&&c.R>c.G+30)warm++;
                    if(c.R<45&&c.B>160&&c.B>c.G+55)fill++;
                    if(x<left+78*s&&c.R<130&&c.G>198&&c.B>207)solid++;
                }
                blue=Math.Max(blue,fill);
                if(solid>60*s&&save<0)save=y;
            }
            Console.WriteLine(name+"  save row "+save+"  warm pixels "+warm+"  fill span "+blue);
            Check(invalid?warm>25:blue>90*s,"Preview feedback missing in "+name);
            return save;
        }
    }
    static async Task PreviewInPlace(string name){
        int stamp=run.db.View;
        string path=Path.Combine(folder,"library.xml");
        var data=File.ReadAllBytes(path);
        await Frame("do-"+ActionId(run.db,"预览进度"),650);
        await Until(()=>!File.Exists(run.FileAt("command.json"))&&!File.Exists(run.FileAt("reply.json")),"Preview reply");
        await Snap(name);
        Check(run.db.View==stamp&&run.db.Editing&&run.db.Title=="更新进度","Rebuilt the editor while previewing");
        Check(File.ReadAllBytes(path).SequenceEqual(data),"Preview persisted changes");
    }
    static async Task Measure(string label){
        var host=Process.GetCurrentProcess();
        var service=host.TotalProcessorTime;
        var clock=Stopwatch.StartNew();var cpu=run.engine.TotalProcessorTime;
        await Task.Delay(8000);
        run.engine.Refresh();host.Refresh();
        Console.WriteLine("Combined MiB {0}, CPU millis/s {1:F1}",
            (run.engine.WorkingSet64+host.WorkingSet64)/1048576,
            ((run.engine.TotalProcessorTime-cpu)+(host.TotalProcessorTime-service)).TotalMilliseconds/clock.Elapsed.TotalSeconds);
        Console.WriteLine("Sample {0}: {1:F1}% of a CPU core, {2} MiB UE working set, {3} MiB host",label,
            100*(run.engine.TotalProcessorTime-cpu).TotalSeconds/clock.Elapsed.TotalSeconds,
            run.engine.WorkingSet64/1048576,Process.GetCurrentProcess().WorkingSet64/1048576);
    }
    static async Task Exercise(){
        await Until(()=>File.Exists(run.FileAt("ready")),"UE first frame",55000);
        pid=run.engine.Id;
        Check(!File.ReadAllText(run.FileAt("atlas.json")).Contains("记录一次远程调用的整个过程"),"Private note in home projection");
        await Select("go-107","显示与设置");
        await Snap("4k");
        await Press("125%","显示与设置");await Task.Delay(4200);await Snap("scale");
        Check(run.db.Scale==125,"Scale not persisted");
        await Press("150%","显示与设置");await Snap("large");
        await Task.Delay(4200);await Frame("go-22",0);await SnapAfterResize("windowed");
        await Press("100%","显示与设置");await Press("应用分辨率","显示与设置");
        await Frame("home");
        int closed=run.db.View;
        await Frame("go-25");await Until(()=>run.db.Scale==110&&!File.Exists(run.FileAt("reply.json")),"Zoom outside settings");
        await Frame("go-26");await Until(()=>run.db.Scale==100&&!File.Exists(run.FileAt("reply.json")),"Reset zoom");
        Check(run.db.View==closed,"Zoom reopened the settings sheet");
        await Task.Delay(4200);await Snap("home");
        await Task.Delay(2000);
        await Measure("home");
        await Frame("go-205");await Snap("focus");await Frame("go-200");
        await Select("go-107","显示与设置");
        await Press("1920 × 1080","显示与设置");await Task.Delay(600);await SnapAfterResize("hd");
        await Frame("go-21",0);await SnapAfterResize("fullscreen");
        await Frame("go-21",0);await SnapAfterResize("restored");
        using(var before=new System.Drawing.Bitmap(Path.Combine(folder,"hd.png")))
        using(var after=new System.Drawing.Bitmap(Path.Combine(folder,"restored.png")))
            Check(before.Size==after.Size,"F11 lost original resolution");
        await Select("go-103","专业路线图");await Snap("route");
        await Press("思维导图","学科思维导图");await Snap("map");
        await Select("go-16","专业路线图");
        await Press("下一步推荐","下一步推荐");await Snap("advice");
        await Press("归一化百分比","下一步推荐");Check(run.db.Relative,"Normalization toggle");await Task.Delay(4200);await Snap("relative");
        await Select("go-100","未学习");await Snap("pending");
        await Press("独立推荐度","未学习");Check(!run.db.Relative,"Independent toggle");
        await Select("go-104","跨学科同步");await Snap("sharing");
        await Select("go-105","教材库");await Snap("books");
        await Select("go-102","知识点");await Snap("topics");
        await Frame("go-203");await Snap("summary");
        var areas=run.db.M.AbilityAxes();
        await Select("tap-641-286",areas[0].Name);await Snap("axis");
        await Frame("go-16",650);await Snap("returned");
        await Select("tap-1180-399",areas[0].Name);
        await Select("go-108","能力评估");await Snap("scores");
        await Select("node",areas[0].Name);await Select("go-16","能力评估");
        await Press("维度明细","维度明细");await Snap("groups");
        await Select("go-106","正在学习");await Snap("shelf");
        await Press("更新进度","更新进度");await Snap("edit");
        await Frame("set-page=601");await PreviewInPlace("invalidPreview");
        await Frame("set-page=270");await PreviewInPlace("preview");
        await PreviewInPlace("previewAgain");
        int row=PreviewPixels("preview",false);
        Check(row==PreviewPixels("invalidPreview",true)&&row==PreviewPixels("previewAgain",false),"Preview moved the save control");
        await Frame("go-24");await Until(()=>run.db.Scale==90&&!File.Exists(run.FileAt("reply.json")),"Scale in editor");
        await Frame("go-26");await Until(()=>run.db.Scale==100&&!File.Exists(run.FileAt("reply.json")),"Restore scale in editor");
        await Frame("do-"+ActionId(run.db,"保存记录"));
        await Until(()=>run.db.Title=="正在学习","Save and return");
        var saved=Repository.Load(Path.Combine(folder,"library.xml"));
        Check(saved.Entries[0].Page==270&&saved.Entries[0].Note=="记录一次远程调用的整个过程","UE page write/read");
        await Select("go-109","添加学习记录");
        await Frame("set-name=Local note");
        await Frame("go-16");await Until(()=>run.db.Title=="退出编辑","Discard guard");
        await Task.Delay(500);await Press("取消","添加学习记录");
        await Frame("go-16");await Until(()=>run.db.Title=="退出编辑","Discard guard");
        await Task.Delay(500);await Frame("do-"+ActionId(run.db,"确认"),680);
        Check(!run.db.Editing,"Discarded draft is still open");
        await Select("go-107","显示与设置");await Snap("settings");
        await Frame("set-width=960");await Frame("set-height=540");await Press("应用分辨率","显示与设置");
        await Task.Delay(1050);await SnapAfterResize("compact");
        await Press("80%","显示与设置");await Snap("compact80");
        await Press("150%","显示与设置");await Snap("compact150");
        await Press("100%","显示与设置");
        await Select("go-106","正在学习");await Snap("compactShelf");
        await Press("更新进度","更新进度");await Frame("set-page=271");
        await PreviewInPlace("compactPreview");
        await Frame("go-22",1500);
        await Frame("do-"+ActionId(run.db,"保存记录"));await Until(()=>run.db.Title=="正在学习","Resized edit");
        Check(Repository.Load(Path.Combine(folder,"library.xml")).Entries[0].Page==271,"Reflow lost draft");
        await Select("go-107","显示与设置");
        await Frame("set-width=1366");await Frame("set-height=768");await Press("应用分辨率","显示与设置");
        await Task.Delay(1050);await SnapAfterResize("fractional");
        await Press("1280 × 720","显示与设置");await Task.Delay(700);await SnapAfterResize("resized");
        await Press("节能   24","显示与设置");await Measure("settings");
        await Frame("math");await Snap("math");
        await Frame("physics");await Snap("physics");
        await Frame("reading");await Snap("reading");
        await Frame("guide",850);
        await Until(()=>!File.Exists(run.FileAt("command.json"))&&!File.Exists(run.FileAt("reply.json")),"Guide pending");
        await Snap("guide");
        await Select("go-110","学科模板");await Snap("templates");
        Check(ShowWindowAsync(run.engine.MainWindowHandle,6),"Minimize");
        await Until(()=>IsIconic(run.engine.MainWindowHandle),"Minimize before closing");
        Console.WriteLine("PASS same UE process, navigation, staged UI, persisted pages and resolution.");
    }
    static int Slate(string dir,bool measure=false){
        folder=dir;Directory.CreateDirectory(folder);
        Seed(dir);File.WriteAllText(Path.Combine(dir,"graphics.settings"),"1520 908 45");
        using(var s=new Session(dir,null,measure?new string[0]:new[]{"--4k"},true)){
            run=s;
            var timer=new System.Windows.Forms.Timer{Interval=140};
            int status=1;
            timer.Tick+=async(sender,args)=>{
                timer.Stop();
                try{if(measure)await Benchmark();else await Exercise();status=0;}
                catch(Exception ex){Console.WriteLine(ex);}
                finally{s.ExitThread();}
            };
            timer.Start();Application.Run(s);
            timer.Dispose();
            if(pid!=0)try{using(var child=Process.GetProcessById(pid))Check(child.WaitForExit(4500),"Orphaned minimized engine");}
            catch(ArgumentException){}
            Check(!File.Exists(s.FileAt("atlas.json")),"Session cleanup");
            return status;
        }
    }
    [STAThread] static int Main(string[] args){
        try{
            var path=Path.GetFullPath(args[1]);
            Check(!Directory.Exists(path),"Expected an isolated test folder");Directory.CreateDirectory(path);
            return args[0]=="--bench"?Slate(path,true):args[0]=="--slate"?Slate(path):Studio(path);
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}
