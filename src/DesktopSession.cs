using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using Forms=System.Windows.Forms;

namespace Orbit {
// One instance per interactive session owns the library, its window and tray icon.
internal sealed class DesktopSession:IDisposable {
    internal static readonly string WindowTitle="OrbitAtlas · 科学学习工作台  "+ReleaseInfo.Tag;
    const int SW_RESTORE=9;
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindow(string className,string title);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(uint process);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr window,int command);
    [DllImport("user32.dll")] static extern IntPtr GetLastActivePopup(IntPtr window);
    [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr window);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);

    internal static void RequestRestore(EventWaitHandle signal,bool created){
        // The user launched this process. Pass its foreground permission to
        // the running window, including when the window is hidden in the tray.
        var hwnd=FindWindow(null,WindowTitle);
        uint id;
        if(hwnd!=IntPtr.Zero&&GetWindowThreadProcessId(hwnd,out id)!=0){
            AllowSetForegroundWindow(id);
            // A previous build with the same title can own the lock without
            // listening for our event. It only supports taskbar minimization.
            if(created){
                if(IsIconic(hwnd))ShowWindowAsync(hwnd,SW_RESTORE);
                SetForegroundWindow(GetLastActivePopup(hwnd));
            }
        }
        signal.Set();
    }

    readonly Window main;
    MainWindow Atlas {get{return main as MainWindow;}}
    readonly RegisteredWaitHandle listener;
    readonly Forms.NotifyIcon tray;
    readonly Forms.ContextMenu menu;
    readonly Icon icon;
    WindowState previous=WindowState.Normal;
    bool disposed;

    internal DesktopSession(Window window,EventWaitHandle signal){
        main=window;
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("orbit-icon"))
            icon=new Icon(stream,Forms.SystemInformation.SmallIconSize);
        var open=new Forms.MenuItem("打开 OrbitAtlas",(s,e)=>Restore()){DefaultItem=true};
        var minimize=new Forms.MenuItem("最小化到托盘",(s,e)=>MinimizeToTray());
        var exit=new Forms.MenuItem("完全退出",(s,e)=>Exit());
        menu=new Forms.ContextMenu(new[]{open,minimize,new Forms.MenuItem("-"),exit});
        menu.Popup+=(s,e)=>minimize.Enabled=main.IsVisible||Atlas!=null&&Atlas.InEngine;
        tray=new Forms.NotifyIcon{Icon=icon,Text="OrbitAtlas · 科学学习工作台",ContextMenu=menu};
        tray.MouseDoubleClick+=(s,e)=>{if(e.Button==Forms.MouseButtons.Left)Restore();};
        main.StateChanged+=RememberState;
        main.Closed+=Closed;
        RememberState(null,EventArgs.Empty);
        tray.Visible=true;
        listener=ThreadPool.RegisterWaitForSingleObject(signal,(state,timeout)=>{
            if(!main.Dispatcher.HasShutdownStarted)main.Dispatcher.BeginInvoke(new Action(Restore));
        },null,Timeout.Infinite,false);
    }

    void RememberState(object sender,EventArgs args){
        if(main.WindowState!=WindowState.Minimized)previous=main.WindowState;
    }
    void MinimizeToTray(){
        if(disposed)return;
        if(!main.IsVisible){if(Atlas!=null)Atlas.EngineVisibility(false);return;}
        // Minimizing first also hides owned dialogs without ending ShowDialog.
        main.WindowState=WindowState.Minimized;
        main.Hide();
    }
    IEnumerable<Window> Dialogs(){
        Window owner=main;
        while((owner=owner.OwnedWindows.Cast<Window>().LastOrDefault(w=>w.IsVisible))!=null)
            yield return owner;
    }
    void Restore(){
        if(disposed)return;
        if(!main.IsVisible&&Atlas!=null&&Atlas.EngineVisibility(true))return;
        var state=previous;
        if(!main.IsVisible)main.Show();
        if(main.WindowState==WindowState.Minimized)main.WindowState=state;
        var active=Dialogs().LastOrDefault()??main;
        var handle=new WindowInteropHelper(active).Handle;
        if(IsIconic(handle))ShowWindowAsync(handle,SW_RESTORE);
        // A modal editor or a native confirmation owns the keyboard.
        SetForegroundWindow(IsWindowEnabled(handle)?handle:GetLastActivePopup(handle));
    }
    void Exit(){
        if(disposed)return;
        var dialogs=Dialogs().Reverse().ToList();
        var active=dialogs.FirstOrDefault()??main;
        if(!IsWindowEnabled(new WindowInteropHelper(active).Handle)){Restore();return;}
        if(dialogs.OfType<FormWindow>().Any(d=>d.Submit!=null||d.SubmitAsync!=null)){
            Restore();
            if(MessageBox.Show(active,"还有编辑窗口打开。放弃未保存的内容并完全退出 OrbitAtlas？","OrbitAtlas",
                MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        }
        // Respect save and restart guards on each window instead of forcing shutdown.
        foreach(var dialog in dialogs){
            dialog.Close();
            if(dialog.IsVisible){Restore();return;}
        }
        main.Close();
    }
    void Closed(object sender,EventArgs args){Dispose();}
    public void Dispose(){
        if(disposed)return;
        disposed=true;
        listener.Unregister(null);
        main.StateChanged-=RememberState;
        main.Closed-=Closed;
        tray.Visible=false;
        tray.Dispose();
        menu.Dispose();
        icon.Dispose();
    }
}
}
