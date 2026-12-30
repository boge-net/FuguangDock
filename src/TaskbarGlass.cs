using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;
using System.IO;

internal sealed class TaskbarGlass : IDisposable {
    const int ExStyle=-20,Layered=0x00080000;
    const uint Alpha=0x02;
    [StructLayout(LayoutKind.Sequential)]struct BarRect{public int Left,Top,Right,Bottom;}
    [StructLayout(LayoutKind.Sequential)]struct Mouse {public int X,Y;}
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string cls,string title);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
    [DllImport("user32.dll",SetLastError=true)]static extern int GetWindowLong(IntPtr h,int n);
    [DllImport("user32.dll",SetLastError=true)]static extern int SetWindowLong(IntPtr h,int n,int value);
    [DllImport("user32.dll",SetLastError=true)]static extern bool GetLayeredWindowAttributes(IntPtr h,out uint color,out byte opacity,out uint flags);
    [DllImport("user32.dll",SetLastError=true)]static extern bool SetLayeredWindowAttributes(IntPtr h,uint color,byte opacity,uint flags);
    [DllImport("user32.dll")]static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")]static extern bool GetCursorPos(out Mouse m);
    [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out BarRect r);
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr w,out uint pid);
    [DllImport("user32.dll")]static extern bool RedrawWindow(IntPtr h,IntPtr update,IntPtr region,uint flags);
    class Bar {
        internal IntPtr h;
        internal uint pid;
        internal bool originalLayer;
        uint key,flags;
        byte originalOpacity=255;
        internal byte applied;
        internal bool Owns(){
            uint id;return IsWindow(h)&&GetWindowThreadProcessId(h,out id)!=0&&pid==id;
        }
        internal bool Attach(IntPtr window){
            h=window;
            if(GetWindowThreadProcessId(h,out pid)==0)return false;
            int style=GetWindowLong(h,ExStyle);
            if(style==0)return false;
            originalLayer=(style&Layered)!=0;
            if(originalLayer){
                if(!GetLayeredWindowAttributes(h,out key,out originalOpacity,out flags)||flags==0)return false;
                if((flags&Alpha)==0)originalOpacity=255;
            }else{
                SetWindowLong(h,ExStyle,style|Layered);
                if((GetWindowLong(h,ExStyle)&Layered)==0)return false;
            }
            return true;
        }
        internal bool Adjust(int percent,bool pointer){
            if(!Owns())return false;
            byte value=pointer?originalOpacity:(byte)Math.Max(1,Math.Round(originalOpacity*(100-percent)/100.0));
            uint nowKey,nowFlags;byte now;
            if(applied==value&&GetLayeredWindowAttributes(h,out nowKey,out now,out nowFlags)&&now==value&&(nowFlags&Alpha)!=0)return true;
            if(!SetLayeredWindowAttributes(h,key,value,flags|Alpha))return false;
            applied=value;
            return GetLayeredWindowAttributes(h,out nowKey,out now,out nowFlags)&&now==value;
        }
        internal bool Pointer(){
            Mouse m;BarRect r;
            return GetCursorPos(out m)&&GetWindowRect(h,out r)&&m.X>=r.Left&&m.X<r.Right&&m.Y>=r.Top&&m.Y<r.Bottom;
        }
        internal void Reset(){
            if(!Owns())return;
            if(originalLayer)SetLayeredWindowAttributes(h,key,originalOpacity,flags);
            else{
                SetLayeredWindowAttributes(h,0,255,Alpha);
                int style=GetWindowLong(h,ExStyle);
                if((style&Layered)!=0)SetWindowLong(h,ExStyle,style&~Layered);
            }
            RedrawWindow(h,IntPtr.Zero,IntPtr.Zero,0x0085);
        }
    }
    readonly List<Bar> bars=new List<Bar>();
    int nextRefresh=0;
    internal int Strength=35;
    internal bool Enabled {get;private set;}
    internal bool Enable(){
        if(Enabled)return true;
        Enabled=true;
        if(!Refresh()){Dispose();return false;}
        return true;
    }
    void Adopt(IntPtr h){
        if(h==IntPtr.Zero||bars.Exists(b=>b.h==h))return;
        var bar=new Bar();
        if(!bar.Attach(h))return;
        if(!bar.Adjust(Strength,bar.Pointer())){bar.Reset();return;}
        bars.Add(bar);
    }
    bool Refresh(){
        if(!Enabled)return false;
        bars.RemoveAll(b=>!b.Owns());
        var main=FindWindow("Shell_TrayWnd",null);
        Adopt(main);
        var h=IntPtr.Zero;
        while((h=FindWindowEx(IntPtr.Zero,h,"Shell_SecondaryTrayWnd",null))!=IntPtr.Zero)Adopt(h);
        return bars.Exists(b=>b.h==main);
    }
    internal void Update(){
        if(!Enabled)return;
        if(nextRefresh--<=0){nextRefresh=13;Refresh();}
        foreach(var bar in bars)bar.Adjust(Strength,bar.Pointer());
    }
    public void Dispose(){
        Enabled=false;
        foreach(var bar in bars)bar.Reset();
        bars.Clear();
    }
}
