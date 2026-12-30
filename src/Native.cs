using System;
using System.IO;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Input;

internal static partial class Art {
    [StructLayout(LayoutKind.Sequential)] struct SizeI {public int w,h;}
    [ComImport,Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface IImageFactory {
        [PreserveSig]int GetImage(SizeI size,uint options,out IntPtr bitmap);
    }
    [DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]static extern int SHCreateItemFromParsingName(string name,IntPtr ctx,ref Guid guid,[MarshalAs(UnmanagedType.Interface)]out IImageFactory factory);
    [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr handle);
    internal static BitmapSource Shell(string id){
        IImageFactory factory=null;
        IntPtr bitmap=IntPtr.Zero;
        try {
            var guid=typeof(IImageFactory).GUID;
            if(SHCreateItemFromParsingName(id,IntPtr.Zero,ref guid,out factory)!=0||factory==null)return null;
            if(factory.GetImage(new SizeI{w=128,h=128},0x5,out bitmap)!=0||bitmap==IntPtr.Zero)return null;
            var src=Imaging.CreateBitmapSourceFromHBitmap(bitmap,IntPtr.Zero,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
            src.Freeze();return VisibleCrop(src);
        }catch{return null;}
        finally{if(bitmap!=IntPtr.Zero)DeleteObject(bitmap);if(factory!=null)Marshal.ReleaseComObject(factory);}
    }
    internal static BitmapSource IconFile(string name,int index){
        var handles=new IntPtr[1];
        try{
            if(PrivateExtractIcons(name,index,128,128,handles,new uint[1],1,0)!=1||handles[0]==IntPtr.Zero)return null;
            var src=Imaging.CreateBitmapSourceFromHIcon(handles[0],Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
            src.Freeze();return VisibleCrop(src);
        }catch{return null;}finally{if(handles[0]!=IntPtr.Zero)DestroyIcon(handles[0]);}
    }
}
partial class Cape {
    readonly string programsFile=Path.Combine(Folder(Environment.SpecialFolder.LocalApplicationData),"CapeDusk","programs.txt");
    readonly string[] common={"Microsoft Edge","Google Chrome","Firefox","微信","WeChat","企业微信","飞书","WPS Office","ChatGPT","Visual Studio Code","Spotify","剪映专业版","酷狗音乐","百度网盘"};
    List<string> pinned;
    Dictionary<string,BitmapSource> logos=new Dictionary<string,BitmapSource>(StringComparer.OrdinalIgnoreCase);
    static string system=Environment.SystemDirectory;
    const string settingsId=@"shell:AppsFolder\windows.immersivecontrolpanel_cw5n1h2txyewy!microsoft.windows.immersivecontrolpanel";
    static string resource=Path.Combine(system,"imageres.dll");
    int lastGroup=3;
    Entry hit;
    void Add(string name,string key,string path,BitmapSource bitmap,Action run=null){
        if(bitmap==null)return;
        dock.Add(new Entry{name=name,key=key,path=path,image=bitmap,launch=run});
    }
    static bool LocalPath(string path){
        if(string.IsNullOrWhiteSpace(path)||path.Length<4||path[1]!=':'||!Path.IsPathRooted(path)||!File.Exists(path))return false;
        var ext=Path.GetExtension(path);
        return ext.Equals(".exe",StringComparison.OrdinalIgnoreCase)||ext.Equals(".lnk",StringComparison.OrdinalIgnoreCase);
    }
    BitmapSource NativeLogo(string path){
        if(!LocalPath(path))return null;
        BitmapSource icon;
        if(!logos.TryGetValue(path,out icon)){
            icon=Art.VisibleCrop(Art.AppLogo(path));
            if(icon==null&&path.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase))
                icon=Art.AppsFolderIcon(path);
            if(icon!=null)logos[path]=icon;
        }
        return icon;
    }
    void Collect(){
        dock.Clear();
        var links=systemSamples?new string[0]:Shortcuts();
        if(pinned==null){
            if(!systemSamples&&File.Exists(programsFile)){
                try{pinned=File.ReadAllLines(programsFile).Where(LocalPath).Distinct(StringComparer.OrdinalIgnoreCase).Take(20).ToList();}catch{}
            }
            if(pinned==null){
                pinned=common.Select(n=>links.FirstOrDefault(p=>string.Equals(Path.GetFileNameWithoutExtension(p),n,StringComparison.OrdinalIgnoreCase))).Where(p=>p!=null).Take(10).ToList();
                if(pinned.Count<4){
                    foreach(string tool in new[]{"notepad.exe","calc.exe","mstsc.exe"}){
                        var exePath=Path.Combine(system,tool);
                        if(File.Exists(exePath))pinned.Add(exePath);
                    }
                }
            }
        }
        string explorer=Path.Combine(Folder(Environment.SpecialFolder.Windows),"explorer.exe");
        Add("文件资源管理器","explorer",explorer,NativeLogo(explorer)??Art.Shell(explorer));
        foreach(var p in pinned) {
            string path=p;
            Add(Path.GetFileNameWithoutExtension(path),"program",path,NativeLogo(path));
        }
        var baseDir=Path.Combine(Folder(Environment.SpecialFolder.Windows),"ImmersiveControlPanel");
        BitmapSource settings=null;
        try {
            var uri=new Uri(Path.Combine(baseDir,@"images\logo.targetsize-256_altform-unplated.png"));
            settings=Art.VisibleCrop(BitmapFrame.Create(uri,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad));
        }catch{}
        settings=settings??NativeLogo(Path.Combine(baseDir,"SystemSettings.exe"))??Art.Shell(settingsId)??Art.IconFile(resource,-106);
        Add("Windows 设置","settings","ms-settings:",settings);
        int start=dock.Count;
        Add("桌面文件","desktop",userDesk,Art.Shell(userDesk)??Art.IconFile(resource,-183));
        Add("下载","downloads",null,Art.Shell("shell:Downloads")??Art.IconFile(resource,-184),()=>Run("explorer.exe","shell:Downloads"));
        Add("回收站","trash",null,Art.Shell("shell:RecycleBinFolder")??Art.IconFile(resource,-55),()=>Run("explorer.exe","shell:RecycleBinFolder"));
        lastGroup=dock.Count-start;
        PrepareRunning();
    }
    void Keep(){
        if(!test)try{
            Directory.CreateDirectory(Path.GetDirectoryName(programsFile));
            File.WriteAllLines(programsFile,pinned);
        }catch{MessageBox.Show("本次修改无法保存到下次启动。",title);}
        Collect();Fit();
    }
    bool Enabled(string path){return pinned.Any(s=>string.Equals(s,path,StringComparison.OrdinalIgnoreCase));}
    void ChangePin(string path){
        if(Enabled(path))pinned.RemoveAll(s=>string.Equals(s,path,StringComparison.OrdinalIgnoreCase));
        else {
            if(pinned.Count>=20){MessageBox.Show("最多固定 20 个应用，可以先移除一个。",title);return;}
            if(NativeLogo(path)==null){MessageBox.Show("找不到可用的软件图标，请检查快捷方式或安装位置。",title);return;}
            pinned.Add(path);
        }
        Keep();
    }
    void Reorder(string path,int by){
        int i=pinned.IndexOf(path);
        if(i>=0&&i+by>=0&&i+by<pinned.Count){
            pinned.RemoveAt(i);pinned.Insert(i+by,path);Keep();
        }
    }
    void ProgramsMenu(){
        var group=new MenuItem{Header="选择固定的软件",Padding=new Thickness(9,6,14,6)};
        foreach(var item in Shortcuts().Concat(pinned).Distinct(StringComparer.OrdinalIgnoreCase)){
            string path=item;
            var logo=NativeLogo(path);
            if(logo==null)continue;
            var child=new MenuItem{Header=Path.GetFileNameWithoutExtension(path).Replace("_","__"),IsChecked=Enabled(path),Padding=new Thickness(6,5,10,5)};
            if(!Enabled(path))child.Icon=Pic(logo,18,18);
            child.Click+=delegate{ChangePin(path);};
            group.Items.Add(child);
        }
        group.Items.Add(new Separator());
        var choose=new MenuItem{Header="从电脑添加应用…",Padding=new Thickness(6,5,10,5)};
        choose.Click+=delegate{Dispatcher.BeginInvoke(new Action(Choose));};
        group.Items.Add(choose);menu.Items.Add(group);
    }
    void Choose(){
        var d=new Microsoft.Win32.OpenFileDialog{Title="选择 Windows 应用或快捷方式",DereferenceLinks=false,Filter="应用或快捷方式|*.lnk;*.exe",Multiselect=false,CheckFileExists=true};
        if(d.ShowDialog()==true&&LocalPath(d.FileName)&&!Enabled(d.FileName))ChangePin(d.FileName);
    }
    void PinDrop(DragEventArgs e,bool save){
        e.Handled=true;e.Effects=DragDropEffects.None;
        if(!e.Data.GetDataPresent(DataFormats.FileDrop))return;
        var paths=e.Data.GetData(DataFormats.FileDrop) as string[];
        if(paths==null||paths.Length!=1||!LocalPath(paths[0])||Enabled(paths[0]))return;
        e.Effects=DragDropEffects.Link;
        if(save)ChangePin(paths[0]);
    }
}
