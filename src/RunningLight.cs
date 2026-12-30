using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

// Each lamp owns its transforms. Only a change of state starts a finite animation.
partial class Cape {
    readonly Dictionary<Entry,Lamp> lamps=new Dictionary<Entry,Lamp>();
    sealed class Lamp {
        static readonly string[] accent={"4CF4FF","1696FF","FF714A","6CF3B5","B586FF"};
        static readonly string[] tail={"9890FF","294EE5","D94077","15CAB3","FF8CDF"};
        static readonly string[] core={"E4FEFF","ECFFFF","FFFFD8","DEFFE9","FFF2FF"};
        readonly Canvas panel,beam;
        readonly Border aura,spark;
        readonly ScaleTransform expand=new ScaleTransform(1,1);
        readonly TranslateTransform sweep=new TranslateTransform();
        readonly bool glow;
        readonly double length;
        int state=-1;
        internal int State{get{return state;}}
        internal Lamp(Canvas dock,double x,double y,double size,int theme,bool fx){
            glow=fx;
            length=Math.Max(10,Math.Min(size*.70,49));
            string a=accent[theme],b=tail[theme],c=core[theme];
            panel=Put(dock,new Canvas{Width=length,Height=6,IsHitTestVisible=false},x-length/2,y-3);
            Panel.SetZIndex(panel,4);
            panel.RenderTransformOrigin=new Point(.5,.5);panel.RenderTransform=expand;
            aura=Put(panel,Box(length*1.76,22,0),-length*.38,-10);
            aura.Background=Mist("BC"+a,"52"+a,"00"+a);
            var casing=Put(panel,Box(length+1.8,6,3,"AC08162C"),-.9,.1);
            casing.BorderThickness=new Thickness(.6);casing.BorderBrush=Art.B("6232436B");
            beam=Put(panel,new Canvas{Width=length,Height=4},0,1);
            beam.Clip=new RectangleGeometry(new Rect(0,0,length,4),2,2);
            Put(beam,Box(length,4,2)).Background=Tint(0,a,a,c,b,b);
            Put(beam,Box(length,.95,.45),0,.25).Background=Tint(0,"40FFFFFF","E4FFFFFF","50FFFFFF");
            spark=Put(beam,Box(length*.58,4,2));
            spark.Background=Tint(0,"00FFFFFF","A0FFFFFF","FFFFFFFF","A0FFFFFF","00FFFFFF");
            spark.RenderTransform=sweep;
            if(fx)casing.Effect=new DropShadowEffect{BlurRadius=7,Color=Art.C(a),ShadowDepth=0,Opacity=.85};
        }
        internal void Display(LiveApp app,bool initial){
            int next=app==null?0:app.active?3:app.asleep?1:2;
            if(next==state)return;
            int previous=state;state=next;
            double scale=next==3?1:next==2?.72:next==1?.54:.18;
            double alpha=next==0?0:next==1?.68:next==2?.94:1;
            aura.Opacity=!glow?0:next==3?1:next==2?.62:.28;
            spark.Opacity=0;
            if(initial||!glow){
                expand.ScaleX=scale;panel.Opacity=alpha;
            }else{
                Animate(expand,ScaleTransform.ScaleXProperty,scale);
                panel.BeginAnimation(OpacityProperty,new DoubleAnimation(alpha,TimeSpan.FromMilliseconds(160)));
                if(next==3||previous==0&&next>0){
                    spark.Opacity=1;
                    sweep.BeginAnimation(TranslateTransform.XProperty,new DoubleAnimation(
                        -length*.65,length*1.1,TimeSpan.FromMilliseconds(540)){
                        EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseInOut}});
                }
            }
        }
    }
    void AddLamp(Entry entry,double x,double y,double size){
        if(entry.key!="temporary"&&entry.key!="program"&&entry.key!="settings"&&entry.key!="explorer")return;
        var lamp=new Lamp(dockRoot,x,y,size,style,aurora);
        lamp.Display(entry.live,true);lamps.Add(entry,lamp);
    }
    void RefreshLamps(){
        foreach(var pair in lamps)pair.Value.Display(pair.Key.live,false);
    }
}
