using System.Runtime.InteropServices;
using System.Text;
using TaskBarHub.Interop.Win32;

namespace TaskBarHub.Ui;

public sealed class FileDropHook : IDisposable
{
    readonly IntPtr hwnd;
    readonly User32.WndProc procedure;
    readonly IntPtr previous;
    readonly List<string> dropped = [];

    public FileDropHook(IntPtr hwnd)
    {
        this.hwnd = hwnd;
        procedure = HandleMessage;
        previous = User32.SetWindowLongPtr(hwnd, User32.GwlpWndProc, Marshal.GetFunctionPointerForDelegate(procedure));
        Shell32.DragAcceptFiles(hwnd, true);
    }

    public IReadOnlyList<string> TakeDropped()
    {
        if (dropped.Count == 0)
            return [];
        var result = dropped.ToArray();
        dropped.Clear();
        return result;
    }

    IntPtr HandleMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam)
    {
        if (message != User32.WmDropFiles)
            return User32.CallWindowProc(previous, window, message, wParam, lParam);
        Collect(wParam);
        return IntPtr.Zero;
    }

    void Collect(IntPtr drop)
    {
        var count = Shell32.DragQueryFile(drop, uint.MaxValue, null, 0);
        for (uint i = 0; i < count; i++)
        {
            var length = Shell32.DragQueryFile(drop, i, null, 0);
            var buffer = new StringBuilder((int)length + 1);
            Shell32.DragQueryFile(drop, i, buffer, (uint)buffer.Capacity);
            dropped.Add(buffer.ToString());
        }
        Shell32.DragFinish(drop);
    }

    public void Dispose()
    {
        Shell32.DragAcceptFiles(hwnd, false);
        User32.SetWindowLongPtr(hwnd, User32.GwlpWndProc, previous);
    }
}
