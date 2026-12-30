using Path=System.IO.Path;
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Effects;
using System.Windows.Media.Animation;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Shapes;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Net.NetworkInformation;
using Forms=System.Windows.Forms;
using ShapePath=System.Windows.Shapes.Path;

partial class Cape {
    const string ink="192132";
    static T Put<T>(Canvas c,T e,double x=0,double y=0) where T:FrameworkElement{
        Canvas.SetLeft(e,x);Canvas.SetTop(e,y);c.Children.Add(e);return e;
    }
    static DropShadowEffect Shadow(double blur=18,double depth=4,double alpha=.21){
        return new DropShadowEffect{Color=Art.C("0D1937"),BlurRadius=blur,Direction=270,ShadowDepth=depth,Opacity=alpha};
    }
    static Border Box(double w,double h,double r,string bg="00FFFFFF",string stroke=null){
        var b=new Border{Width=w,Height=h,CornerRadius=new CornerRadius(r),Background=Art.B(bg)};
        if(stroke!=null){b.BorderBrush=Art.B(stroke);b.BorderThickness=new Thickness(1);}return b;
    }
    static TextBlock Txt(string s,double size=14,string color=ink,bool bold=false){
        var t=new TextBlock{Text=s,Foreground=Art.B(color),FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
        FontFamily=new FontFamily("Segoe UI, Microsoft YaHei UI"),VerticalAlignment=VerticalAlignment.Center,
        TextTrimming=TextTrimming.CharacterEllipsis,TextWrapping=TextWrapping.NoWrap};
        return t;
    }
    static Image Pic(BitmapSource bmp,double w,double h){
        var i=new Image{Width=w,Height=h,Source=bmp,Stretch=Stretch.Uniform};
        RenderOptions.SetBitmapScalingMode(i,BitmapScalingMode.HighQuality);return i;
    }
    void BuildDock(){
        lamps.Clear(); hit=null;
        root.Children.Clear(); dockRoot=new Canvas{Width=W,Height=158};
        Put(root,dockRoot);
        double size=Math.Min(iconSize,(W-116)/(dock.Count*1.195)),slot=size*1.195,extra=tempCount>0?38:19,wide=slot*dock.Count+extra+21;
        double start=(W-wide)/2,barHeight=size+24,y=dockRoot.Height-barHeight-12;
        StylishBar(start,y,wide,barHeight,size,slot);
        var divider=Put(dockRoot,Box(1.35,barHeight-24,1),start+10.5+slot*(dock.Count-lastGroup)+extra-9.5,y+12);
        divider.Background=Tint(90,"0064A5F6","968BDFFF","BDCEE8FF","88C7A6FF","008E9FE3");
        if(tempCount>0){
            var split=Put(dockRoot,Box(1.35,barHeight-24,1),start+10.5+slot*(dock.Count-lastGroup-tempCount)+9.5,y+12);
            split.Background=divider.Background;
        }
        var fly=Box(90,30,10,"F415223F","7AC7E6FF");fly.IsHitTestVisible=false;fly.Effect=Shadow(9,2,.48);fly.Visibility=Visibility.Hidden;
        var labels=Txt("",13.4,"FFFFFF",true);labels.HorizontalAlignment=HorizontalAlignment.Center;fly.Child=labels;
        List<ScaleTransform> zooms=new List<ScaleTransform>();List<TranslateTransform> shifts=new List<TranslateTransform>();
        List<Border> hits=new List<Border>();
        var tilts=new List<RotateTransform>();
        Action<int> hover=index=>{
            Illuminate(index<0?-1:start+10.5+slot*(index+.5)+ExtraAt(index));
            for(int k=0;k<zooms.Count;k++){
                int gap=Math.Abs(k-index);
                Motion(zooms[k],shifts[k],tilts[k],size,index,k-index);
                Panel.SetZIndex(hits[k],gap==0?2:1);
            }
        };
        for(int i=0;i<dock.Count;i++){
            int index=i;var item=dock[i];double left=start+10.5+slot*i+ExtraAt(i);
            var tile=Put(dockRoot,Box(slot,barHeight,0),left,y);hits.Add(tile);
            AddLamp(item,left+slot/2,y+barHeight-(style==4?8.5:6.5),size);
            var art=Pic(item.image,size*.91,size*.91);art.Margin=new Thickness(0,0,0,1);art.Effect=Shadow(6,2,.55);
            art.IsHitTestVisible=false;
            tile.MouseRightButtonUp+=(s,e)=>{hit=item;};
            var sc=new ScaleTransform(1,1);var tr=new TranslateTransform();zooms.Add(sc);shifts.Add(tr);
            var rot=new RotateTransform();tilts.Add(rot);
            var group=new TransformGroup();group.Children.Add(sc);group.Children.Add(rot);group.Children.Add(tr);art.RenderTransform=group;art.RenderTransformOrigin=new Point(.5,1);tile.Child=art;
            tile.Cursor=Cursors.Hand;System.Windows.Automation.AutomationProperties.SetName(tile,item.name);
            tile.MouseEnter+=delegate{
                hit=item;hover(index);labels.Text=item.name+(item.live!=null&&item.live.windows.Count>1?"  ·  "+item.live.windows.Count+" 个窗口":"");
                fly.Width=Math.Max(62,Math.Min(260,24+labels.Text.Length*12));
                Canvas.SetLeft(fly,Math.Min(W-fly.Width-6,Math.Max(6,left+slot/2-fly.Width/2)));
                Canvas.SetTop(fly,Math.Max(2,y-(magnify?size*.45:0)-30));fly.Visibility=Visibility.Visible;
            };
            tile.MouseLeave+=delegate{hit=null;hover(-1);fly.Visibility=Visibility.Hidden;};
            tile.MouseLeftButtonDown+=(s,e)=>{e.Handled=true;if(e.ClickCount==1){
                double from=tr.Y;
                tr.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(from,from-7,TimeSpan.FromMilliseconds(105)){AutoReverse=true});
                if(item.live!=null)ActivateLive(item.live);else Open(item);
            }};
        }
        Put(dockRoot,fly);Panel.SetZIndex(fly,5);
    }
    static void Animate(Animatable a,DependencyProperty prop,double value){
        a.BeginAnimation(prop,new DoubleAnimation(value,TimeSpan.FromMilliseconds(140)){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}});
    }
}
