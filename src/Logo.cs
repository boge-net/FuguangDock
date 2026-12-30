using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Runtime.InteropServices;

internal static partial class Art {
    internal static Color C(string value){return (Color)ColorConverter.ConvertFromString("#"+value);}
    internal static Brush B(string value){var b=new SolidColorBrush(C(value));b.Freeze();return b;}
    internal static LinearGradientBrush G(string top,string bottom,double angle=90){
        var b=new LinearGradientBrush(C(top),C(bottom),angle);b.Freeze();return b;
    }
    internal static void Save(BitmapSource source,Stream s){var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(source));enc.Save(s);}
    internal static BitmapSource VisibleCrop(BitmapSource b){if(b==null)return null;
        if(b.Format.BitsPerPixel!=32)return b;
        int w=b.PixelWidth,h=b.PixelHeight,x0=w,y0=h,x1=0,y1=0;
        byte[] data=new byte[h*w*4];b.CopyPixels(data,w*4,0);
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            if(data[(y*w+x)*4+3]<75)continue;
            x0=Math.Min(x,x0);y0=Math.Min(y,y0);x1=Math.Max(x,x1);y1=Math.Max(y,y1);
        }
        if(x1<=x0||y1<=y0)return b;
        var cropped=new CroppedBitmap(b,new Int32Rect(x0,y0,x1-x0+1,y1-y0+1));cropped.Freeze();return cropped;
    }
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern uint PrivateExtractIcons(string path,int index,int cx,int cy,IntPtr[] icon,uint[] ids,uint n,uint flags);
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
    internal static BitmapSource AppsFolderIcon(string link){
        object shell=null,folder=null,shortcut=null;
        try{
            shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
            folder=((dynamic)shell).NameSpace(System.IO.Path.GetDirectoryName(link));
            shortcut=((dynamic)folder).ParseName(System.IO.Path.GetFileName(link));
            string id=((dynamic)shortcut).ExtendedProperty("System.AppUserModel.ID") as string;
            if(string.IsNullOrEmpty(id))id=((dynamic)shortcut).ExtendedProperty("System.Link.TargetParsingPath") as string;
            if(string.IsNullOrEmpty(id)||!id.Contains("!")||id.IndexOfAny(new[]{'/', '\\', ':'})>=0)return null;
            return Shell(@"shell:AppsFolder\"+id)??Shell(link);
        }catch{return null;}
        finally{
            foreach(object c in new[]{shortcut,folder,shell})
                if(c!=null&&Marshal.IsComObject(c))Marshal.ReleaseComObject(c);
        }
    }
    internal static BitmapSource AppLogo(string link){
        try{
            string path=link;int id=0;
            if(link.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase)){
                dynamic ws=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                dynamic sc=ws.CreateShortcut(link);
                string il=sc.IconLocation;
                path=sc.TargetPath;
                if(il.LastIndexOf(',')>0){
                    string ip=Environment.ExpandEnvironmentVariables(il.Substring(0,il.LastIndexOf(',')).Trim('"'));
                    if(System.IO.Path.IsPathRooted(ip)&&!ip.StartsWith(@"\\")&&File.Exists(ip)){path=ip;int.TryParse(il.Substring(il.LastIndexOf(',')+1),out id);}
                }
                Marshal.ReleaseComObject(sc);Marshal.ReleaseComObject(ws);
            }
            if(string.IsNullOrEmpty(path)||path.StartsWith(@"\\")||!System.IO.Path.IsPathRooted(path)||!File.Exists(path))return null;
            IntPtr[] icon=new IntPtr[1];
            if(PrivateExtractIcons(path,id,128,128,icon,new uint[1],1,0)==1&&icon[0]!=IntPtr.Zero){
                try{var source=Imaging.CreateBitmapSourceFromHIcon(icon[0],Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());source.Freeze();return source;}
                finally{DestroyIcon(icon[0]);}
            }
        }catch{}
        return null;
    }
}
