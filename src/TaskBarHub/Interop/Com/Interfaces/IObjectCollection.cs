using System.Runtime.InteropServices;

namespace TaskBarHub.Interop.Com.Interfaces;

[ComImport]
[Guid("5632b1a4-e38a-400a-928a-d4cd63230295")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IObjectCollection
{
    [PreserveSig] int GetCount(out uint count);
    [PreserveSig] int GetAt(uint index, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out object item);
    void AddObject([MarshalAs(UnmanagedType.Interface)] object item);
    void AddFromArray(IObjectArray source);
    void RemoveObjectAt(uint index);
    void Clear();
}
