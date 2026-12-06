using TaskBarHub.Core;
using TaskBarHub.Interop.Com.Properties;
using TaskBarHub.Interop.Win32;
using TaskBarHub.Taskbar;

namespace TaskBarHub.App;

internal static class HubWindowIdentity
{
    public static void Apply(IntPtr hwnd)
    {
        var exe = PortablePaths.ExecutablePath;
        WindowProperties.SetString(hwnd, PropertyKeys.RelaunchCommand, $"\"{exe}\"");
        WindowProperties.SetString(hwnd, PropertyKeys.RelaunchDisplayNameResource, AppIdentity.DisplayName);
        WindowProperties.SetString(hwnd, PropertyKeys.RelaunchIconResource, $"{exe},0");
        WindowProperties.SetString(hwnd, PropertyKeys.AppUserModelId, AppIdentity.AppId);
        ApplyAppIcon(hwnd, User32.IconBig, User32.SmCxIcon);
        ApplyAppIcon(hwnd, User32.IconSmall, User32.SmCxSmIcon);
    }

    const int SdkApplicationIconResourceId = 32512;

    static void ApplyAppIcon(IntPtr hwnd, int iconKind, int sizeMetric)
    {
        var size = User32.GetSystemMetrics(sizeMetric);
        var icon = User32.LoadImage(Kernel32.GetModuleHandle(IntPtr.Zero), SdkApplicationIconResourceId, User32.ImageIcon, size, size, 0);
        if (icon != IntPtr.Zero)
            User32.SendMessage(hwnd, User32.WmSetIcon, iconKind, icon);
    }
}
