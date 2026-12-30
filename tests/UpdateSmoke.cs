using System;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

partial class Cape {
    static void InvalidUpdate(Action action){
        try{action();}catch(InvalidDataException){return;}
        throw new Exception("Accepted an invalid release");
    }
    static GitHubUpdate.Release Sample(string json){return GitHubUpdate.Parse(Encoding.UTF8.GetBytes(json));}
    static string SampleAsset(string name,string number){
        return "{\"name\":\""+name+"\",\"state\":\"uploaded\",\"size\":10355712,\"digest\":\"sha256:"+
            new string('c',64)+"\",\"browser_download_url\":\""+GitHubUpdate.Repo+"/download/v"+number+"/"+name+"\"}";
    }
    static void RenderUpdate(Window dialog,string name){
        var panel=(FrameworkElement)dialog.Content;
        panel.Measure(new Size(464,Double.PositiveInfinity));
        panel.Arrange(new Rect(panel.DesiredSize));panel.UpdateLayout();
        var shot=new RenderTargetBitmap(464,(int)Math.Ceiling(panel.ActualHeight),96,96,PixelFormats.Pbgra32);
        shot.Render(panel);
        using(var file=File.Create(name))Art.Save(shot,file);
    }
    void TestUpdates(){
        if(!test)throw new InvalidOperationException();
        string current=GitHubUpdate.Current.ToString(3);
        string future=GitHubUpdate.Current.Major+"."+GitHubUpdate.Current.Minor+"."+(GitHubUpdate.Current.Build+10);
        string stable="{\"draft\":false,\"prerelease\":false,\"tag_name\":\"v"+current+"\"}";
        string candidate="{\"draft\":false,\"prerelease\":false,\"tag_name\":\"v"+future+"\",\"assets\":["+
            SampleAsset("FuguangDock.exe",future)+","+SampleAsset("FuguangDock-"+future+"-x64.msi",future)+"]}";
        if(Sample(stable).Newer||Sample(stable.Replace(current,"1.9.9")).Newer||
           UpdateFiles.ParseVersion("2.10.0")<=UpdateFiles.ParseVersion("2.9.9"))throw new Exception("Version order");
        InvalidUpdate(()=>Sample(stable.Replace("false","true")));
        InvalidUpdate(()=>Sample(stable.Replace(current,current+"-rc1")));
        InvalidUpdate(()=>Sample(candidate.Replace("github.com/","github.com.invalid/")).SelectFiles(false));
        InvalidUpdate(()=>Sample(candidate.Replace("sha256:","sha1:")).SelectFiles(true));
        InvalidUpdate(()=>Sample(candidate.Replace("FuguangDock.exe","Other.exe")).SelectFiles(false));
        InvalidUpdate(()=>Sample(candidate.Replace("10355712","999999999")).SelectFiles(false));
        InvalidUpdate(()=>UpdateFiles.Verify(new MemoryStream(new byte[]{3,4,5}),new string('a',64)));
        if(GitHubUpdate.IsDelivery(new Uri("http://github.com/"))||GitHubUpdate.IsDelivery(new Uri("https://github.com.invalid/")))
            throw new Exception("Insecure redirect");
        var r=Sample(candidate);if(!r.Newer)throw new Exception("Future version ignored");
        var dialog=new UpdateDialog(this);
        dialog.ShowRelease(Sample(stable));RenderUpdate(dialog.window,"Update-current.png");
        r.SelectFiles(false);if(r.installed||r.file.name!=UpdateFiles.ExeName)throw new Exception("Portable selection");
        dialog.ShowRelease(r);RenderUpdate(dialog.window,"Update-offer.png");
        r.SelectFiles(true);if(!r.installed||!r.file.name.EndsWith(".msi"))throw new Exception("Installed selection");
        using(var embedded=UpdateResource("Apply.exe"))if(embedded.Length<4000)throw new Exception("Missing update helper");
        dialog.window.Close();
    }
}
