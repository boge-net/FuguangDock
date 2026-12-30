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
    void Proof(bool portable){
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
        File.WriteAllText("dock-test.txt",Title+" PASS: "+dock.Count+" targets; 5 styles, 5 wallpapers, hover, menus, taskbar controls"+detail);
    }
}
