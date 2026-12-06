using System.Runtime.InteropServices;

namespace TaskBarHub.Interop.Com.Interfaces;

[ComImport]
[Guid("6332debf-87b5-4670-90c0-5e57b408a49e")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface ICustomDestinationList
{
    void SetAppID([MarshalAs(UnmanagedType.LPWStr)] string appId);
    void BeginList(out uint minSlots, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out object removed);
    [PreserveSig] int AppendCategory([MarshalAs(UnmanagedType.LPWStr)] string category, IObjectArray items);
    void AppendKnownCategory(int category);
    void AddUserTasks(IObjectArray tasks);
    void CommitList();
    void GetRemovedDestinations(ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out object removed);
    void DeleteList([MarshalAs(UnmanagedType.LPWStr)] string? appId);
    void AbortList();
}
