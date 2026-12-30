using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

// Windows' folder picker supports an address bar and creating a new folder.
internal static class FolderPicker {
    [ComImport, Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7")]
    class FileOpenDialog {}
    [ComImport, Guid("42F85136-DB7E-439C-85F1-E4075D135FC8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFileDialog {
        [PreserveSig] int Show(IntPtr owner);
        void SetFileTypes(uint count,IntPtr types);
        void SetFileTypeIndex(uint index);
        void GetFileTypeIndex(out uint index);
        void Advise(IntPtr sink,out uint cookie);
        void Unadvise(uint cookie);
        void SetOptions(uint options);
        void GetOptions(out uint options);
        void SetDefaultFolder(IShellItem item);
        void SetFolder(IShellItem item);
        void GetFolder(out IShellItem item);
        void GetCurrentSelection(out IShellItem item);
        void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string name);
        void GetFileName(out IntPtr name);
        void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
        void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string text);
        void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string text);
        void GetResult(out IShellItem item);
    }
    [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItem {
        void BindToHandler(IntPtr context,ref Guid handler,ref Guid iid,out IntPtr result);
        void GetParent(out IShellItem parent);
        void GetDisplayName(uint format,[MarshalAs(UnmanagedType.LPWStr)] out string path);
    }
    [DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int SHCreateItemFromParsingName(string path,IntPtr context,ref Guid iid,out IShellItem item);
    internal static string Choose(Window owner,string current){
        var dialog=(IFileDialog)new FileOpenDialog();
        IShellItem initial=null,result=null;
        try{
            const uint folders=0x20,fileSystem=0x40,noChangeDir=8,pathMustExist=0x800,dontAddToRecent=0x2000000;
            uint options;dialog.GetOptions(out options);
            dialog.SetOptions(options|folders|fileSystem|noChangeDir|pathMustExist|dontAddToRecent);
            dialog.SetTitle("选择浮光坞的安装文件夹");
            dialog.SetOkButtonLabel("选择文件夹");
            Guid iid=typeof(IShellItem).GUID;
            try{
                string path=InstallPaths.Normalize(current);
                while(!string.IsNullOrEmpty(path)&&!Directory.Exists(path))path=Path.GetDirectoryName(path);
                if(path!=null&&SHCreateItemFromParsingName(path,IntPtr.Zero,ref iid,out initial)==0)
                    dialog.SetFolder(initial);
            }catch(InvalidDataException){}
            int status=dialog.Show(new WindowInteropHelper(owner).Handle);
            if(status==unchecked((int)0x800704C7))return null;
            Marshal.ThrowExceptionForHR(status);
            dialog.GetResult(out result);
            string selected;result.GetDisplayName(0x80058000,out selected); // SIGDN_FILESYSPATH
            return selected;
        }finally{
            if(initial!=null)Marshal.ReleaseComObject(initial);
            if(result!=null)Marshal.ReleaseComObject(result);
            Marshal.ReleaseComObject(dialog);
        }
    }
}
