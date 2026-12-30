using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media.Imaging;

partial class Cape {
    static string updateId;
    void SignalStartup(){
        if(string.IsNullOrEmpty(updateId))return;
        Guid id;
        if(!Guid.TryParseExact(updateId,"N",out id))return;
        try{
            using(var signal=EventWaitHandle.OpenExisting(@"Local\FuguangDock.Ready."+updateId))signal.Set();
        }catch(WaitHandleCannotBeOpenedException){return;}
        var stage=Path.Combine(UpdateFiles.Updates,updateId);
        Task.Run(async delegate{
            for(int i=0;i<8&&Directory.Exists(stage);i++){
                await Task.Delay(750).ConfigureAwait(false);UpdateFiles.Cleanup(stage);
            }
        });
    }
    static Stream UpdateResource(string name){
        var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        if(stream==null)throw new FileNotFoundException("浮光坞的更新组件缺失。");
        return stream;
    }
    UpdateDialog updates;
    void CheckForUpdates(){
        if(updates!=null){updates.window.Activate();return;}
        updates=new UpdateDialog(this);
        try{updates.window.ShowDialog();}finally{updates=null;}
    }
    // Start a small, bundled helper, not a script or an executable supplied by a release note.
    // The helper derives the application path from this live process and waits for an orderly exit.
    static async Task Handoff(string stage,GitHubUpdate.Release offer){
        string helper=Path.Combine(stage,"Apply.exe");
        using(var embedded=UpdateResource("Apply.exe"))
        using(var output=new FileStream(helper,FileMode.CreateNew,FileAccess.Write))embedded.CopyTo(output);
        var info=new ProcessStartInfo(helper){WorkingDirectory=stage,CreateNoWindow=true,
            UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true};
        using(var child=Process.Start(info))
        using(var input=child.StandardInput)
        using(var current=Process.GetCurrentProcess()){
            input.AutoFlush=true;
            input.WriteLine(current.Id);
            input.WriteLine(offer.version.ToString(3));
            input.WriteLine(offer.file.Hash);
            input.WriteLine(offer.portable.Hash);
            var response=child.StandardOutput.ReadLineAsync();
            if(await Task.WhenAny(response,Task.Delay(30000))!=response||await response!="READY"){
                input.Close();
                if(!child.HasExited)await Task.Run(()=>child.WaitForExit(1000));
                throw new IOException("无法准备更新，请检查程序目录的写入权限和可用空间。");
            }
            input.WriteLine("APPLY");
        }
    }
    sealed class UpdateDialog {
        internal readonly Window window;
        readonly TextBlock heading,info,version;
        readonly ProgressBar progress;
        readonly Button primary,cancel,notes;
        readonly Cape dock;
        readonly CancellationTokenSource stop=new CancellationTokenSource();
        GitHubUpdate.Release offer;
        bool closed,applying;
        internal UpdateDialog(Cape owner){
            dock=owner;
            using(var xml=UpdateResource("UpdateWindow.xaml"))window=(Window)XamlReader.Load(xml);
            if(!test)window.Owner=dock;
            using(var image=Artwork(0)){
                var cover=new BitmapImage();
                cover.BeginInit();cover.CacheOption=BitmapCacheOption.OnLoad;cover.DecodePixelWidth=980;
                cover.StreamSource=image;cover.EndInit();cover.Freeze();
                ((Image)window.FindName("Image")).Source=cover;
            }
            heading=(TextBlock)window.FindName("Headline");info=(TextBlock)window.FindName("Info");
            version=(TextBlock)window.FindName("Version");
            primary=(Button)window.FindName("Main");cancel=(Button)window.FindName("Cancel");notes=(Button)window.FindName("Notes");
            progress=(ProgressBar)window.FindName("Progress");
            version.Text="当前版本   "+GitHubUpdate.Current.ToString(3)+"    ·    Windows x64";
            window.Closing+=(s,e)=>{if(applying)e.Cancel=true;};
            window.Closed+=delegate{closed=true;stop.Cancel();};
            notes.Click+=delegate{Run(offer==null?GitHubUpdate.Repo+"/latest":offer.Page);};
            cancel.Click+=delegate{if(!applying&&window.IsVisible)window.Close();};
            primary.Click+=async delegate{
                if(offer==null)await Check();
                else if(offer.Newer)await Update();
                else window.Close();
            };
            window.ContentRendered+=async delegate{if(!test)await Check();};
            Busy("正在检查更新…","正在连接 GitHub，获取最新正式版。",true);
        }
        void Busy(string titleText,string text,bool indeterminate){
            heading.Text=titleText;info.Text=text;progress.Value=0;
            progress.Visibility=Visibility.Visible;progress.IsIndeterminate=indeterminate;
            primary.Visibility=Visibility.Collapsed;cancel.Visibility=Visibility.Visible;
            cancel.Content="取消";
        }
        void Finish(string titleText,string text,string button,bool showCancel){
            progress.IsIndeterminate=false;progress.Visibility=Visibility.Hidden;
            heading.Text=titleText;info.Text=text;
            primary.Visibility=Visibility.Visible;primary.Content=button;
            cancel.Content=offer==null?"关闭":"稍后再说";
            cancel.Visibility=showCancel?Visibility.Visible:Visibility.Collapsed;
        }
        internal void ShowRelease(GitHubUpdate.Release release){
            offer=release;
            string number=release.version.ToString(3);
            if(release.Newer){
                string size=(release.file.size/1048576.0).ToString("0.0")+" MB";
                Finish("发现新版本  "+number,(release.installed?"安装版":"免安装版")+"  ·  "+size+
                    "。更新后将自动重启浮光坞，保留固定软件、图标顺序和所有个人设置。","立即更新",true);
            }else{
                Finish(release.version==GitHubUpdate.Current?"已是最新版本":"当前版本比发布版更新",
                    "GitHub 最新正式版为 "+number+"。无需更新，已保留当前版本和设置。","完成",false);
            }
        }
        void Failed(Exception e){
            if(closed)return;
            string reason=e is InvalidDataException?e.Message:e is UnauthorizedAccessException?
                "当前文件夹无法写入，请检查目录权限。":e is HttpRequestException||e is OperationCanceledException?
                "暂时无法连接 GitHub，请检查网络后重试。":e is InvalidOperationException||e is IOException?
                e.Message:"暂时无法读取发布信息，请稍后重试。";
            string titleText=offer==null?"未能检查更新":"未能完成更新";
            offer=null;Finish(titleText,reason+" 当前版本仍可使用。","重试",true);
        }
        async Task Check(){
            if(closed)return;
            Busy("正在检查更新…","正在连接 GitHub，获取最新正式版。",true);
            try{
                var result=await GitHubUpdate.Check(stop.Token);
                if(closed)return;
                if(result.Newer)result.SelectFiles(InstallPaths.Installed(dock.exe));
                ShowRelease(result);
            }catch(Exception e){Failed(e);}
        }
        async Task Update(){
            if(closed||applying||offer==null||!offer.Newer)return;
            string stage=Path.Combine(UpdateFiles.Updates,Guid.NewGuid().ToString("N"));
            bool ready=false;
            try{
                Busy("正在下载  "+offer.version.ToString(3),"下载完成后会校验文件。可随时取消下载。",false);
                var reporter=new Progress<int>(value=>{
                    if(closed||applying||offer==null)return;
                    progress.Value=value;heading.Text="正在下载  ·  "+value+"%";
                });
                Directory.CreateDirectory(stage);
                await GitHubUpdate.Download(offer,stage,reporter,stop.Token);
                if(closed)return;
                applying=true;
                Busy("正在准备更新…","校验已通过。浮光坞即将重启，请稍候。",true);
                cancel.IsEnabled=false;notes.IsEnabled=false;
                await Handoff(stage,offer);
                ready=true;applying=false;window.Close();dock.Close();
            }catch(Exception ex){
                applying=false;cancel.IsEnabled=true;notes.IsEnabled=true;
                if(!ready)Failed(ex);
            }finally{
                if(!ready)UpdateFiles.Cleanup(stage);
            }
        }
    }
}
