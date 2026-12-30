using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.Win32;

internal static class UpdateFiles {
    internal const string UpgradeCode="{E4EDEB59-C50D-4F55-9BED-790DB1772330}";
    internal const string ExeName="FuguangDock.exe";
    internal const long MaxBytes=64*1024*1024;
    internal static readonly string AppData=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    internal static readonly string Updates=Path.Combine(AppData,"CapeDusk","Updates");
    internal static readonly string InstalledPath=Path.Combine(AppData,"Programs","FuguangDock",ExeName);
    internal static Version ParseVersion(string digits){
        Version v;
        if(digits==null||!Regex.IsMatch(digits,@"\A[0-9]{1,3}\.[0-9]{1,3}\.[0-9]{1,5}\z")||
            !Version.TryParse(digits,out v)||v.ToString(3)!=digits||v.Major>255||v.Minor>255||v.Build>65535)
            throw new InvalidDataException("版本号格式不受支持。");
        return new Version(v.Major,v.Minor,v.Build,0);
    }
    internal static bool Installed(string exe){
        string path=Registry.GetValue(@"HKEY_CURRENT_USER\Software\FuguangDock","InstallDir",null) as string;
        if(!string.IsNullOrWhiteSpace(path)&&string.Equals(Path.Combine(path,ExeName),exe,StringComparison.OrdinalIgnoreCase)){
            if(!string.Equals(InstalledPath,exe,StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("请通过发布页的安装包更新自定义安装目录。");
            return true;
        }
        if(string.Equals(InstalledPath,exe,StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("没有找到安装记录，请先使用安装向导修复。");
        return false;
    }
    internal static string Name(bool installed,Version v){
        return installed?"FuguangDock-"+v.ToString(3)+"-x64.msi":ExeName;
    }
    internal static bool ValidHash(string hash){return hash!=null&&Regex.IsMatch(hash,@"\A[0-9a-fA-F]{64}\z");}
    internal static string Hash(Stream input){
        using(var alg=SHA256.Create()){
            return BitConverter.ToString(alg.ComputeHash(input)).Replace("-","").ToLowerInvariant();
        }
    }
    internal static void Verify(Stream input,string hash){
        if(input.Length<1||input.Length>MaxBytes||!ValidHash(hash)||
            !string.Equals(Hash(input),hash,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("文件校验未通过，已中止更新。");
    }
    internal static void VerifyApp(string file,Version version){
        var identity=AssemblyName.GetAssemblyName(file);
        if(!string.Equals(identity.Name,"FuguangDock",StringComparison.OrdinalIgnoreCase)||identity.Version!=version)
            throw new InvalidDataException("程序名称或版本不匹配。");
    }
    internal static bool IsStage(string path){
        Guid id;
        return !string.IsNullOrEmpty(path)&&Guid.TryParseExact(Path.GetFileName(path),"N",out id)&&
            string.Equals(Path.GetDirectoryName(path),Updates,StringComparison.OrdinalIgnoreCase)&&
            (File.GetAttributes(path)&FileAttributes.ReparsePoint)==0;
    }
    internal static void Cleanup(string stage){
        // The helper itself may still be exiting. Never traverse a directory or erase user files.
        try{
            if(!IsStage(stage))return;
            foreach(string path in Directory.GetFiles(stage)){
                string leaf=Path.GetFileName(path);
                if(leaf=="Apply.exe"||leaf==ExeName||Regex.IsMatch(leaf,@"\AFuguangDock-[0-9]+\.[0-9]+\.[0-9]+-x64\.msi\z"))
                    File.Delete(path);
            }
            Directory.Delete(stage,false);
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
}
