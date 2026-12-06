using System.Runtime.InteropServices;

namespace TaskBarHub.Interop.Win32;

internal static class Dwmapi
{
    public const int DwmwaCloaked = 14;

    [DllImport("dwmapi.dll")]
    public static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out int value, int size);
}
