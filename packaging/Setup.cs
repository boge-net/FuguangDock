using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;

[assembly: AssemblyTitle("浮光坞安装程序")]
[assembly: AssemblyProduct("FuguangDock")]
[assembly: AssemblyVersion("2.4.0.0")]

static class Setup {
    const string Product="{771CC352-596F-43A1-9ABC-E045AA3780EF}";
    const string Previous="{D32C7BCA-A334-4511-94C0-2FDDF319E0FF}";
    static readonly string Target=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","FuguangDock","FuguangDock.exe");
    static readonly string Shortcut=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"FuguangDock.lnk");
    [DllImport("msi.dll",CharSet=CharSet.Unicode)] static extern int MsiQueryProductState(string code);
    static bool Installed(){return MsiQueryProductState(Product)==5&&File.Exists(Target);}
    static bool CanUpgrade(){
        if((MsiQueryProductState(Previous)!=5&&MsiQueryProductState("{0F10054C-7BC2-456D-B76A-757A09F50F64}")!=5)||!File.Exists(Target))return false;
        string location=Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\FuguangDock","InstallDir",null) as string;
        if(string.IsNullOrEmpty(location)||!String.Equals(location.TrimEnd('\\'),Path.GetDirectoryName(Target),StringComparison.OrdinalIgnoreCase))return false;
        if(!File.Exists(Shortcut))return true;
        dynamic ws=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link=ws.CreateShortcut(Shortcut);
        try{return String.Equals((string)link.TargetPath,Target,StringComparison.OrdinalIgnoreCase);}
        finally{Marshal.ReleaseComObject(link);Marshal.ReleaseComObject(ws);}
    }
    static Stream Resource(string name){
        Stream data=Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        if(data==null)throw new InvalidDataException("安装文件不完整，请重新下载。");
        return data;
    }
    static int InstallPackage(){
        var temp=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"FuguangDock-"+Guid.NewGuid().ToString("N")));
        var path=Path.Combine(temp.FullName,"FuguangDock.msi");
        try{
            using(var input=Resource("FuguangDock.msi"))
            using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write))input.CopyTo(output);
            var start=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"msiexec.exe"),
                "/i \""+path+"\" /qn /norestart"){UseShellExecute=false,CreateNoWindow=true};
            using(var p=Process.Start(start)){p.WaitForExit();return p.ExitCode;}
        }finally{
            try{File.Delete(path);temp.Delete(false);}catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }
    static Window Interface(){
        Window w;
        using(var stream=Resource("Setup.xaml"))w=(Window)XamlReader.Load(stream);
        using(var stream=Resource("Polar.png")){
            ((Image)w.FindName("Cover")).Source=BitmapFrame.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
        }
        var heading=(TextBlock)w.FindName("Heading");var details=(TextBlock)w.FindName("Details");
        var install=(Button)w.FindName("Install");var cancel=(Button)w.FindName("Cancel");
        var launch=(CheckBox)w.FindName("Launch");bool busy=false,done=false;
        Action ready=delegate{
            done=true;heading.Text="浮光坞已安装";
            details.Text="按 Win + D 回到桌面，把本机应用快捷方式拖进底部程序坞。退出后，可在开始菜单搜索 FuguangDock 重新打开。";
            launch.Visibility=Visibility.Collapsed;install.Content="启动浮光坞";cancel.Content="关闭";
        };
        if(Installed())ready();
        else if(CanUpgrade()){
            heading.Text="更新到浮光坞 2.4.0";
            details.Text="请先从程序坞右键菜单退出旧版，再点击安装。已固定的应用、壁纸和偏好将保留。";
        }
        cancel.Click+=delegate{if(!busy)w.Close();};
        w.Closing+=(sender,e)=>{if(busy)e.Cancel=true;};
        install.Click+=async delegate{
            try{
                if(!done){
                    if(!Installed()&&!CanUpgrade()&&(File.Exists(Target)||File.Exists(Shortcut))){
                        MessageBox.Show(w,"安装位置或开始菜单中已有同名文件。请先检查原有版本，文件已保留。","浮光坞");return;
                    }
                    install.IsEnabled=false;cancel.IsEnabled=false;launch.IsEnabled=false;busy=true;install.Content="正在安装…";
                    int status=await System.Threading.Tasks.Task.Run(new Func<int>(InstallPackage));
                    if((status!=0&&status!=3010)||!Installed()){
                        throw new InvalidOperationException("Windows Installer 返回代码 "+status+"。请确认系统允许为当前用户安装软件，或使用免安装版。");
                    }
                    ready();
                    if(status==3010){details.Text="Windows 建议重启后再使用浮光坞。";return;}
                    if(launch.IsChecked!=true)return;
                }
                if(!Installed())throw new FileNotFoundException("未找到已安装的程序。");
                Process.Start(new ProcessStartInfo(Target){UseShellExecute=true,WorkingDirectory=Path.GetDirectoryName(Target)});
                busy=false;w.Close();
            }catch(Exception e){MessageBox.Show(w,e.Message,"浮光坞",MessageBoxButton.OK,MessageBoxImage.Information);}
            finally{busy=false;install.IsEnabled=cancel.IsEnabled=launch.IsEnabled=true;if(!done)install.Content="安装浮光坞";}
        };
        return w;
    }
    [STAThread] public static int Main(string[] args){
        bool verify=Array.IndexOf(args,"/preview")>=0;
        try{
            var app=new Application();
            Window w=Interface();
            if(verify){
                using(var msi=Resource("FuguangDock.msi"))if(msi.Length<5000000)throw new InvalidDataException();
                var panel=(FrameworkElement)w.Content;panel.Measure(new Size(552,Double.PositiveInfinity));
                panel.Arrange(new Rect(panel.DesiredSize));panel.UpdateLayout();
                var shot=new RenderTargetBitmap(552,(int)Math.Ceiling(panel.ActualHeight),96,96,PixelFormats.Pbgra32);
                shot.Render(panel);
                var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(shot));
                using(var f=File.Create("Setup-preview.png"))png.Save(f);return 0;
            }
            return app.Run(w);
        }catch(Exception ex){
            if(verify)File.WriteAllText("setup-error.log",ex.ToString());
            else MessageBox.Show(ex.Message,"浮光坞安装程序");
            return 1;
        }
    }
}
