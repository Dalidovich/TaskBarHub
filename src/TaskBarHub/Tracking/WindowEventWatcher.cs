using TaskBarHub.Interop.Win32;

namespace TaskBarHub.Tracking;

public sealed class WindowEventWatcher : IDisposable
{
    readonly User32.WinEventProc callback;
    readonly List<IntPtr> hooks = [];
    HashSet<IntPtr> known = [];
    bool changed;

    public WindowEventWatcher()
    {
        callback = OnEvent;
        Hook(User32.EventObjectDestroy, User32.EventObjectHide);
        Hook(User32.EventObjectNameChange, User32.EventObjectNameChange);
        Hook(User32.EventObjectCloaked, User32.EventObjectUncloaked);
    }

    public bool TrackTitles { get; set; } = true;

    public void SetKnownWindows(IEnumerable<TrackedWindow> windows) => known = windows.Select(w => w.Handle).ToHashSet();

    public bool TakeChanged()
    {
        var result = changed;
        changed = false;
        return result;
    }

    void Hook(uint first, uint last)
    {
        var hook = User32.SetWinEventHook(first, last, IntPtr.Zero, callback, 0, 0, User32.WinEventOutOfContext | User32.WinEventSkipOwnProcess);
        if (hook != IntPtr.Zero)
            hooks.Add(hook);
    }

    void OnEvent(IntPtr hook, uint eventType, IntPtr hwnd, int objectId, int childId, uint threadId, uint time)
    {
        if (changed || hwnd == IntPtr.Zero || objectId != User32.ObjIdWindow || childId != User32.ChildIdSelf)
            return;
        changed = eventType switch
        {
            User32.EventObjectShow or User32.EventObjectUncloaked => IsCandidate(hwnd),
            User32.EventObjectNameChange => known.Contains(hwnd) ? TrackTitles : IsCandidate(hwnd),
            _ => known.Contains(hwnd),
        };
    }

    static bool IsCandidate(IntPtr hwnd) =>
        User32.GetAncestor(hwnd, User32.GaRoot) == hwnd && WindowEnumerator.IsTaskbarWindow(hwnd);

    public void Dispose()
    {
        foreach (var hook in hooks)
            User32.UnhookWinEvent(hook);
        hooks.Clear();
    }
}
