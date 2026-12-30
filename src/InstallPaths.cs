using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

// Shared by the wizard, the dock and its detached updater.
internal static class InstallPaths {
    internal const string UpgradeCode="{E4EDEB59-C50D-4F55-9BED-790DB1772330}";
    internal const string ExeName="FuguangDock.exe";
    internal static readonly string DefaultDirectory=Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","FuguangDock");

    [DllImport("msi.dll",CharSet=CharSet.Unicode)]
    static extern uint MsiEnumRelatedProducts(string upgrade,uint reserved,uint index,StringBuilder product);
    [DllImport("msi.dll",CharSet=CharSet.Unicode)]
    internal static extern int MsiQueryProductState(string product);
    [DllImport("msi.dll",CharSet=CharSet.Unicode)]
    static extern uint MsiGetProductInfo(string product,string property,StringBuilder text,ref uint count);

    internal static bool Same(string a,string b){return string.Equals(a,b,StringComparison.OrdinalIgnoreCase);}
    internal static string App(string directory){return Path.Combine(directory,ExeName);}
    internal static string Normalize(string value){
        string path=(value??"").Replace('/','\\').TrimEnd('\\');
        if(!Regex.IsMatch(path,@"\A[A-Za-z]:\\.+\z"))
            throw new InvalidDataException(@"请选择本地磁盘中的文件夹，例如 D:\软件\浮光坞。");
        foreach(string part in path.Substring(3).Split('\\')){
            if(part.Length==0||part.EndsWith(".")||part.EndsWith(" ")||part.IndexOfAny(Path.GetInvalidFileNameChars())>=0||
                Regex.IsMatch(part,@"\A(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(\.|\z)",RegexOptions.IgnoreCase))
                throw new InvalidDataException("文件夹名称无效，请检查路径或点击「浏览」重新选择。");
        }
        if(path.Length>230)throw new InvalidDataException("安装路径过长，请选择较短的文件夹名称。");
        return Path.GetFullPath(path);
    }
    static InvalidOperationException BadRecord(){
        return new InvalidOperationException("安装记录与程序路径不一致。请在 Windows「已安装的应用」中检查浮光坞后再试，原有设置将保留。");
    }
    internal static string RegisteredDirectory(){
        // Resolve the MSI for this user. Older releases only recorded InstallDir.
        var product=new StringBuilder(39);
        string found=null;
        for(uint index=0;;index++){
            uint result=MsiEnumRelatedProducts(UpgradeCode,0,index,product);
            if(result==259)break; // ERROR_NO_MORE_ITEMS
            if(result!=0)throw BadRecord();
            string code=product.ToString();
            if(MsiQueryProductState(code)!=5)continue;
            if(found!=null)throw BadRecord();
            string registry=Registry.GetValue(@"HKEY_CURRENT_USER\Software\FuguangDock","InstallDir",null) as string;
            var location=new StringBuilder(512);
            uint size=(uint)location.Capacity;
            if(MsiGetProductInfo(code,"InstallLocation",location,ref size)==0&&size>0)
                found=Normalize(location.ToString());
            if(!string.IsNullOrWhiteSpace(registry)){
                string path=Normalize(registry);
                if(found!=null&&!Same(found,path))throw BadRecord();
                found=path;
            }
            if(found==null)throw BadRecord();
        }
        return found;
    }
    internal static bool Installed(string exe){
        if(!Same(Path.GetFileName(exe),ExeName))return false;
        string directory=RegisteredDirectory();
        if(directory!=null&&Same(exe,App(directory)))return true;
        if(Same(exe,App(DefaultDirectory)))throw BadRecord();
        return false;
    }
    internal static ProcessStartInfo Installer(string msi,string directory){
        string path=Normalize(directory);
        if(msi.IndexOf('"')>=0||!Path.IsPathRooted(msi))throw new InvalidDataException();
        return new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"msiexec.exe"),
            "/i \""+msi+"\" INSTALLDIR=\""+path+"\" /qn /norestart"){UseShellExecute=false,CreateNoWindow=true};
    }
}
