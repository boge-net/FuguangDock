using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Diagnostics;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Windows.Threading;
using Forms=System.Windows.Forms;

[assembly: AssemblyTitle("浮光坞")]
[assembly: AssemblyProduct("浮光坞")]
[assembly: AssemblyDescription("浮光坞 · Windows 桌面程序坞")]
[assembly: AssemblyVersion("2.5.0.0")]

partial class Cape : Window {
    class Entry {
        internal string name,key,path,identity;
        internal LiveApp live;
        internal BitmapSource image;
        internal Action launch;
    }
    Canvas root=new Canvas(),dockRoot;
    List<Entry> dock=new List<Entry>();

    const string title="浮光坞";
    double W;
    int iconSize=56;
    bool magnify=true;
    IntPtr handle;
    static bool test, systemSamples;

    Rect area;
    ContextMenu menu;
    bool manageIcons,preferHidden=false;
    readonly string startupLink=Path.Combine(Folder(Environment.SpecialFolder.Startup),"浮光坞.lnk");
    string userDesk=Folder(Environment.SpecialFolder.DesktopDirectory),commonDesk=Folder(Environment.SpecialFolder.CommonDesktopDirectory);
    string prefs=Path.Combine(Folder(Environment.SpecialFolder.LocalApplicationData),"CapeDusk","dock.txt");
    string exe=Assembly.GetExecutingAssembly().Location;
    static string Folder(Environment.SpecialFolder key){return Environment.GetFolderPath(key);}
    [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr w,int index);
    [DllImport("user32.dll")]static extern int SetWindowLong(IntPtr w,int index,int value);
    [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr w,IntPtr relative,int x,int y,int width,int height,uint flags);
    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr w,System.Text.StringBuilder b,int length);
    [DllImport("user32.dll")]static extern bool IsIconic(IntPtr w);
    [DllImport("user32.dll")]static extern bool ShowWindow(IntPtr w,int mode);
    [DllImport("user32.dll")]static extern uint GetDpiForSystem();
    [STAThread]public static int Main(string[] args){
        try{
            test=args.Contains("/proof")||args.Contains("/self-test");
            systemSamples=args.Contains("/self-test");
            if(args.Length==2&&args[0]=="/updated")updateId=args[1];
            if(args.Contains("/toggle")){Icons.Hidden(!Icons.Hidden());return 0;}
            bool first;
            using(var mutex=new Mutex(true,@"Local\FuguangDock.Desktop"+(test?"-check":""),out first)){
                if(!first)return 0;
                var app=new Application();var window=new Cape();
                if(test){window.Proof(args.Contains("/self-test"));return 0;}
                app.SessionEnding+=delegate{window.StopTransparency();window.RestoreIcons();};
                try{app.Run(window);}finally{window.StopTransparency();window.RestoreIcons();}
            }
            return 0;
        }catch(Exception e){
            if(test)File.WriteAllText("dock-error.log",e.ToString());
            else MessageBox.Show(e.Message,title,MessageBoxButton.OK,MessageBoxImage.Information);
            return 1;
        }
    }
    static void Run(string path,string args=""){
        try{Process.Start(new ProcessStartInfo{FileName=path,Arguments=args,UseShellExecute=true});}
        catch{MessageBox.Show("无法打开该项目，请检查它是否仍在原位置。",title);}
    }
    string[] Shortcuts(){
        var links=new List<string>();
        foreach(var folder in new[]{userDesk,commonDesk}){
            try{links.AddRange(Directory.GetFiles(folder,"*.lnk").Where(f=>(File.GetAttributes(f)&FileAttributes.Hidden)==0));}catch{}
        }
        return links.OrderBy(f=>Path.GetFileName(f)).ToArray();
    }
    void Open(Entry e){
        if(e.launch==null)Run(e.path);else e.launch();
    }
    void Save(){
        try{Directory.CreateDirectory(Path.GetDirectoryName(prefs)); File.WriteAllLines(prefs,new[]{iconSize.ToString(),magnify.ToString(),preferHidden.ToString(),aurora.ToString()});}catch{}
        Fit();
    }
    void ShowShelfIcons(){
        try{
            if(preferHidden&&!Icons.Hidden()){
                manageIcons=true;Icons.Hidden(true);
            }
        }catch{}
    }
    void RestoreIcons(){
        if(!manageIcons)return;
        try{if(Icons.Hidden())Icons.Hidden(false);manageIcons=false;}catch{}
    }
    void ToggleStartup(){
        dynamic ws=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic sc=ws.CreateShortcut(startupLink);
        try{
            if(File.Exists(startupLink)){
                if(!string.Equals((string)sc.TargetPath,exe,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("已有同名的其他快捷方式，未作更改。");
                File.Delete(startupLink);
            }else{
                sc.TargetPath=exe;sc.Description=title;sc.WorkingDirectory=Path.GetDirectoryName(exe);sc.IconLocation=exe+",0";sc.Save();
            }
        }finally{Marshal.ReleaseComObject(sc);Marshal.ReleaseComObject(ws);}
    }
    Rect WorkArea(){
        var b=Forms.Screen.PrimaryScreen.WorkingArea;
        double r=96.0/GetDpiForSystem();
        return new Rect(b.X*r,b.Y*r,b.Width*r,b.Height*r);
    }
    void Fit(){
        area=WorkArea();
        W=Math.Min(area.Width,Math.Ceiling(116+iconSize*dock.Count*1.195));
        Width=W;Height=158;Left=area.X+(area.Width-W)/2;Top=area.Bottom-Height;
        BuildDock();
    }
    ContextMenu NewMenu(){
        if(menu!=null)menu.IsOpen=false;
        menu=new ContextMenu{Placement=PlacementMode.MousePoint,PlacementTarget=root,FontSize=14,FontFamily=new FontFamily("Microsoft YaHei UI"),MinWidth=208,MaxHeight=Math.Max(260,area.Height-124),Padding=new Thickness(4)};
        return menu;
    }
    void Option(string name,Action command,bool check=false){
        var item=new MenuItem{Header=name.Replace("_","__"),Padding=new Thickness(9,6,14,6),IsChecked=check};
        item.Click+=delegate{try{command();}catch(Exception ex){MessageBox.Show(ex.Message,title);}};
        menu.Items.Add(item);
    }
    void Split(){menu.Items.Add(new Separator());}
    void Options(){
        NewMenu();
        Entry current=hit;
        if(current!=null&&current.live!=null)LiveActions(current);
        if(current!=null&&current.key=="program"){
            string path=current.path;
            int idx=pinned.IndexOf(path);
            Option((current.live==null?"打开 ":"再次启动 ")+current.name,()=>Open(current));
            if(idx>0)Option("向左移",()=>Reorder(path,-1));
            if(idx<pinned.Count-1)Option("向右移",()=>Reorder(path,1));
            Option("从程序坞移除",()=>ChangePin(path));
            Split();
        }
        ScenesMenu();
        Option("检查更新",CheckForUpdates);
        Split();
        Option("显示未固定的运行中应用",ChangeTemporary,showTemporary);
        ProgramsMenu();
        Option("所有 Windows 应用",()=>Run("explorer.exe","shell:AppsFolder"));
        Option("打开桌面文件夹",()=>Run(userDesk));
        Option("打开文档",()=>Run(Folder(Environment.SpecialFolder.MyDocuments)));
        Option("打开此电脑",()=>Run("explorer.exe","shell:MyComputerFolder"));
        Split();
        try{bool hide=Icons.Hidden(); Option(hide?"显示桌面图标":"隐藏桌面图标",()=>{
            Icons.Hidden(!hide);preferHidden=!hide;manageIcons=!hide;Save();
        });}catch{}
        TransparencyOptions();
        Option("Windows 任务栏设置",()=>Run("ms-settings:taskbar"));
        Option("更换 Windows 主题",()=>Run("ms-settings:themes"));
        Split();
        var sizes=Group("图标大小");
        foreach(int n in new[]{46,56,66}){
            int size=n;Inside(sizes,n==46?"小图标":n==56?"中图标":"大图标",()=>{iconSize=size;Save();},size==iconSize);
        }
        Split();Option("登录时启动"+title,ToggleStartup,File.Exists(startupLink));
        Option("打开程序所在文件夹",()=>Run(Path.GetDirectoryName(exe)));
        Option("退出"+title,Close);menu.IsOpen=true;
    }
    Cape(){
        Title=title;ShowInTaskbar=false;ShowActivated=false;ResizeMode=ResizeMode.NoResize;WindowStyle=WindowStyle.None;AllowsTransparency=true;
        Background=Brushes.Transparent;WindowStartupLocation=WindowStartupLocation.Manual;Content=root;
        if(!test&&File.Exists(prefs)){
            try{var data=File.ReadAllLines(prefs);if(data.Length>=2){iconSize=data[0]=="46"?46:data[0]=="66"?66:56;magnify=data[1]!="False";}if(data.Length>=3)preferHidden=data[2]!="False";if(data.Length>=4)aurora=data[3]!="False";}catch{}
        }
        LoadScenes();Collect();Fit();
        if(test)return;
        MouseRightButtonUp+=(s,e)=>{e.Handled=true;Options();};
        AllowDrop=true;DragOver+=(s,e)=>PinDrop(e,false);Drop+=(s,e)=>PinDrop(e,true);
        SourceInitialized+=delegate{
            handle=new WindowInteropHelper(this).Handle;
            SetWindowLong(handle,-20,GetWindowLong(handle,-20)|0x08000080);
            HwndSource.FromHwnd(handle).AddHook(WindowProc);
        };
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};
        timer.Tick+=(s,e)=>Tick();
        Loaded+=delegate{Fit();ShowShelfIcons();Tick();timer.Start();StartTransparency();BeginRunning();SignalStartup();};
        Closed+=delegate{timer.Stop();EndRunning();StopTransparency();RestoreIcons();};
    }
    IntPtr WindowProc(IntPtr w,int msg,IntPtr wp,IntPtr lp,ref bool handled){
        if(msg==0x007E||msg==0x02E0||msg==0x001A&&wp.ToInt32()==47)
            Dispatcher.BeginInvoke(new Action(()=>{if(area!=WorkArea()){ComposeApps();Fit();}}));
        return IntPtr.Zero;
    }
}
