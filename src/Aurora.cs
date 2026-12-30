using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Animation;

partial class Cape {
    bool aurora=true;
    Border halo,hotline;
    TranslateTransform glowTravel;
    static LinearGradientBrush Tint(double angle,params string[] tones){
        var stops=new GradientStopCollection();
        for(int i=0;i<tones.Length;i++)stops.Add(new GradientStop(Art.C(tones[i]),(double)i/(tones.Length-1)));
        var b=new LinearGradientBrush(stops,angle);b.Freeze();return b;
    }
    static RadialGradientBrush Mist(string center,string middle,string edge){
        var b=new RadialGradientBrush(new GradientStopCollection{
            new GradientStop(Art.C(center),0), new GradientStop(Art.C(middle),.48),new GradientStop(Art.C(edge),1)});
        b.Freeze();return b;
    }
    static void Shimmer(Canvas scene,double x,double y,double w,double h,Brush b){
        var r=Put(scene,Box(w,h,0),x,y);r.IsHitTestVisible=false;r.Background=b;
    }
    void LightBar(double start,double y,double wide,double h,double icon){
        double r=h*.338;
        if(aurora){
            var aura=Put(dockRoot,Box(wide-10,h-8,r),start+5,y+4);
            aura.IsHitTestVisible=false;aura.Background=Tint(0,"9B22BFB7","632674D2","794A74F2","906953CD","956E43C7");
            aura.Effect=new BlurEffect{Radius=23};
        }
        var panel=Put(dockRoot,Box(wide,h,r,"E5132341","91D6E0FF"),start,y);
        panel.Background=Tint(90,"B341567B","D21B2E4E","D70D203D","DE0B162B");
        panel.Effect=Shadow(15,3,.53);
        var layer=Put(dockRoot,new Canvas{Width=wide,Height=h,IsHitTestVisible=false},start,y);
        layer.Clip=new RectangleGeometry(new Rect(0,0,wide,h),r,r);
        if(aurora){
            Shimmer(layer,-wide*.21,-h*1.7,wide*.84,h*3.65,Mist("6632DCD0","3510B6C2","0017BAD2"));
            Shimmer(layer,wide*.12,h*.32,wide*.9,h*1.75,Mist("33366FE5","1D4753D9","003948E9"));
            Shimmer(layer,wide*.64,-h*1.36,wide*.64,h*3.25,Mist("625F51C7","4B7552BC","007E42CC"));
        }
        Shimmer(layer,0,0,wide,5,Tint(90,"39FFFFFF","00FFFFFF"));
        var rim=Put(dockRoot,Box(wide,h,r,"00FFFFFF","95B7CEEE"),start,y);
        rim.IsHitTestVisible=false;
        rim.BorderBrush=aurora?Tint(8,"FF67DDEE","AC75F3ED","F099FFF5","876BB7FE","9E8AA3FF","A8A092FC","DDD499FF","D8F6AFF9"):Tint(60,"B3DCECFB","77678AA8","B3A3CCF2");
        rim.BorderThickness=new Thickness(1.18);
        var bevel=Put(dockRoot,Box(wide-3,h-3,r-1.5,"00000000","1DFFFFFF"),start+1.5,y+1.5);
        bevel.IsHitTestVisible=false;bevel.BorderBrush=Tint(90,"4EFFFFFF","04FFFFFF","06FFFFFF","28BBCBFF");
        if(aurora){
            Shimmer(layer,wide*.02,0,wide*.39,1.65,Tint(0,"0014AFCF","8B00F9E2","F8D3FFFC","4D5BC8F9","0071CEEF"));
            Shimmer(layer,wide*.57,h-1.7,wide*.38,1.65,Tint(0,"006DBFFF","5E907DFF","EBC3ADFF","6FC486FF","005880EE"));
        }
        glowTravel=new TranslateTransform(W/2,0);
        halo=Put(dockRoot,Box(icon*3.35,h*1.62,0),-icon*1.675,y-h*.49);
        halo.IsHitTestVisible=false;halo.Opacity=0;halo.RenderTransform=glowTravel;
        hotline=Put(dockRoot,Box(icon*.48,2.8,1.4),-icon*.24,y+h-7.4);
        hotline.IsHitTestVisible=false;hotline.Opacity=0;hotline.RenderTransform=glowTravel;
        hotline.Background=Tint(0,"0062F6FF","DA8DE8FF","FFFFFFFF","DAAAE8FF","0066F5FF");
        hotline.Effect=new DropShadowEffect{Color=Art.C("50F6FF"),BlurRadius=10,ShadowDepth=0,Opacity=1};
    }
    void Illuminate(double x){
        if(!aurora)return;
        if(x>=0){
            var k=x/W;
            halo.Background=style==1?Mist("C3FFFFFF","6086E9FF","001BF8EF"):
                style==2?Mist("C5FFF8D7","71FFB979","00FF8552"):
                style==3?Mist("5561DDB8","2262C1A3","005AB495"):
                style==4?Mist("D3FDD4FD","76855AFF","006347FF"):
                k<.33?Mist("B559FFEE","5A12E9DF","001BF8EF"):
                k<.67?Mist("BDB0DEFF","642788FF","002EAEFF"):Mist("BFBEB3FF","6E9D55FF","009455FF");
            if(halo.Opacity<.02){glowTravel.BeginAnimation(TranslateTransform.XProperty,null);glowTravel.X=x;}
            else Animate(glowTravel,TranslateTransform.XProperty,x);
        }
        var fade=new DoubleAnimation(x<0?0:1,TimeSpan.FromMilliseconds(x<0?245:135)){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}};
        halo.BeginAnimation(OpacityProperty,fade);
        hotline.BeginAnimation(OpacityProperty,fade);
    }
}
