using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Executed only by /proof or /self-test. No Explorer settings, shortcuts or preferences are changed.
partial class Cape {
    void Capture(string path){
        root.Measure(new Size(W,Height));root.Arrange(new Rect(0,0,W,Height));root.UpdateLayout();
        var bmp=new RenderTargetBitmap((int)Math.Ceiling(W*1.25),(int)Math.Ceiling(Height*1.25),120,120,PixelFormats.Pbgra32);
        bmp.Render(root);
        using(var file=File.Create(path))Art.Save(bmp,file);
    }
    static void Pump(){
        var frame=new DispatcherFrame();
        var elapsed=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(430)};
        elapsed.Tick+=(s,e)=>{elapsed.Stop();frame.Continue=false;};elapsed.Start();Dispatcher.PushFrame(frame);
    }
    void CheckOpenApps(bool portable){
        var first=regular.First(x=>x.key=="explorer");
        var settings=regular.First(x=>x.key=="settings");
        int count=regular.Count;
        var a=new AppWindow{path=first.identity,hwnd=new IntPtr(1),active=true};
        var b=new AppWindow{path=first.identity,hwnd=new IntPtr(2)};
        var c=new AppWindow{path=settings.identity,hwnd=new IntPtr(3),minimized=true};
        string sample=Path.Combine(Environment.SystemDirectory,"charmap.exe");
        var d=new AppWindow{path=sample,appId="Demo!TestApp",hwnd=new IntPtr(4)};
        var sampleSet=new System.Collections.Generic.List<AppWindow>{a,b,c,d};
        SyncApps(sampleSet,false);
        if(tempCount!=0)throw new Exception("Transient tile visible");
        SyncApps(sampleSet,false);
        if(tempCount!=1||dock.Count!=count+1||first.live.windows.Count!=2||lamps[first].State!=3||lamps[settings].State!=1)
            throw new Exception("Window grouping, state or deduplication failed");
        var same=dockRoot;
        a.active=false;d.active=true;
        sampleSet.Reverse();
        for(int i=0;i<50;i++)SyncApps(sampleSet,false);
        if(dockRoot!=same||lamps[first].State!=2)throw new Exception("Focus change rebuilt the dock");
        for(int i=0;i<Themes.Length;i++){SetStyle(i);Capture(Themes[i]+"-running.png");}
        sampleSet.Remove(d);
        SyncApps(sampleSet,false);SyncApps(sampleSet,false);
        if(tempCount!=1)throw new Exception("Removed on a momentary gap");
        SyncApps(sampleSet,false);
        if(tempCount!=0||dock.Count!=count)throw new Exception("Close cleanup failed");
        ChangeTemporary();sampleSet.Add(d);SyncApps(sampleSet,true);
        if(tempCount!=0)throw new Exception("Toggle off failed");
        ChangeTemporary();if(tempCount!=1)throw new Exception("Toggle on failed");
        SyncApps(new System.Collections.Generic.List<AppWindow>(),true);
        if(!portable){
            var snapshot=ScanWindows();
            if(snapshot==null)throw new Exception("EnumWindows failed");
            SyncApps(snapshot,true);
            SetStyle(0);
            Capture("Live.png");
            File.WriteAllLines("Live.txt",dock.Select(t=>t.key+"  "+t.name+"  "+(t.live==null?"-":t.live.windows.Count+" windows "+(t.live.active?"front":t.live.asleep?"min":"bg"))));
        }
    }
    void Proof(bool portable){
        TestUpdates();
        if(dock.Count<2||dock.Any(x=>x.image==null||x.path==null&&x.launch==null))
            throw new Exception("Missing entry or icon");
        if(Math.Abs(area.Bottom-Height-Top)>1)throw new Exception("Invalid placement");
        string sample=dock.Any(z=>z.name=="ChatGPT")?"ChatGPT":dock[dock.Count/2].name;
        for(int i=0;i<Themes.Length;i++){
            if(Preview(i).PixelWidth<120)throw new Exception("Missing wallpaper");
            using(var stream=Artwork(i)){
                var frame=BitmapFrame.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
                if(frame.PixelWidth<1400||frame.PixelWidth<frame.PixelHeight)throw new Exception("Bad wallpaper");
            }
            SetStyle(i);
            Capture(Themes[i]+".png");
            var tile=dockRoot.Children.OfType<Border>().First(z=>System.Windows.Automation.AutomationProperties.GetName(z)==sample);
            tile.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice,Environment.TickCount){RoutedEvent=Mouse.MouseEnterEvent});
            Pump();
            if(halo.Opacity<.85||hit==null||hit.name!=sample)throw new Exception("Hover failed: "+Themes[i]);
            Capture(Themes[i]+"-hover.png");
            tile.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice,Environment.TickCount){RoutedEvent=Mouse.MouseLeaveEvent});
        }
        CheckOpenApps(portable);
        if(!portable&&pinned.Count>=2){
            string first=pinned[0];Reorder(first,1);
            if(pinned[1]!=first)throw new Exception("Reorder");
            ChangePin(first);if(Enabled(first))throw new Exception("Unpin");
            ChangePin(first);if(!Enabled(first))throw new Exception("Pin");
        }
        NewMenu();TransparencyOptions();ScenesMenu();
        if((string)((MenuItem)menu.Items[0]).Header!="开启任务栏透明"||((MenuItem)menu.Items[1]).Items.Count!=3||
            ((MenuItem)menu.Items[2]).Items.Count<5||((MenuItem)menu.Items[3]).Items.Count<5)throw new Exception("Context menu");
        string detail=portable?"":Environment.NewLine+string.Join(" | ",dock.Select(x=>x.name));
        File.WriteAllText("dock-test.txt",Title+" PASS: "+dock.Count+" targets; 5 styles, 5 wallpapers, hover, menus, taskbar controls, open apps, grouping, close, transient gaps, stable focus"+detail);
    }
}
