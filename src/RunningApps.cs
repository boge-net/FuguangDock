using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Path=System.IO.Path;

partial class Cape {
    sealed class LiveApp {
        internal string id;
        internal List<AppWindow> windows;
        internal Entry tile;
        internal int missing;
        internal bool active {get{return windows.Any(x=>x.active);}}
        internal bool asleep {get{return windows.All(x=>x.minimized);}}
    }
    readonly List<LiveApp> opened=new List<LiveApp>();
    readonly Dictionary<string,int> pendingApps=new Dictionary<string,int>(IgnoreCase);
    readonly List<Entry> regular=new List<Entry>();
    readonly List<LiveApp> overflow=new List<LiveApp>();
    bool scanning,disposing,showTemporary=true;
    int tempCount;
    readonly DispatcherTimer poll=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(480)};
    readonly string recentPref=Path.Combine(Folder(Environment.SpecialFolder.LocalApplicationData),"CapeDusk","running.txt");

    void PrepareRunning(){
        if(regular.Count==0&&!test){
            try{if(File.Exists(recentPref))showTemporary=File.ReadAllText(recentPref).Trim()!="False";}catch{}
        }
        regular.Clear();regular.AddRange(dock);
        foreach(var entry in regular)entry.identity=RunningTarget(entry);
        ComposeApps();
    }
    void ChangeTemporary(){
        showTemporary=!showTemporary;
        ComposeApps();Fit();
        if(test)return;
        try{Directory.CreateDirectory(Path.GetDirectoryName(recentPref));File.WriteAllText(recentPref,showTemporary.ToString());}
        catch{MessageBox.Show("本次设置已生效，但未能保存。",title);}
    }
    void BeginRunning(){
        poll.Tick+=ReadRunning;
        poll.Start();
        ReadRunning(null,EventArgs.Empty);
    }
    void EndRunning(){disposing=true;poll.Stop();poll.Tick-=ReadRunning;}
    async void ReadRunning(object sender,EventArgs e){
        if(scanning||disposing||test||menu!=null&&menu.IsOpen)return;
        scanning=true;
        try{
            var snapshot=await Task.Run(new Func<List<AppWindow>>(ScanWindows));
            if(!disposing&&snapshot!=null&&(menu==null||!menu.IsOpen))SyncApps(snapshot,false);
        }catch(Exception problem){System.Diagnostics.Debug.WriteLine(problem.Message);}
        finally{scanning=false;}
    }
    void SyncApps(List<AppWindow> snapshot,bool immediate){
        var groups=snapshot.GroupBy(w=>w.Key,IgnoreCase).ToDictionary(g=>g.Key,g=>g.ToList(),IgnoreCase);
        bool changed=false;
        // A single lost observation does not remove a tile or turn off its light.
        for(int i=opened.Count-1;i>=0;i--){
            var live=opened[i];
            List<AppWindow> windows;
            if(groups.TryGetValue(live.id,out windows)){
                live.missing=0;live.windows=windows;groups.Remove(live.id);
            }else if(immediate||++live.missing>=3){
                opened.RemoveAt(i);changed=true;
            }
        }
        foreach(var id in pendingApps.Keys.Where(k=>!groups.ContainsKey(k)).ToArray())pendingApps.Remove(id);
        foreach(var pair in groups){
            int age;pendingApps.TryGetValue(pair.Key,out age);
            var app=new LiveApp{id=pair.Key,windows=pair.Value};
            if(!immediate&&age==0&&!regular.Any(x=>Matches(x,app))){pendingApps[pair.Key]=1;continue;}
            pendingApps.Remove(pair.Key);
            opened.Add(app);changed=true;
        }
        if(changed&&ComposeApps())Fit();
        RefreshLamps();
    }
    bool Matches(Entry entry,LiveApp app){
        if(string.IsNullOrEmpty(entry.identity))return false;
        var first=app.windows[0];
        if(IgnoreCase.Equals(entry.identity,app.id)||IgnoreCase.Equals(entry.identity,first.path))return true;
        if(entry.identity.StartsWith("app:",StringComparison.OrdinalIgnoreCase))return false;
        if(first.path.IndexOf(@"\WindowsApps\",StringComparison.OrdinalIgnoreCase)>=0&&
            IgnoreCase.Equals(Path.GetFileName(entry.identity),Path.GetFileName(first.path)))return true;
        if(!entry.identity.EndsWith("launch.exe",StringComparison.OrdinalIgnoreCase)&&!entry.identity.EndsWith("launcher.exe",StringComparison.OrdinalIgnoreCase))return false;
        return RunningMatches(new HashSet<string>(new[]{first.path},IgnoreCase),entry.identity);
    }
    Entry MakeTemporary(LiveApp app){
        var win=app.windows[0];
        BitmapSource pic=null;
        if(!string.IsNullOrEmpty(win.appId))pic=Art.Shell(@"shell:AppsFolder\"+win.appId);
        pic=pic??Art.VisibleCrop(Art.AppLogo(win.path))??Art.Shell(win.path)??Art.IconFile(resource,-15)??regular[0].image;
        var item=new Entry{key="temporary",path=win.path,identity=app.id,image=pic,name=Label(win),live=app};
        item.launch=()=>ActivateLive(app);
        return item;
    }
    void ActivateLive(LiveApp app){
        var active=app.windows.FirstOrDefault(w=>w.active);
        var selected=active!=null&&app.windows.Count>1?app.windows.First(w=>w!=active):app.windows[0];
        if(!BringBack(selected)&&!IsWindow(selected.hwnd))ReadRunning(null,EventArgs.Empty);
    }
    // Keep the first-seen order. Focus changes and new windows of an existing app
    // only update state, never replace the WPF tree.
    bool ComposeApps(){
        var remaining=new List<LiveApp>(opened);
        foreach(var item in regular){
            item.live=remaining.FirstOrDefault(app=>Matches(item,app));
            if(item.live!=null)remaining.Remove(item.live);
        }
        var temporary=new List<Entry>();overflow.Clear();
        if(showTemporary){
            int max=DisplayCapacity();
            foreach(var app in remaining){
                if(app.tile==null)app.tile=MakeTemporary(app);
                if(remaining.Count>max&&temporary.Count>=max-1)overflow.Add(app);
                else temporary.Add(app.tile);
            }
            if(overflow.Count!=0)temporary.Add(new Entry{
                key="more",name="其他运行中的应用 ("+overflow.Count+")",image=MoreGlyph(),launch=OtherApps});
        }
        var next=new List<Entry>(regular);
        next.InsertRange(regular.Count-lastGroup,temporary);
        tempCount=temporary.Count;
        if(next.SequenceEqual(dock))return false;
        dock.Clear();dock.AddRange(next);
        return true;
    }
    int DisplayCapacity(){
        var width=System.Windows.Forms.Screen.PrimaryScreen.WorkingArea.Width*96.0/GetDpiForSystem();
        return Math.Max(2,Math.Min(10,(int)((width-116)/43)-regular.Count));
    }
    BitmapSource MoreGlyph(){
        var element=Box(48,48,14,"EF253657","BD9DDCFB");
        var caption=Txt("•••",18,"EBF7FF",true);
        caption.HorizontalAlignment=HorizontalAlignment.Center;element.Child=caption;
        element.Measure(new Size(48,48));element.Arrange(new Rect(0,0,48,48));
        var image=new RenderTargetBitmap(96,96,192,192,System.Windows.Media.PixelFormats.Pbgra32);
        image.Render(element);image.Freeze();return image;
    }
    void OtherApps(){
        NewMenu();
        foreach(var app in overflow){
            var current=app;
            var mi=new MenuItem{Header=current.tile.name.Replace("_","__"),Icon=Pic(current.tile.image,20,20)};
            mi.Click+=delegate{ActivateLive(current);};menu.Items.Add(mi);
        }
        menu.IsOpen=true;
    }
    void LiveActions(Entry entry){
        var app=entry.live;
        Option("切换到 "+entry.name,()=>ActivateLive(app));
        if(app.windows.Count>1){
            var group=Group("选择窗口 ("+app.windows.Count+")");
            int i=0;
            foreach(var win in app.windows){
                var chosen=win;
                Inside(group,"窗口 "+(++i)+(win.minimized?"  ·  已最小化":""),()=>BringBack(chosen),win.active);
            }
        }
        if(entry.key=="temporary"){
            var shortcut=Shortcuts().FirstOrDefault(p=>Matches(new Entry{identity=RunningTarget(new Entry{key="program",path=p})},app));
            if(shortcut==null&&entry.path.IndexOf(@"\WindowsApps\",StringComparison.OrdinalIgnoreCase)<0&&LocalPath(entry.path))shortcut=entry.path;
            if(shortcut!=null&&!Enabled(shortcut))Option("固定到程序坞",()=>ChangePin(shortcut));
        }
        Split();
    }
    double ExtraAt(int i){
        return (i>=dock.Count-lastGroup?19:0)+(tempCount>0&&i>=dock.Count-lastGroup-tempCount?19:0);
    }
    string RunningAppTarget(string path){
        object shell=null,folder=null,shortcut=null,link=null,target=null;
        try{
            shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
            folder=((dynamic)shell).NameSpace(Path.GetDirectoryName(path));
            shortcut=((dynamic)folder).ParseName(Path.GetFileName(path));
            link=((dynamic)shortcut).GetLink;target=((dynamic)link).Target;
            string id=(string)((dynamic)target).Path;
            if(String.IsNullOrEmpty(id)||!id.Contains("!"))return null;
            return "app:"+id.Substring(id.LastIndexOf('\\')+1);
        }catch{return null;}
        finally{foreach(object o in new[]{target,link,shortcut,folder,shell})try{if(o!=null&&System.Runtime.InteropServices.Marshal.IsComObject(o))System.Runtime.InteropServices.Marshal.ReleaseComObject(o);}catch{}}
    }
    string RunningTarget(Entry item){
        if(item.key=="settings")return Path.Combine(Folder(Environment.SpecialFolder.Windows),"ImmersiveControlPanel","SystemSettings.exe");
        if(item.key!="explorer"&&item.key!="program")return null;
        string path=item.path;
        if(String.IsNullOrEmpty(path))return null;
        if(path.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase)){
            object shell=null,link=null;
            try{shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));link=((dynamic)shell).CreateShortcut(path);path=(string)((dynamic)link).TargetPath;}
            catch{return null;}
            finally{if(link!=null)System.Runtime.InteropServices.Marshal.ReleaseComObject(link);if(shell!=null)System.Runtime.InteropServices.Marshal.ReleaseComObject(shell);}
        }
        if(String.IsNullOrEmpty(path)||path.Contains("!"))return RunningAppTarget(item.path);
        if(!path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))return RunningAppTarget(item.path);
        try{path=Path.GetFullPath(Environment.ExpandEnvironmentVariables(path));return path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)?path:null;}catch{return null;}
    }
    bool RunningMatches(HashSet<string> paths,string target){
        if(paths.Contains(target))return true;
        if(target.StartsWith("app:",StringComparison.OrdinalIgnoreCase))return false;
        string exe=Path.GetFileName(target);
        if(!exe.EndsWith("launch.exe",StringComparison.OrdinalIgnoreCase)&&!exe.EndsWith("launcher.exe",StringComparison.OrdinalIgnoreCase))return false;
        string dir=Path.GetDirectoryName(target),win=Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        if(String.IsNullOrEmpty(dir)||dir.Equals(win,StringComparison.OrdinalIgnoreCase)||dir.StartsWith(win+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))return false;
        if(new[]{Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)}.Any(x=>dir.Equals(x,StringComparison.OrdinalIgnoreCase)))return false;
        return paths.Any(p=>p.StartsWith(dir+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase));
    }
}
