using System;
using System.IO;
using System.Text;
using System.Reflection;
using System.Runtime.InteropServices;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

partial class Cape {
    // The stable IDs are also the manifest resource filenames.
    static readonly string[] Themes={"Polar","Dusk","CloudSea","Jade","Orbit"};
    static readonly string[] Styles={"极光流彩","海盐玻璃","云朵弹跳","竹影清风","星环引力"};
    static readonly string[] Motions={"青紫渐变，光晕跟随指针","半透浅色，相邻图标波浪起伏","暖色柔光，悬停时弹起回落","墨绿色细边，竹青光标滑行","分离式星舱，图标倾斜展开"};
    static readonly string[] Landscapes={"极光夜航","海岬薄暮","云海初晴","竹影听雨","星环漫游"};
    static readonly string[] Hues={"55DFEB","7AB4E5","FFAF72","78E6BE","D69CFF"};
    int style=0;
    bool pairStyles=true;
    readonly string visualsFile=Path.Combine(Folder(Environment.SpecialFolder.LocalApplicationData),"CapeDusk","visuals.ini");
    readonly string originalWallpaperFile=Path.Combine(Folder(Environment.SpecialFolder.LocalApplicationData),"CapeDusk","previous-wallpaper.txt");
    readonly BitmapSource[] previews=new BitmapSource[5];
    [DllImport("user32.dll",EntryPoint="SystemParametersInfoW",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern bool ReadBackground(uint action,uint length,StringBuilder value,uint flags);
    [DllImport("user32.dll",EntryPoint="SystemParametersInfoW",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern bool WriteBackground(uint action,uint length,string value,uint flags);
    internal static string Wallpaper(){
        var buffer=new StringBuilder(32768);
        return ReadBackground(115,(uint)buffer.Capacity,buffer,0)?buffer.ToString():"";
    }
    static Stream Artwork(int index) {
        var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Wallpapers."+Themes[index]+".png");
        if(stream==null)throw new FileNotFoundException("未找到内置壁纸。");
        return stream;
    }
    BitmapSource Preview(int index){
        if(previews[index]!=null)return previews[index];
        using(var stream=Artwork(index)){
            var bitmap=new BitmapImage();
            bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;bitmap.DecodePixelWidth=196;
            bitmap.StreamSource=stream;bitmap.EndInit();bitmap.Freeze();
            return previews[index]=bitmap;
        }
    }
    internal static string ExtractWall(int index,string parent){
        Directory.CreateDirectory(parent);
        var dest=Path.Combine(parent,Themes[index]+".png");
        using(var stream=Artwork(index)){
            if(File.Exists(dest)&&new FileInfo(dest).Length==stream.Length)return dest;
            if(File.Exists(dest))dest=Path.Combine(parent,Themes[index]+"-"+Guid.NewGuid().ToString("N")+".png");
            using(var f=new FileStream(dest,FileMode.CreateNew,FileAccess.Write))stream.CopyTo(f);
        }
        return dest;
    }
    void LoadScenes(){
        if(test)return;
        try{
            if(File.Exists(visualsFile)){
                string[] s=File.ReadAllLines(visualsFile);
                if(s.Length>=2){
                    style=Math.Max(0,Array.IndexOf(Themes,s[0]));
                    pairStyles=s[1]!="False";
                }
            }
        }catch{}
    }
    void SetStyle(int index){
        style=index;
        if(!test){
            try{
                Directory.CreateDirectory(Path.GetDirectoryName(visualsFile));
                File.WriteAllLines(visualsFile,new[]{Themes[style],pairStyles.ToString()});
            }catch{MessageBox.Show("效果已切换，偏好未能保存。",title);}
        }
        Fit();
    }
    internal static void ApplyFile(string file){
        if(!File.Exists(file))throw new FileNotFoundException("原图片已移动或不存在。");
        if(!WriteBackground(20,0,file,3))throw new Win32Exception(Marshal.GetLastWin32Error());
    }
    void PickWall(int index){
        try{
            var dir=Path.Combine(Path.GetDirectoryName(visualsFile),"Wallpapers","2.2");
            string dest=ExtractWall(index,dir),before=Wallpaper();
            if(File.Exists(before)&&!before.StartsWith(dir+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                File.WriteAllText(originalWallpaperFile,before);
            ApplyFile(dest);
            if(pairStyles)SetStyle(index);
        }catch(Exception e){MessageBox.Show("壁纸切换失败。\n"+e.Message,title);}
    }
    void RestoreWall(){
        try{ApplyFile(File.ReadAllText(originalWallpaperFile));}
        catch(Exception ex){MessageBox.Show(ex.Message,title);}
    }
    MenuItem Group(string name){
        var group=new MenuItem{Header=name,Padding=new Thickness(9,6,14,6)};
        menu.Items.Add(group);return group;
    }
    static MenuItem Inside(MenuItem group,object header,Action action,bool selected=false){
        var mi=new MenuItem{Header=header,IsChecked=selected,Padding=new Thickness(7,5,12,5)};
        mi.Click+=delegate{action();};group.Items.Add(mi);return mi;
    }
    void ScenesMenu(){
        var effects=Group("程序坞效果");
        var wallpapers=Group("切换壁纸");
        string current=Wallpaper();
        for(int i=0;i<5;i++){
            int index=i;
            var labels=new StackPanel();
            labels.Children.Add(Txt(Styles[i],14,ink,true));
            labels.Children.Add(Txt(Motions[i],12.2,"50647B"));
            var choice=Inside(effects,labels,()=>SetStyle(index),style==i);
            if(style!=i)choice.Icon=Box(13,13,6.5,Hues[i]);
            var line=new StackPanel{Orientation=Orientation.Horizontal};
            var thumb=Box(80,45,6);thumb.Margin=new Thickness(0,2,12,2);
            thumb.Background=new ImageBrush(Preview(i)){Stretch=Stretch.UniformToFill};
            line.Children.Add(thumb);
            var names=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            names.Children.Add(Txt(Landscapes[i],14,ink,true));
            names.Children.Add(Txt(Styles[i],12.2,"50647B"));line.Children.Add(names);
            bool active=string.Equals(Path.GetFileNameWithoutExtension(current),Themes[i],StringComparison.OrdinalIgnoreCase)||
                (i==0&&current.EndsWith(@"\PolarTide.png",StringComparison.OrdinalIgnoreCase));
            Inside(wallpapers,line,()=>PickWall(index),active);
        }
        effects.Items.Add(new Separator());
        Inside(effects,"悬停放大",()=>{magnify=!magnify;Save();},magnify);
        Inside(effects,"光效与高亮",()=>{aurora=!aurora;Save();},aurora);
        wallpapers.Items.Add(new Separator());
        Inside(wallpapers,"切换壁纸时搭配对应效果",()=>{pairStyles=!pairStyles;SetStyle(style);},pairStyles);
        if(File.Exists(originalWallpaperFile)) Inside(wallpapers,"还原上次使用的外部壁纸",RestoreWall);
        Inside(wallpapers,"Windows 背景设置",()=>Run("ms-settings:personalization-background"));
    }
    void StylishBar(double x,double y,double w,double h,double size,double slot){
        if(style==0){LightBar(x,y,w,h,size);return;}
        bool sea=style==1,day=style==2,leaf=style==3;
        double r=h*(day?.49:leaf?.17:.30);
        var plate=Put(dockRoot,Box(w,h,r,"00000000","A0FFFFFF"),x,y);
        if(sea){
            plate.Background=Tint(90,"C2F6FFFF","8598BFF3","87DFEAFF");
            plate.BorderBrush=Tint(60,"FAFFFFFF","57CCE8FF","DCFFFFFF");
        }else if(day){
            plate.Background=Tint(90,"D8FFF2DB","D3FFD2C4","CBC4B6E5");
            plate.BorderBrush=Tint(98,"F6FFFBEC","70FFEFD4","E7C5ABEE");
        }else if(leaf){
            plate.Background=Tint(80,"E61D382F","DF0C2828","EA0C2627");
            plate.BorderBrush=Tint(55,"CF88D9BC","5881CEB3","748ADBBA");
        }else{
            plate.BorderThickness=new Thickness(0);
            for(int i=0;i<dock.Count;i++){
                double cx=x+10.5+slot*(i+.5)+(i>=dock.Count-lastGroup?19:0);
                var pod=Put(dockRoot,Box(size*1.105,size*1.105,size*.44,"AD2E274F","90CE97FF"),cx-size*.5525,y+h/2-size*.5525);
                pod.Background=Tint(70,"DA51396D","EC191433","E7281E4B");
                pod.BorderBrush=Tint(65,"EACF9DFF","728F92F8","DFF392C8");
                pod.Effect=Shadow(9,3,.47);pod.IsHitTestVisible=false;
            }
        }
        if(style!=4)plate.Effect=Shadow(17,4,.40);
        glowTravel=new TranslateTransform(W/2,0);
        halo=Put(dockRoot,Box(size*2.8,h*1.5,0),-size*1.4,y-h*.41);
        halo.IsHitTestVisible=false;halo.Opacity=0;halo.RenderTransform=glowTravel;
        double indicator=leaf?size*.72:size*.38;
        hotline=Put(dockRoot,Box(indicator,leaf?3:2.4,1.5),-indicator/2,y+h-6);
        hotline.IsHitTestVisible=false;hotline.Opacity=0;hotline.RenderTransform=glowTravel;
        hotline.Background=Art.B(leaf?"A2FFDA":day?"FFF8DF":"EBF3FF");
        hotline.Effect=new DropShadowEffect{Color=Art.C(Hues[style]),BlurRadius=9,ShadowDepth=0,Opacity=1};
    }
    void Motion(ScaleTransform sc,TranslateTransform tr,RotateTransform tilt,double size,int at,int delta){
        int gap=Math.Abs(delta);
        bool on=magnify&&at>=0;
        double influence=!on?0:gap==0?1:gap==1?.38:0;
        double rise=.11,amount=.34;
        if(style==1){influence=on?Math.Exp(-.51*gap*gap):0;rise=.18;amount=.29;}
        if(style==2){rise=.19;amount=.26;}
        if(style==3){rise=.08;amount=.12;influence=on&&gap==0?1:0;}
        if(style==4){rise=.14;amount=.31;}
        double slide=!on||gap==0?0:Math.Sign(delta)*size*(gap==1?.213:gap==2?.105:.025)*(style==3?.25:1);
        Animate(sc,ScaleTransform.ScaleXProperty,1+amount*influence);
        Animate(sc,ScaleTransform.ScaleYProperty,1+amount*influence);
        Animate(tr,TranslateTransform.XProperty,slide);
        Animate(tilt,RotateTransform.AngleProperty,style==4&&on?(gap==1?Math.Sign(delta)*8:gap==0?-4:0):0);
        if(style==2&&on&&gap==0){
            tr.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(-size*rise,TimeSpan.FromMilliseconds(370)){
                EasingFunction=new BackEase{Amplitude=2.5,EasingMode=EasingMode.EaseOut}});
        }else Animate(tr,TranslateTransform.YProperty,-size*rise*influence);
    }
}
