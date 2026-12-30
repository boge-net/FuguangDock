using System;
using System.Runtime.InteropServices;
using Microsoft.Win32;

static class Icons {
    [ComImport,Guid("85CB6900-4D95-11CF-960C-0080C7F4EE85"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
    interface IShellWindows {
        void Count_(); void Item_(); void NewEnum_();void Register_();void RegisterPending_();void Revoke_();void OnNavigate_();void OnActivated_();
        [PreserveSig] int FindWindowSW(ref object loc,ref object root,int cls,out int hwnd,int flags,[MarshalAs(UnmanagedType.IDispatch)] out object dispatch);
    }
    [ComImport,Guid("6D5140C1-7436-11CE-8034-00AA006009FA"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellServices {
        [PreserveSig] int QueryService(ref Guid service,ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out IShellBrowser browser);
    }
    [ComImport,Guid("000214E2-0000-0000-C000-000000000046"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellBrowser {
        void GetWindow_();void ContextSensitiveHelp_();void InsertMenusSB_();void SetMenuSB_();void RemoveMenusSB_();void SetStatusTextSB_();void EnableModelessSB_();void TranslateAcceleratorSB_();void BrowseObject_();void GetViewStateStream_();void GetControlWindow_();void SendControlMsg_();
        [PreserveSig] int QueryActiveShellView([MarshalAs(UnmanagedType.IUnknown)]out object view);
    }
    [ComImport,Guid("1AF3A467-214F-4298-908E-06B03E0B39F9"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFolderView2 {
        void GetCurrentViewMode_();void SetCurrentViewMode_();void GetFolder_();void Item_();void ItemCount_();void Items_();void GetSelectionMarkedItem_();void GetFocusedItem_();void GetItemPosition_();void GetSpacing_();void GetDefaultSpacing_();void GetAutoArrange_();void SelectItem_();void SelectAndPositionItems_();
        void SetGroupBy_();void GetGroupBy_();void SetViewProperty_();void GetViewProperty_();void SetTileViewProperties_();void SetExtendedTileViewProperties_();void SetText_();
        [PreserveSig] int SetCurrentFolderFlags(uint mask,uint flags);
        [PreserveSig] int GetCurrentFolderFlags(out uint flags);
    }
    static IFolderView2 Desktop(){
        Guid service=new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837"),guid=typeof(IShellBrowser).GUID;
        var collection=(IShellWindows)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39")));
        object loc=0,root=null,window,view;int hwnd;
        int hr=collection.FindWindowSW(ref loc,ref root,8,out hwnd,1,out window);
        if(hr!=0||window==null)throw new Exception("未找到 Windows 桌面。");
        IShellBrowser browser;
        Marshal.ThrowExceptionForHR(((IShellServices)window).QueryService(ref service,ref guid,out browser));
        Marshal.ThrowExceptionForHR(browser.QueryActiveShellView(out view));
        return (IFolderView2)view;
    }
    const uint NoIcons=0x1000;
    internal static bool Hidden(bool? change=null){
        var view=Desktop();uint flags;
        Marshal.ThrowExceptionForHR(view.GetCurrentFolderFlags(out flags));
        if(change.HasValue&&((flags&NoIcons)!=0)!=change.Value){
            Marshal.ThrowExceptionForHR(view.SetCurrentFolderFlags(NoIcons,change.Value?NoIcons:0u));
            Marshal.ThrowExceptionForHR(view.GetCurrentFolderFlags(out flags));
            if(((flags&NoIcons)!=0)!=change.Value)throw new Exception("桌面图标设置未生效。");
        }
        if(change.HasValue) {
            using(var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced",true)){
                if(Convert.ToInt32(key.GetValue("HideIcons",0))!=(change.Value?1:0))key.SetValue("HideIcons",change.Value?1:0,RegistryValueKind.DWord);
            }
        }
        return (flags&NoIcons)!=0;
    }
}
