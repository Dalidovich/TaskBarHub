using System.Text;
using TaskBarHub.Interop.Win32;

namespace TaskBarHub.Tracking;

internal static class WindowEnumerator
{
    static readonly HashSet<string> ShellClasses = ["Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd"];

    public static List<RawWindow> Enumerate(uint excludedProcessId)
    {
        var result = new List<RawWindow>();
        User32.EnumWindows((hwnd, _) =>
        {
            if (IsTaskbarWindow(hwnd))
            {
                User32.GetWindowThreadProcessId(hwnd, out var processId);
                if (processId != excludedProcessId)
                    result.Add(new RawWindow(hwnd, processId, ReadTitle(hwnd)));
            }
            return true;
        }, IntPtr.Zero);
        return result;
    }

    public static bool IsTaskbarWindow(IntPtr hwnd)
    {
        if (!User32.IsWindowVisible(hwnd) || User32.GetWindowTextLength(hwnd) == 0)
            return false;
        var exStyle = User32.GetWindowLongPtr(hwnd, User32.GwlExStyle).ToInt64();
        var isAppWindow = (exStyle & User32.WsExAppWindow) != 0;
        if (!isAppWindow && ((exStyle & User32.WsExToolWindow) != 0 || User32.GetWindow(hwnd, User32.GwOwner) != IntPtr.Zero))
            return false;
        if (Dwmapi.DwmGetWindowAttribute(hwnd, Dwmapi.DwmwaCloaked, out var cloaked, sizeof(int)) == 0 && cloaked != 0)
            return false;
        return !ShellClasses.Contains(ReadClassName(hwnd));
    }

    static string ReadTitle(IntPtr hwnd)
    {
        var length = User32.GetWindowTextLength(hwnd);
        var buffer = new StringBuilder(length + 1);
        User32.GetWindowText(hwnd, buffer, buffer.Capacity);
        return buffer.ToString();
    }

    static string ReadClassName(IntPtr hwnd)
    {
        var buffer = new StringBuilder(256);
        User32.GetClassName(hwnd, buffer, buffer.Capacity);
        return buffer.ToString();
    }
}
