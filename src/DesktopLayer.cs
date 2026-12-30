using System;
using System.Runtime.InteropServices;
using System.Text;

partial class Cape {
    const int WS_EX_TOPMOST=8;
    const uint KeepRect=0x0013;
    [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(long xy);
    [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr w,out Bounds bounds);
    [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr w);
    // Subscribe only to the system foreground-window notification, on the dock's own thread.
    delegate void ForegroundChange(IntPtr registration,uint id,IntPtr window,int obj,int child,uint thread,uint time);
    [DllImport("user32.dll")]static extern IntPtr SetWinEventHook(uint first,uint last,IntPtr module,ForegroundChange callback,uint process,uint thread,uint flags);
    [DllImport("user32.dll")]static extern bool UnhookWinEvent(IntPtr registration);
    ForegroundChange onActivate;
    IntPtr foregroundChanges;
    void WatchDesktop(){
        onActivate=delegate(IntPtr reg,uint id,IntPtr window,int obj,int child,uint thread,uint time){
            if(window==IntPtr.Zero||handle==IntPtr.Zero||window==handle||menu!=null&&menu.IsOpen)return;
            if(Desktop(ClassName(window))){
                SetWindowPos(handle,new IntPtr(-1),0,0,0,0,KeepRect|0x40);
                above=true;
            }
            last=IntPtr.Zero;Tick();
        };
        foregroundChanges=SetWinEventHook(3,3,IntPtr.Zero,onActivate,0,0,2);
    }
    void StopWatching(){
        if(foregroundChanges!=IntPtr.Zero)UnhookWinEvent(foregroundChanges);
        foregroundChanges=IntPtr.Zero;
    }
    [StructLayout(LayoutKind.Sequential)]struct Bounds{public int left,top,right,bottom;}
    static string ClassName(IntPtr w){var b=new StringBuilder(80);GetClassName(w,b,80);return b.ToString();}
    static bool Desktop(string s){return s=="Progman"||s=="WorkerW"||s=="SHELLDLL_DefView"||s=="SysListView32";}
    IntPtr last;
    bool above;
    void Tick(){
        if(handle==IntPtr.Zero||menu!=null&&menu.IsOpen)return;
        var fg=GetForegroundWindow();
        bool changed=fg!=last;
        last=fg;
        if(fg==IntPtr.Zero||fg==handle)return;
        string cls=ClassName(fg);
        bool desk=Desktop(cls);
        if(cls=="#32768")return;
        if(IsIconic(handle)||!IsWindowVisible(handle))ShowWindow(handle,4);
        Bounds bar;GetWindowRect(handle,out bar);
        var under=WindowFromPoint(((long)(bar.bottom-(int)(GetDpiForSystem()*.55))<<32)|(uint)((bar.left+bar.right)/2));
        bool raised=(GetWindowLong(handle,-20)&WS_EX_TOPMOST)!=0;
        bool behindShell=under!=handle&&Desktop(ClassName(under));
        if(desk||behindShell){
            if(!raised||changed||behindShell){
                SetWindowPos(handle,new IntPtr(-1),0,0,0,0,KeepRect|0x40);
            }
            above=true;
        }else if(cls!="Shell_TrayWnd"&&cls!="Shell_SecondaryTrayWnd"){
            if(raised||above)SetWindowPos(handle,new IntPtr(-2),0,0,0,0,KeepRect);
            if(raised||above||changed)SetWindowPos(handle,new IntPtr(1),0,0,0,0,KeepRect);
            above=false;
        }
    }
}
