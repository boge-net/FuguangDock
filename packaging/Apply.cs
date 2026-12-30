using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("浮光坞更新助手")]
[assembly: AssemblyVersion("2.5.0.0")]

internal static class Apply {
    static string stage, target, payload, backup, candidate, originalHash, appHash, packageHash, nonce;
    static bool installed, replaced, launched;
    static Version version;
    static string Read(){var s=Console.ReadLine();if(string.IsNullOrEmpty(s)||s.Length>128)throw new InvalidDataException();return s;}
    static void Check(string path,string hash){
        using(var file=File.OpenRead(path))UpdateFiles.Verify(file,hash);
    }
    static string MsiValue(dynamic db,string key){
        dynamic view=db.OpenView(("SELECT ~Value~ FROM ~Property~ WHERE ~Property~='"+key+"'").Replace('~',(char)96));
        try{
            view.Execute(null);
            dynamic row=view.Fetch();
            if(row==null)throw new InvalidDataException();
            try{return (string)row.StringData[1];}finally{Marshal.ReleaseComObject(row);}
        }finally{view.Close();Marshal.ReleaseComObject(view);}
    }
    static void CheckMsi(){
        dynamic installer=Activator.CreateInstance(Type.GetTypeFromProgID("WindowsInstaller.Installer"));
        try{
            dynamic db=installer.OpenDatabase(payload,0);
            try{
                if(MsiValue(db,"ProductName")!="FuguangDock"||MsiValue(db,"UpgradeCode")!=InstallPaths.UpgradeCode||
                    MsiValue(db,"ProductVersion")!=version.ToString(3))throw new InvalidDataException("安装包型号或版本不符。");
            }finally{Marshal.ReleaseComObject(db);}
        }finally{Marshal.ReleaseComObject(installer);}
    }
    static void Prepare(Process parent){
        target=parent.MainModule.FileName;
        var current=AssemblyName.GetAssemblyName(target).Version;
        UpdateFiles.VerifyApp(target,current);
        if(current!=Assembly.GetExecutingAssembly().GetName().Version||parent.SessionId!=Process.GetCurrentProcess().SessionId)
            throw new InvalidDataException();
        version=UpdateFiles.ParseVersion(Read());
        packageHash=Read();appHash=Read();
        if(version<=current||!UpdateFiles.ValidHash(appHash)||!UpdateFiles.ValidHash(packageHash))
            throw new InvalidDataException("更新版本无效。");
        installed=InstallPaths.Installed(target);
        payload=Path.Combine(stage,UpdateFiles.Name(installed,version));
        if((File.GetAttributes(payload)&FileAttributes.ReparsePoint)!=0||
            (File.GetAttributes(target)&(FileAttributes.ReparsePoint|FileAttributes.ReadOnly))!=0)
            throw new IOException("当前程序为只读或链接文件。");
        using(var file=File.OpenRead(target))originalHash=UpdateFiles.Hash(file);
        Check(payload,packageHash);
        if(installed){CheckMsi();return;}
        if(packageHash!=appHash)throw new InvalidDataException();
        UpdateFiles.VerifyApp(payload,version);
        // Keep the replacement on the same volume as the portable app.
        backup=target+"."+nonce+".bak";
        candidate=target+"."+nonce+".new";
        File.Copy(payload,candidate,false);
        Check(candidate,appHash);
    }
    static void Install(){
        Check(target,originalHash);
        if(InstallPaths.Installed(target)!=installed)throw new IOException("安装记录已发生变化，请重新检查更新。");
        if(installed){
            using(var locked=File.OpenRead(payload)){
                UpdateFiles.Verify(locked,packageHash);
                var start=InstallPaths.Installer(payload,Path.GetDirectoryName(target));
                using(var p=Process.Start(start)){
                    p.WaitForExit();
                    if(p.ExitCode==3010)throw new IOException("Windows 需要重启才能完成更新。");
                    if(p.ExitCode!=0)throw new IOException("Windows Installer 返回代码 "+p.ExitCode+"。");
                }
            }
        }else{
            Check(candidate,appHash);
            for(int i=0;;i++){
                try{File.Replace(candidate,target,backup);replaced=true;break;}
                catch(IOException){if(i>=9)throw;Thread.Sleep(250);}
            }
        }
        if(installed&&!InstallPaths.Installed(target))throw new IOException("更新后的安装目录与原目录不符。");
        Check(target,appHash);
        UpdateFiles.VerifyApp(target,version);
    }
    static Process StartDock(string args){
        return Process.Start(new ProcessStartInfo(target,args){
            WorkingDirectory=Path.GetDirectoryName(target),UseShellExecute=false});
    }
    static void Restart(){
        using(var available=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\FuguangDock.Ready."+nonce))
        using(var app=StartDock("/updated "+nonce)){
            launched=true;
            for(int i=0;i<100;i++){
                if(available.WaitOne(200)){
                    if(replaced)TryDelete(backup);
                    return;
                }
                if(app.HasExited){launched=false;throw new IOException("新版本未完成启动。");}
            }
            throw new IOException("尚未收到启动确认。请检查浮光坞是否已打开。");
        }
    }
    static void TryDelete(string path){try{if(!string.IsNullOrEmpty(path))File.Delete(path);}catch{}}
    static string Recover(){
        if(launched)return "请从程序所在目录检查当前版本。";
        try{
            if(replaced){
                Check(backup,originalHash);
                if(File.Exists(target)){Check(target,appHash);File.Replace(backup,target,null);}
                else File.Move(backup,target);
            }
            Check(target,originalHash);
            using(var restored=StartDock("/updated "+nonce)){}
            return "已重新启动原版本。";
        }catch{return "请从 GitHub 发布页重新下载。原有偏好与固定应用仍保留在本机。";}
    }
    [STAThread] static int Main(){
        bool handoff=false;
        try{
            stage=Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            if(!UpdateFiles.IsStage(stage)||!Console.IsInputRedirected||!Console.IsOutputRedirected)return 1;
            nonce=Path.GetFileName(stage);
            using(var parent=Process.GetProcessById(int.Parse(Read()))){
                Prepare(parent);
                Console.WriteLine("READY");Console.Out.Flush();
                if(Read()!="APPLY"||!parent.WaitForExit(20000))return 2;
            }
            handoff=true;Install();Restart();
            return 0;
        }catch(Exception error){
            if(handoff){
                var result=Recover();
                MessageBox.Show(error.Message+Environment.NewLine+result,"浮光坞 · 更新未完成",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            }else{
                try{Console.WriteLine("ERROR");}catch{}
            }
            return 1;
        }finally{
            TryDelete(candidate);
            if(handoff)TryDelete(payload);
        }
    }
}
