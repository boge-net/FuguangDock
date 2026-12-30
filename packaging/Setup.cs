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
[assembly: AssemblyVersion("2.5.0.0")]

static class Setup {
    const string Product="{67163BAD-059C-4ABB-9E97-88EFBF2365DA}";
    static readonly string Shortcut=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"FuguangDock.lnk");
    static readonly string Startup=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"浮光坞.lnk");
    static bool Installed(string path){
        return InstallPaths.MsiQueryProductState(Product)==5&&File.Exists(InstallPaths.App(path))&&
            InstallPaths.Same(InstallPaths.RegisteredDirectory(),path);
    }
    // Never claim an unrelated shortcut or opt the user into starting at login.
    static bool MatchLink(string linkPath,string previous,string replacement){
        if(!File.Exists(linkPath)||previous==null)return false;
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        try{
            dynamic link=shell.CreateShortcut(linkPath);
            try{
                if(!InstallPaths.Same((string)link.TargetPath,InstallPaths.App(previous)))return false;
                if(replacement!=null){
                    string exe=InstallPaths.App(replacement);
                    link.TargetPath=exe;link.WorkingDirectory=replacement;link.IconLocation=exe+",0";link.Save();
                }
                return true;
            }finally{Marshal.ReleaseComObject(link);}
        }finally{Marshal.ReleaseComObject(shell);}
    }
    static void Validate(string path,string previous){
        if(!InstallPaths.Same(InstallPaths.RegisteredDirectory(),previous)||InstallPaths.MsiQueryProductState(Product)==5)
            throw new InvalidOperationException("安装状态已更改，请重新打开安装向导。");
        var drive=new DriveInfo(Path.GetPathRoot(path));
        if(!drive.IsReady||drive.DriveType==DriveType.Network||drive.DriveType==DriveType.CDRom)
            throw new IOException("请选择可用的本地磁盘。");
        string target=InstallPaths.App(path);
        if((!InstallPaths.Same(path,previous)&&(File.Exists(target)||Directory.Exists(target)))||
           (File.Exists(Shortcut)&&!MatchLink(Shortcut,previous,null)))
            throw new IOException("目标位置或开始菜单中已有同名文件。请检查文件或更换安装目录，原文件已保留。");
        if(previous!=null){
            string old=InstallPaths.App(previous);
            if(!File.Exists(old))throw new IOException("未找到旧版程序，请检查原磁盘与安装目录。");
            if(!InstallPaths.Same(AssemblyName.GetAssemblyName(old).Name,"FuguangDock"))
                throw new IOException("原目录中的程序与安装记录不符，已停止安装。");
            foreach(var process in Process.GetProcessesByName("FuguangDock")){
                using(process){
                    try{if(InstallPaths.Same(process.MainModule.FileName,old))
                        throw new IOException("请先右键程序坞并选择「退出」，再继续安装。");}
                    catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
                }
            }
        }
        try{
            Directory.CreateDirectory(path);
            string probe=Path.Combine(path,Guid.NewGuid().ToString("N").Substring(0,16)+".tmp");
            using(new FileStream(probe,FileMode.CreateNew,FileAccess.Write,FileShare.None,1,FileOptions.DeleteOnClose)){}
        }catch(UnauthorizedAccessException){
            throw new IOException("当前用户不能写入此目录。请选择有写入权限的文件夹，或恢复默认目录。");
        }
    }
    static Stream Resource(string name){
        Stream data=Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        if(data==null)throw new InvalidDataException("安装文件不完整，请重新下载。");
        return data;
    }
    static int InstallPackage(string directory){
        var temp=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"FuguangDock-"+Guid.NewGuid().ToString("N")));
        var path=Path.Combine(temp.FullName,"FuguangDock.msi");
        try{
            using(var input=Resource("FuguangDock.msi"))
            using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write))input.CopyTo(output);
            var start=InstallPaths.Installer(path,directory);
            using(var p=Process.Start(start)){p.WaitForExit();return p.ExitCode;}
        }finally{
            try{File.Delete(path);temp.Delete(false);}catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }
    static string Input(string text){
        string value=text.Trim();
        // Preserve a literal %name% inside an absolute path returned by the picker.
        return value.StartsWith("%")?Environment.ExpandEnvironmentVariables(value):value;
    }
    static Window Interface(bool preview){
        Window w;
        using(var stream=Resource("Setup.xaml"))w=(Window)XamlReader.Load(stream);
        using(var stream=Resource("Polar.png")){
            ((Image)w.FindName("Cover")).Source=BitmapFrame.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
        }
        var heading=(TextBlock)w.FindName("Heading");var details=(TextBlock)w.FindName("Details");
        var install=(Button)w.FindName("Install");var cancel=(Button)w.FindName("Cancel");
        var launch=(CheckBox)w.FindName("Launch");bool busy=false,done=false;
        var box=(TextBox)w.FindName("DirectoryBox");var browse=(Button)w.FindName("Browse");
        var restore=(Button)w.FindName("Restore");var hint=(TextBlock)w.FindName("Hint");
        var location=(StackPanel)w.FindName("Location");
        string previous=preview?null:InstallPaths.RegisteredDirectory();
        box.Text=preview?@"D:\应用程序\浮光坞":previous??InstallPaths.DefaultDirectory;
        string chosen=previous;
        Action ready=delegate{
            done=true;heading.Text="浮光坞已安装";box.Text=chosen;
            details.Text="按 Win + D 回到桌面，把应用快捷方式拖进底部程序坞。退出后，可在开始菜单搜索 FuguangDock 重新打开。";
            box.IsReadOnly=true;restore.Visibility=browse.Visibility=Visibility.Collapsed;box.Height=40;
            launch.Visibility=Visibility.Collapsed;install.Content="启动浮光坞";cancel.Content="关闭";
        };
        if(previous!=null){
            if(Installed(previous))ready();
            else{
                heading.Text="更新到浮光坞 2.5.0";
                details.Text="已找到旧版安装目录。可以继续使用，也可以选择新文件夹。更新前请右键退出旧版程序坞。";
                install.Content="更新浮光坞";
            }
        }
        string action=(string)install.Content;
        restore.Click+=delegate{box.Text=InstallPaths.DefaultDirectory;};
        browse.Click+=delegate{
            try{
                string selected=FolderPicker.Choose(w,Input(box.Text));
                if(selected!=null)box.Text=InstallPaths.Same(selected,Path.GetPathRoot(selected))?
                    Path.Combine(selected,"FuguangDock"):selected;
            }catch(Exception ex){MessageBox.Show(w,ex.Message,"选择目录");}
        };
        cancel.Click+=delegate{if(!busy)w.Close();};
        w.Closing+=(sender,e)=>{if(busy)e.Cancel=true;};
        install.Click+=async delegate{
            try{
                if(!done){
                    chosen=InstallPaths.Normalize(Input(box.Text));
                    box.Text=chosen;
                    Validate(chosen,previous);
                    bool moveStartup=previous!=null&&!InstallPaths.Same(previous,chosen)&&MatchLink(Startup,previous,null);
                    install.IsEnabled=cancel.IsEnabled=launch.IsEnabled=location.IsEnabled=false;busy=true;
                    install.Content=previous==null?"正在安装…":"正在更新…";
                    int status=await System.Threading.Tasks.Task.Run(()=>InstallPackage(chosen));
                    if(status!=0&&status!=3010)
                        throw new InvalidOperationException("Windows Installer 返回代码 "+status+"。请检查磁盘空间和目录权限后重试。");
                    if(!Installed(chosen))throw new IOException("安装后的程序位置与所选目录不符，请检查 Windows 安装记录。");
                    ready();
                    if(moveStartup){
                        try{
                            if(!MatchLink(Startup,previous,chosen))hint.Text="登录启动快捷方式已变化，请在右键菜单中检查登录启动设置。";
                        }catch{hint.Text="登录启动快捷方式未能迁移，请检查启动文件夹中的浮光坞快捷方式。";}
                    }
                    if(status==3010){details.Text="Windows 建议重启后再使用浮光坞。";return;}
                    if(launch.IsChecked!=true)return;
                }
                if(!Installed(chosen))throw new FileNotFoundException("未找到已安装的程序。");
                Process.Start(new ProcessStartInfo(InstallPaths.App(chosen)){UseShellExecute=true,WorkingDirectory=chosen});
                busy=false;w.Close();
            }catch(Exception e){MessageBox.Show(w,e.Message,"浮光坞",MessageBoxButton.OK,MessageBoxImage.Information);}
            finally{busy=false;location.IsEnabled=install.IsEnabled=cancel.IsEnabled=launch.IsEnabled=true;if(!done)install.Content=action;}
        };
        return w;
    }
    [STAThread] public static int Main(string[] args){
        bool verify=Array.IndexOf(args,"/preview")>=0;
        try{
            var app=new Application();
            Window w=Interface(verify);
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
