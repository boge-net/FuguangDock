using System;
using System.Text;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Path=System.IO.Path;

partial class Cape {
    sealed class AppWindow {
        internal string path,appId;
        internal IntPtr hwnd;
        internal uint owner;
        internal bool active,minimized;
        internal string Key { get { return string.IsNullOrEmpty(appId)?path:"app:"+appId; } }
    }
    delegate bool WindowVisitor(IntPtr hwnd,IntPtr state);
    [DllImport("user32.dll")]static extern bool EnumWindows(WindowVisitor callback,IntPtr state);
    [DllImport("user32.dll")]static extern bool EnumChildWindows(IntPtr parent,WindowVisitor callback,IntPtr state);
    [DllImport("user32.dll")]static extern bool IsWindow(IntPtr hwnd);
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint pid);
    [DllImport("user32.dll",EntryPoint="GetWindowTextLengthW")]static extern int CaptionLength(IntPtr hwnd);
    [DllImport("user32.dll")]static extern IntPtr GetAncestor(IntPtr hwnd,uint flag);
    [DllImport("user32.dll")]static extern IntPtr GetLastActivePopup(IntPtr hwnd);
    [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")]static extern bool ShowWindowAsync(IntPtr hwnd,int command);
    [DllImport("user32.dll")]static extern bool PostMessage(IntPtr hwnd,uint msg,IntPtr wParam,IntPtr lParam);
    [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr hwnd,int attr,out int value,int length);
    [DllImport("kernel32.dll")]static extern IntPtr OpenProcess(uint access,bool inherit,uint pid);
    [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern bool QueryFullProcessImageName(IntPtr process,uint flags,StringBuilder path,ref int length);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]static extern int GetApplicationUserModelId(IntPtr process,ref uint length,StringBuilder id);

    static readonly StringComparer IgnoreCase=StringComparer.OrdinalIgnoreCase;
    static readonly HashSet<string> shellHelpers=new HashSet<string>(new[]{
        "ShellExperienceHost.exe","ShellHost.exe","SearchHost.exe","SearchApp.exe","StartMenuExperienceHost.exe",
        "TextInputHost.exe","LockApp.exe","Widgets.exe","WidgetService.exe","SystemSettingsBroker.exe",
        "ApplicationFrameHost.exe","GameBarFTServer.exe","TaskHostW.exe","sihost.exe","dwm.exe","ctfmon.exe"
    },IgnoreCase);
    static AppWindow Identity(uint pid,Dictionary<uint,AppWindow> cache){
        AppWindow item;
        if(cache.TryGetValue(pid,out item))return item;
        cache[pid]=null;
        IntPtr h=OpenProcess(0x1000,false,pid); // PROCESS_QUERY_LIMITED_INFORMATION
        if(h==IntPtr.Zero)return null;
        try{
            int n=2048;var file=new StringBuilder(n);
            if(!QueryFullProcessImageName(h,0,file,ref n))return null;
            string path=file.ToString();
            if(path.Length<4||path[1]!=':')return null;
            uint count=512;var id=new StringBuilder((int)count);
            string aid=GetApplicationUserModelId(h,ref count,id)==0?id.ToString():null;
            return cache[pid]=new AppWindow{path=path,appId=aid};
        }finally{CloseHandle(h);}
    }
    static List<AppWindow> ScanWindows(){
        var list=new List<AppWindow>();
        var cache=new Dictionary<uint,AppWindow>();
        var fg=GetForegroundWindow();
        IntPtr root=GetAncestor(fg,3);
        uint self;
        using(var p=Process.GetCurrentProcess())self=(uint)p.Id;
        bool complete=EnumWindows(delegate(IntPtr w,IntPtr unused){
            try{
                if(!IsWindowVisible(w)||CaptionLength(w)==0)return true;
                int ex=GetWindowLong(w,-20);
                if((ex&0x08000080)!=0&&(ex&0x40000)==0)return true;
                if((ex&0x40000)==0&&GetWindow(w,4)!=IntPtr.Zero)return true;
                int cloaked;
                if(DwmGetWindowAttribute(w,14,out cloaked,4)==0&&cloaked!=0)return true;
                string cls=ClassName(w);
                if(Desktop(cls)||ShellPopup(cls)||cls=="tooltips_class32"||cls=="Windows.UI.Composition.DesktopWindowContentBridge")return true;
                uint pid;GetWindowThreadProcessId(w,out pid);
                if(pid==self||pid==0)return true;
                AppWindow app=Identity(pid,cache);
                if(cls=="ApplicationFrameWindow"){
                    EnumChildWindows(w,delegate(IntPtr c,IntPtr ignored){
                        uint child;GetWindowThreadProcessId(c,out child);
                        if(child!=0&&child!=pid){
                            var content=Identity(child,cache);
                            if(content!=null&&!shellHelpers.Contains(Path.GetFileName(content.path))){app=content;return false;}
                        }
                        return true;
                    },IntPtr.Zero);
                }
                if(app==null)return true;
                string file=Path.GetFileName(app.path);
                if(shellHelpers.Contains(file))return true;
                if(IgnoreCase.Equals(file,"explorer.exe")&&cls!="CabinetWClass"&&cls!="ExploreWClass")return true;
                bool minimized=IsIconic(w);
                list.Add(new AppWindow{hwnd=w,owner=pid,path=app.path,appId=app.appId,active=!minimized&&(w==fg||w==root),minimized=minimized});
            }catch{ /* A closing window must not invalidate the rest of the snapshot. */ }
            return true;
        },IntPtr.Zero);
        return complete?list:null;
    }
    static bool BringBack(AppWindow app){
        uint pid;
        if(!IsWindow(app.hwnd)||GetWindowThreadProcessId(app.hwnd,out pid)==0||pid!=app.owner||!IsWindowVisible(app.hwnd))return false;
        if(IsIconic(app.hwnd)){
            // A non-activating taskbar proxy can own a separate, custom app surface.
            // Ask it to restore that surface instead of trying to focus the minimized proxy.
            if((GetWindowLong(app.hwnd,-20)&0x08040000)==0x08040000)
                return PostMessage(app.hwnd,0x0112,new IntPtr(0xF120),IntPtr.Zero);
            ShowWindowAsync(app.hwnd,9);
        }
        var popup=GetLastActivePopup(app.hwnd);
        var target=popup!=IntPtr.Zero&&IsWindowVisible(popup)?popup:app.hwnd;
        return SetForegroundWindow(target);
    }
    static string Label(AppWindow app){
        string file=Path.GetFileNameWithoutExtension(app.path);
        try{
            var info=FileVersionInfo.GetVersionInfo(app.path);
            string name=info.FileDescription;
            if(string.IsNullOrWhiteSpace(name)||name.Length>32||name.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))name=info.ProductName;
            if(!string.IsNullOrWhiteSpace(name)&&name.Length<=32)return name.Trim();
        }catch{}
        return file;
    }
}
