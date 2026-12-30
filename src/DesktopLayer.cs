using System;
using System.Runtime.InteropServices;
using System.Text;

partial class Cape {
    const int WS_EX_TOPMOST=8;
    const uint KeepRect=0x0013|0x0200; // no move, resize, activation or owner reorder
    [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr w);
    [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr w,uint relation);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string cls,string title);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
    static string ClassName(IntPtr w){var b=new StringBuilder(120);GetClassName(w,b,120);return b.ToString();}
    static bool Desktop(string s){return s=="Progman"||s=="WorkerW"||s=="SHELLDLL_DefView"||s=="SysListView32";}
    static bool ShellPopup(string s){
        return s=="Shell_TrayWnd"||s=="Shell_SecondaryTrayWnd"||s=="#32768"||
            s=="NotifyIconOverflowWindow"||s=="MultitaskingViewFrame"||s=="XamlExplorerHostIslandWindow";
    }

    // Place the dock just above the desktop, below ordinary applications.
    // Never use a transparent pixel, a child window or a gap between tiles as a z-order sensor.
    static IntPtr DesktopWindow(){
        IntPtr prog=FindWindow("Progman",null);
        if(prog!=IntPtr.Zero&&FindWindowEx(prog,IntPtr.Zero,"SHELLDLL_DefView",null)!=IntPtr.Zero)return prog;
        IntPtr worker=IntPtr.Zero;
        for(int i=0;i<48;i++){
            worker=FindWindowEx(IntPtr.Zero,worker,"WorkerW",null);
            if(worker==IntPtr.Zero)break;
            if(IsWindowVisible(worker)&&FindWindowEx(worker,IntPtr.Zero,"SHELLDLL_DefView",null)!=IntPtr.Zero)return worker;
        }
        return prog;
    }
    bool? pendingDesktop,appliedDesktop;
    long pendingSince;
    IntPtr shellPlane;
    readonly System.Diagnostics.Stopwatch layerTime=System.Diagnostics.Stopwatch.StartNew();
    void Tick(){
        if(handle==IntPtr.Zero||menu!=null&&menu.IsOpen)return;
        var fg=GetForegroundWindow();
        if(fg==IntPtr.Zero||fg==handle)return;
        string cls=ClassName(fg);
        if(ShellPopup(cls))return;
        bool desk=Desktop(cls);
        if(!desk&&(IsIconic(fg)||!IsWindowVisible(fg)||(GetWindowLong(fg,-20)&0x08000080)!=0))return;
        long now=layerTime.ElapsedMilliseconds;
        if(desk!=pendingDesktop){
            pendingDesktop=desk;pendingSince=now;
        }
        if(appliedDesktop.HasValue&&now-pendingSince<135)return;
        bool hidden=IsIconic(handle)||!IsWindowVisible(handle);
        bool raised=(GetWindowLong(handle,-20)&WS_EX_TOPMOST)!=0;
        if(!hidden&&appliedDesktop==desk&&raised==desk&&(desk||IsWindow(shellPlane)))return;
        if(hidden)ShowWindow(handle,4);
        if(desk){
            if(!raised||hidden)SetWindowPos(handle,new IntPtr(-1),0,0,0,0,KeepRect);
        }else{
            shellPlane=DesktopWindow();
            IntPtr anchor=shellPlane==IntPtr.Zero?IntPtr.Zero:GetWindow(shellPlane,3);
            if(anchor==IntPtr.Zero||(GetWindowLong(anchor,-20)&WS_EX_TOPMOST)!=0)anchor=fg;
            if(anchor!=handle&&anchor!=IntPtr.Zero&&(GetWindowLong(anchor,-20)&WS_EX_TOPMOST)==0)
                SetWindowPos(handle,anchor,0,0,0,0,KeepRect);
            else if(raised)SetWindowPos(handle,new IntPtr(-2),0,0,0,0,KeepRect);
        }
        appliedDesktop=desk;
    }
}
