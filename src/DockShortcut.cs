using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

// WScript.Shell can lose characters outside the current Windows code page.
// Use the same Unicode shell-link API for the installer and login shortcut.
internal static class DockShortcut {
    [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
    class ShellLink {}
    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellLinkW {
        void GetPath([Out,MarshalAs(UnmanagedType.LPWStr)] StringBuilder path,int length,IntPtr data,uint flags);
        void GetIDList(out IntPtr list);
        void SetIDList(IntPtr list);
        void GetDescription(IntPtr value,int length);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string value);
        void GetWorkingDirectory(IntPtr value,int length);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string value);
        void GetArguments(IntPtr value,int length);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string value);
        void GetHotkey(out short value);
        void SetHotkey(short value);
        void GetShowCmd(out int value);
        void SetShowCmd(int value);
        void GetIconLocation(IntPtr path,int length,out int index);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string path,int index);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string path,uint reserved);
        void Resolve(IntPtr hwnd,uint flags);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string path);
    }
    static string Read(IShellLinkW link){
        var text=new StringBuilder(260);
        link.GetPath(text,text.Capacity,IntPtr.Zero,0);
        return text.Length==0?null:Path.GetFullPath(text.ToString());
    }
    internal static string Target(string file){
        var link=(IShellLinkW)new ShellLink();
        try{
            ((IPersistFile)link).Load(file,0);
            return Read(link);
        }finally{Marshal.ReleaseComObject(link);}
    }
    internal static bool Save(string file,string previous,string target){
        var link=(IShellLinkW)new ShellLink();
        try{
            var storage=(IPersistFile)link;
            if(previous!=null){
                if(!File.Exists(file))return false;
                storage.Load(file,0);
                if(!InstallPaths.Same(Read(link),previous))return false;
            }else{
                if(File.Exists(file))return false;
                link.SetDescription("浮光坞");
            }
            link.SetPath(target);
            link.SetWorkingDirectory(Path.GetDirectoryName(target));
            link.SetIconLocation(target,0);
            storage.Save(file,true);
            return true;
        }finally{Marshal.ReleaseComObject(link);}
    }
}
