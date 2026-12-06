using System.Runtime.InteropServices;
using TaskBarHub.Interop.Win32;

namespace TaskBarHub.Graphics;

internal static class ShellIcons
{
    public static IntPtr FromFile(string path)
    {
        var info = new Shell32.FileInfo();
        var result = Shell32.SHGetFileInfo(path, 0, ref info, (uint)Marshal.SizeOf<Shell32.FileInfo>(), Shell32.ShgfiIcon | Shell32.ShgfiLargeIcon);
        return result == IntPtr.Zero ? IntPtr.Zero : info.Icon;
    }

    public static IntPtr FromWindow(IntPtr hwnd)
    {
        var icon = QueryIcon(hwnd, User32.IconBig);
        if (icon == IntPtr.Zero)
            icon = QueryIcon(hwnd, User32.IconSmall2);
        if (icon == IntPtr.Zero)
            icon = User32.GetClassLongPtr(hwnd, User32.GclpHIcon);
        if (icon == IntPtr.Zero)
            icon = User32.GetClassLongPtr(hwnd, User32.GclpHIconSmall);
        return icon;
    }

    static IntPtr QueryIcon(IntPtr hwnd, int kind)
    {
        var ok = User32.SendMessageTimeout(hwnd, User32.WmGetIcon, (IntPtr)kind, IntPtr.Zero, User32.SmtoAbortIfHung, 100, out var icon);
        return ok == IntPtr.Zero ? IntPtr.Zero : icon;
    }
}
