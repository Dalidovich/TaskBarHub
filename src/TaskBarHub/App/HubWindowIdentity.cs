using TaskBarHub.Core;
using TaskBarHub.Interop.Com.Properties;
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
    }
}
