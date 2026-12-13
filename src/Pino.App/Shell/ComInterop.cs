using System.Runtime.InteropServices;
using System.Text;

namespace Pino.App.Shell;

// Definições COM mínimas para chegar ao IFolderView2 da área de trabalho.
// Métodos que não usamos aparecem como stubs só para manter a ordem da vtable.

[StructLayout(LayoutKind.Sequential)]
internal struct POINT
{
    public int X;
    public int Y;
    public POINT(int x, int y) { X = x; Y = y; }
}

[StructLayout(LayoutKind.Explicit, Size = 272)]
internal struct STRRET
{
    [FieldOffset(0)] public uint uType;
    [FieldOffset(8)] public IntPtr pOleStr;
}

[ComImport, Guid("85CB6900-4D95-11CF-960C-0080C7F4EE85"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
internal interface IShellWindows
{
    void _get_Count();
    void _Item();
    void _NewEnum();
    void _Register();
    void _RegisterPending();
    void _Revoke();
    void _OnNavigate();
    void _OnActivated();

    [PreserveSig]
    int FindWindowSW(
        [MarshalAs(UnmanagedType.Struct)] ref object pvarLoc,
        [MarshalAs(UnmanagedType.Struct)] ref object pvarLocRoot,
        int swClass,
        out int phwnd,
        int swfwOptions,
        [MarshalAs(UnmanagedType.IDispatch)] out object ppdispOut);
}

[ComImport, Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IServiceProvider
{
    [PreserveSig]
    int QueryService(ref Guid guidService, ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object ppvObject);
}

[ComImport, Guid("000214E2-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IShellBrowser
{
    void _GetWindow();
    void _ContextSensitiveHelp();
    void _InsertMenusSB();
    void _SetMenuSB();
    void _RemoveMenusSB();
    void _SetStatusTextSB();
    void _EnableModelessSB();
    void _TranslateAcceleratorSB();
    void _BrowseObject();
    void _GetViewStateStream();
    void _GetControlWindow();
    void _SendControlMsg();

    [PreserveSig]
    int QueryActiveShellView([MarshalAs(UnmanagedType.IUnknown)] out object ppshv);
}

[ComImport, Guid("000214E6-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IShellFolder
{
    void _ParseDisplayName();
    void _EnumObjects();
    void _BindToObject();
    void _BindToStorage();
    void _CompareIDs();
    void _CreateViewObject();
    void _GetAttributesOf();
    void _GetUIObjectOf();

    [PreserveSig]
    int GetDisplayNameOf(IntPtr pidl, uint uFlags, out STRRET pName);
}

[ComImport, Guid("cde725b0-ccc9-4519-917e-325d72fab4ce"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IFolderView
{
    void _GetCurrentViewMode();
    void _SetCurrentViewMode();
    [PreserveSig] int GetFolder(ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object ppv);
    [PreserveSig] int Item(int iItemIndex, out IntPtr ppidl);
    [PreserveSig] int ItemCount(uint uFlags, out int pcItems);
    void _Items();
    void _GetSelectionMarkedItem();
    void _GetFocusedItem();
    [PreserveSig] int GetItemPosition(IntPtr pidl, out POINT ppt);
    void _GetSpacing();
    void _GetDefaultSpacing();
    void _GetAutoArrange();
    void _SelectItem();
    [PreserveSig] int SelectAndPositionItems(
        uint cidl,
        [MarshalAs(UnmanagedType.LPArray)] IntPtr[] apidl,
        [MarshalAs(UnmanagedType.LPArray)] POINT[] apt,
        uint dwFlags);
}

[ComImport, Guid("1af3a467-214f-4298-908e-06b03e0b39f9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IFolderView2
{
    // IFolderView
    void _GetCurrentViewMode();
    void _SetCurrentViewMode();
    [PreserveSig] int GetFolder(ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object ppv);
    [PreserveSig] int Item(int iItemIndex, out IntPtr ppidl);
    [PreserveSig] int ItemCount(uint uFlags, out int pcItems);
    void _Items();
    void _GetSelectionMarkedItem();
    void _GetFocusedItem();
    [PreserveSig] int GetItemPosition(IntPtr pidl, out POINT ppt);
    void _GetSpacing();
    void _GetDefaultSpacing();
    void _GetAutoArrange();
    void _SelectItem();
    [PreserveSig] int SelectAndPositionItems(
        uint cidl,
        [MarshalAs(UnmanagedType.LPArray)] IntPtr[] apidl,
        [MarshalAs(UnmanagedType.LPArray)] POINT[] apt,
        uint dwFlags);

    // IFolderView2
    void _SetGroupBy();
    void _GetGroupBy();
    void _SetViewProperty();
    void _GetViewProperty();
    void _SetTileViewProperties();
    void _SetExtendedTileViewProperties();
    void _SetText();
    [PreserveSig] int SetCurrentFolderFlags(uint dwMask, uint dwFlags);
}

internal static class ShellConst
{
    public static readonly Guid CLSID_ShellWindows = new("9BA05972-F6A8-11CF-A442-00A0C90A8F39");
    public static readonly Guid SID_STopLevelBrowser = new("4C96BE40-915C-11CF-99D3-00AA004AE837");
    public static readonly Guid IID_IShellBrowser = new("000214E2-0000-0000-C000-000000000046");
    public static readonly Guid IID_IShellFolder = new("000214E6-0000-0000-C000-000000000046");

    public const int CSIDL_DESKTOP = 0;
    public const int SWC_DESKTOP = 8;
    public const int SWFO_NEEDDISPATCH = 1;
    public const uint SVGIO_ALLVIEW = 2;
    public const uint SVSI_POSITIONITEM = 0x80;
    public const uint FWF_AUTOARRANGE = 0x1;
    public const uint FWF_SNAPTOGRID = 0x4;
    public const uint SHGDN_NORMAL = 0;
    public const uint SHGDN_FORPARSING = 0x8000;

    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
    public static extern int StrRetToBufW(ref STRRET pstr, IntPtr pidl, StringBuilder pszBuf, uint cchBuf);
}
