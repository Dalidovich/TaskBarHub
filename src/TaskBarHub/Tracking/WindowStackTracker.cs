using TaskBarHub.Interop.Com.Properties;
using TaskBarHub.Interop.Win32;
using TaskBarHub.Settings;
using TaskBarHub.Taskbar;

namespace TaskBarHub.Tracking;

public sealed class WindowStackTracker
{
    const long LaunchTrackingMs = 30_000;

    readonly string appId;
    readonly uint ownProcessId = (uint)Environment.ProcessId;
    readonly HashSet<IntPtr> grouped = [];
    readonly HashSet<IntPtr> included = [];
    readonly HashSet<IntPtr> excluded = [];
    readonly HashSet<IntPtr> failed = [];
    readonly Dictionary<uint, PendingLaunch> launches = [];
    readonly Dictionary<uint, string?> imagePaths = [];
    bool adoptionDone;

    public WindowStackTracker(string appId)
    {
        this.appId = appId;
    }

    public IReadOnlyList<TrackedWindow> Windows { get; private set; } = [];

    public int Version { get; private set; }

    public int GroupedCount => Windows.Count(w => w.State == WindowState.Grouped);

    public void TrackLaunch(int processId, GroupEntry? entry) =>
        launches[(uint)processId] = new PendingLaunch(entry, Environment.TickCount64 + LaunchTrackingMs);

    public void Include(IntPtr hwnd)
    {
        excluded.Remove(hwnd);
        failed.Remove(hwnd);
        included.Add(hwnd);
    }

    public void Exclude(IntPtr hwnd)
    {
        included.Remove(hwnd);
        excluded.Add(hwnd);
        Ungroup(hwnd);
    }

    public bool Refresh(IReadOnlyList<GroupEntry> entries)
    {
        PruneDeadWindows();
        var raw = WindowEnumerator.Enumerate(ownProcessId);
        PruneImagePaths(raw);
        var launched = ExpandLaunches();
        var learned = false;
        var result = new List<TrackedWindow>(raw.Count);

        foreach (var window in raw)
        {
            var path = ImagePath(window.ProcessId);
            var wanted = IsWanted(window, path, entries, launched, ref learned);
            var state = Apply(window.Handle, wanted);
            result.Add(new TrackedWindow(window.Handle, window.ProcessId, window.Title, path, state));
        }

        adoptionDone = true;
        var ordered = result
            .OrderBy(w => w.State == WindowState.Grouped ? 0 : 1)
            .ThenBy(w => w.Title, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        if (!ordered.SequenceEqual(Windows))
        {
            Windows = ordered;
            Version++;
        }
        return learned;
    }

    public void ReleaseAll()
    {
        foreach (var hwnd in grouped)
            if (User32.IsWindow(hwnd))
                WindowProperties.SetString(hwnd, PropertyKeys.AppUserModelId, null);
        grouped.Clear();
    }

    bool IsWanted(RawWindow window, string? path, IReadOnlyList<GroupEntry> entries, Dictionary<uint, GroupEntry?> launched, ref bool learned)
    {
        var hwnd = window.Handle;
        if (excluded.Contains(hwnd))
            return false;
        if (included.Contains(hwnd))
            return true;
        if (path is not null && entries.Any(e => e.MatchesProcess(path)))
            return true;
        if (launched.TryGetValue(window.ProcessId, out var entry))
        {
            if (entry is not null && path is not null)
            {
                entry.ProcessPaths.Add(path);
                learned = true;
            }
            else
            {
                included.Add(hwnd);
            }
            return true;
        }
        if (!adoptionDone && WindowProperties.GetString(hwnd, PropertyKeys.AppUserModelId) == appId)
        {
            included.Add(hwnd);
            return true;
        }
        return false;
    }

    WindowState Apply(IntPtr hwnd, bool wanted)
    {
        if (!wanted)
        {
            Ungroup(hwnd);
            return failed.Contains(hwnd) ? WindowState.Failed : WindowState.Free;
        }
        if (failed.Contains(hwnd))
            return WindowState.Failed;
        if (WindowProperties.GetString(hwnd, PropertyKeys.AppUserModelId) != appId
            && !WindowProperties.SetString(hwnd, PropertyKeys.AppUserModelId, appId))
        {
            failed.Add(hwnd);
            return WindowState.Failed;
        }
        grouped.Add(hwnd);
        return WindowState.Grouped;
    }

    void Ungroup(IntPtr hwnd)
    {
        if (grouped.Remove(hwnd))
            WindowProperties.SetString(hwnd, PropertyKeys.AppUserModelId, null);
    }

    Dictionary<uint, GroupEntry?> ExpandLaunches()
    {
        var now = Environment.TickCount64;
        foreach (var expired in launches.Where(l => l.Value.ExpiresAt <= now).Select(l => l.Key).ToList())
            launches.Remove(expired);
        var result = launches.ToDictionary(l => l.Key, l => l.Value.Entry);
        if (result.Count == 0)
            return result;

        var parents = ProcessInfo.GetParentMap();
        bool added;
        do
        {
            added = false;
            foreach (var (pid, parent) in parents)
            {
                if (!result.ContainsKey(pid) && result.TryGetValue(parent, out var entry))
                {
                    result[pid] = entry;
                    added = true;
                }
            }
        }
        while (added);
        return result;
    }

    string? ImagePath(uint processId)
    {
        if (!imagePaths.TryGetValue(processId, out var path))
        {
            path = ProcessInfo.GetImagePath(processId);
            imagePaths[processId] = path;
        }
        return path;
    }

    void PruneImagePaths(List<RawWindow> raw)
    {
        var alive = raw.Select(w => w.ProcessId).ToHashSet();
        foreach (var pid in imagePaths.Keys.Where(pid => !alive.Contains(pid)).ToList())
            imagePaths.Remove(pid);
    }

    void PruneDeadWindows()
    {
        grouped.RemoveWhere(h => !User32.IsWindow(h));
        included.RemoveWhere(h => !User32.IsWindow(h));
        excluded.RemoveWhere(h => !User32.IsWindow(h));
        failed.RemoveWhere(h => !User32.IsWindow(h));
    }

    readonly record struct PendingLaunch(GroupEntry? Entry, long ExpiresAt);
}
