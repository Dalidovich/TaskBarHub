using System.Runtime.InteropServices;
using TaskBarHub.Interop.Com.Interfaces;
using TaskBarHub.Interop.Com.Properties;
using TaskBarHub.Interop.Win32;

namespace TaskBarHub.Taskbar;

internal static class WindowProperties
{
    public static string? GetString(IntPtr hwnd, PropertyKey key)
    {
        var store = Open(hwnd);
        if (store is null)
            return null;
        try
        {
            if (store.GetValue(ref key, out var value) != 0)
                return null;
            var text = value.ReadString();
            value.Clear();
            return text;
        }
        finally
        {
            Marshal.ReleaseComObject(store);
        }
    }

    public static bool SetString(IntPtr hwnd, PropertyKey key, string? text)
    {
        var store = Open(hwnd);
        if (store is null)
            return false;
        var value = PropVariant.FromString(text);
        try
        {
            return store.SetValue(ref key, ref value) == 0 && store.Commit() >= 0;
        }
        finally
        {
            value.Clear();
            Marshal.ReleaseComObject(store);
        }
    }

    static IPropertyStore? Open(IntPtr hwnd)
    {
        var iid = typeof(IPropertyStore).GUID;
        return Shell32.SHGetPropertyStoreForWindow(hwnd, ref iid, out var store) == 0 ? store : null;
    }
}
