using System;
using System.Linq;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.IO;
using System.Windows.Forms;

internal static partial class Checks {
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);

    static async Task SampleUsage(string label){
        using(var parent=Process.GetCurrentProcess()){
            var child=run.engine;
            bool active=child!=null&&!child.HasExited;
            if(active)child.Refresh();
            var handle=active?child.MainWindowHandle:IntPtr.Zero;
            if(active&&label!="tray"&&IsWindowVisible(handle))SetForegroundWindow(handle);
            await Task.Delay(3200);
            long start=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var watch=Stopwatch.StartNew();
            var cpu=parent.TotalProcessorTime+(active?child.TotalProcessorTime:TimeSpan.Zero);
            int foreground=0;
            for(int i=0;i<16;i++){
                await Task.Delay(500);
                if(active&&GetForegroundWindow()==handle)foreground++;
            }
            long end=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            parent.Refresh();
            if(active)child.Refresh();
            long mem=parent.WorkingSet64+(active?child.WorkingSet64:0);
            long priv=parent.PrivateMemorySize64+(active?child.PrivateMemorySize64:0);
            var after=parent.TotalProcessorTime+(active?child.TotalProcessorTime:TimeSpan.Zero);
            Console.WriteLine("PERF {0} {1} {2} pid={3} host={4} foreground={5}/16 ws={6}MiB hostWS={7}MiB private={8}MiB cpu_ms_per_sec={9:F1}",label,start,end,active?child.Id:0,parent.Id,foreground,mem>>20,parent.WorkingSet64>>20,priv>>20,(after-cpu).TotalMilliseconds/watch.Elapsed.TotalSeconds);
        }
    }
    static async Task Benchmark(){
        await Until(()=>File.Exists(run.FileAt("ready")),"startup",55000);
        pid=run.engine.Id;
        File.WriteAllText(Path.Combine(folder,"renderer.pid"),pid.ToString());
        await Frame("home");await SampleUsage("stars");
        await Frame("reading");await SampleUsage("reading");
#if BASELINE
        await Select("go-106","书架与阅读计划");
#else
        await Select("go-106","正在学习");
#endif
        await SampleUsage("shelf");
#if BASELINE
        ShowWindowAsync(run.engine.MainWindowHandle,0);await Task.Delay(1800);
#else
        run.HideToTray();
        await Until(()=>run.Sleeping,"Release tray resources",18000);
#endif
        await SampleUsage("tray");
#if !BASELINE
        var watch=Stopwatch.StartNew();
        run.Restore();
        await Until(()=>run.engine!=null&&run.engine.Id!=pid&&File.Exists(run.FileAt("ready")),"Resume",55000);
        Console.WriteLine("Resume to ready {0} ms",watch.ElapsedMilliseconds);
        pid=run.engine.Id;
        await Snap("resume");
        await Press("更新进度","更新进度");
        await Frame("set-page=284");
        run.HideToTray();
        await Until(()=>run.Sleeping,"Sleep in editor",18000);
        run.Restore();
        await Until(()=>run.engine!=null&&run.engine.Id!=pid&&File.Exists(run.FileAt("ready")),"Resume in editor",55000);
        pid=run.engine.Id;
        await Frame("do-"+ActionId(run.db,"保存记录"));
        await Until(()=>run.db.Title=="正在学习","Resume saved");
        Check(Orbit.Repository.Load(Path.Combine(folder,"library.xml")).Entries[0].Page==284,"Draft lost in tray");
        Console.WriteLine("PASS resume same page, edit, hibernate, resume, save");
#endif
    }
}
