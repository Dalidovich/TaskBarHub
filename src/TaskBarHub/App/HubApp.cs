using SFML.Graphics;
using SFML.System;
using SFML.Window;
using TaskBarHub.Core;
using TaskBarHub.Interop.Win32;
using TaskBarHub.Ipc;
using TaskBarHub.Launching;
using TaskBarHub.Localization;
using TaskBarHub.Settings;
using TaskBarHub.Taskbar;
using TaskBarHub.Tracking;
using TaskBarHub.Ui;
using TaskBarHub.Ui.Actions;
using TaskBarHub.Ui.Rendering;

namespace TaskBarHub.App;

public sealed class HubApp : IDisposable
{
    const long MinRefreshGapMs = 100;
    const int FrameRate = 30;

    readonly SingleInstance instance;
    readonly SettingsStore store = new();
    readonly AppSettings settings;
    readonly Localizer localizer;
    readonly Font font;
    readonly RenderWindow window;
    readonly IntPtr hwnd;
    readonly FileDropHook dropHook;
    readonly OverlayBadge badge;
    readonly JumpListService jumpList;
    readonly WindowStackTracker tracker = new(AppIdentity.AppId);
    readonly WindowEventWatcher watcher = new();
    readonly IconTextures icons = new();
    readonly HubView view;
    View? camera;
    Vector2f pointer = new(-1, -1);
    bool running = true;
    bool jumpListDirty = true;
    bool stackDirty = true;
    bool redraw = true;
    bool wasIconic;
    long lastRefresh = long.MinValue / 2;
    int drawnVersion = -1;

    public HubApp(SingleInstance instance)
    {
        this.instance = instance;
        Shell32.SetCurrentProcessExplicitAppUserModelID(AppIdentity.AppId);
        settings = store.Load();
        localizer = Localizer.Load(settings.Language);
        font = new Font(PortablePaths.FontFile);

        window = new RenderWindow(new VideoMode((uint)settings.WindowWidth, (uint)settings.WindowHeight), AppIdentity.DisplayName, Styles.Default);
        window.SetFramerateLimit(FrameRate);
        hwnd = window.SystemHandle;
        HubWindowIdentity.Apply(hwnd);
        RestorePlacement();
        UpdateCamera(window.Size.X, window.Size.Y);

        dropHook = new FileDropHook(hwnd);
        badge = new OverlayBadge(font, localizer);
        jumpList = new JumpListService(localizer);
        view = new HubView(font, localizer, icons);
        Subscribe();
    }

    public void Run(HubCommand initial)
    {
        if (initial.Kind == HubCommandKind.Launch)
            User32.ShowWindow(hwnd, User32.SwShowMinNoActive);
        instance.StartServer();
        try
        {
            Execute(initial);
            while (running && window.IsOpen)
                Tick();
        }
        finally
        {
            Shutdown();
        }
    }

    void Tick()
    {
        window.DispatchEvents();
        AddEntries(dropHook.TakeDropped());
        while (instance.TryTake(out var command))
            Execute(command);

        if (watcher.TakeChanged())
            stackDirty = true;
        if (RefreshDelay() == 0)
            RefreshStack();
        if (jumpListDirty)
            RebuildJumpList();

        var iconic = User32.IsIconic(hwnd);
        if (iconic != wasIconic)
        {
            wasIconic = iconic;
            watcher.TrackTitles = !iconic;
            stackDirty = redraw = true;
        }
        if (tracker.Version != drawnVersion)
            redraw = true;

        if (!iconic && redraw)
        {
            redraw = false;
            drawnVersion = tracker.Version;
            view.Draw(window, new HubViewModel(settings.Entries, tracker.Windows, !store.CanWrite), pointer);
            window.Display();
            return;
        }
        WaitForWork(RefreshDelay());
    }

    long RefreshDelay()
    {
        var sinceLast = Environment.TickCount64 - lastRefresh;
        var due = stackDirty ? MinRefreshGapMs : settings.FallbackRefreshSeconds * 1000L;
        return Math.Max(0, due - sinceLast);
    }

    void WaitForWork(long timeoutMs)
    {
        if (timeoutMs <= 0)
            return;
        var handles = new[] { instance.CommandSignal.SafeWaitHandle.DangerousGetHandle() };
        User32.MsgWaitForMultipleObjectsEx(1, handles, (uint)timeoutMs, User32.QsAllInput, User32.MwmoInputAvailable);
    }

    void Execute(HubCommand command)
    {
        switch (command.Kind)
        {
            case HubCommandKind.Show:
                ShowHub();
                break;
            case HubCommandKind.Launch when command.Path is not null:
                Launch(command.Path, settings.Entries.FirstOrDefault(e => e.HasPath(command.Path)));
                break;
            case HubCommandKind.Exit:
                running = false;
                break;
        }
        jumpListDirty = true;
        redraw = true;
    }

    void Handle(UiAction action)
    {
        switch (action.Kind)
        {
            case UiActionKind.Launch when action.Entry is not null:
                Launch(action.Entry.Path, action.Entry);
                break;
            case UiActionKind.Remove when action.Entry is not null:
                settings.Entries.Remove(action.Entry);
                SaveSettings();
                jumpListDirty = true;
                break;
            case UiActionKind.OpenLocation when action.Entry is not null:
                AppLauncher.RevealInExplorer(action.Entry);
                break;
            case UiActionKind.Toggle when action.Window is not null:
                if (action.Window.State == WindowState.Grouped)
                    tracker.Exclude(action.Window.Handle);
                else
                    tracker.Include(action.Window.Handle);
                break;
            case UiActionKind.Activate when action.Window is not null:
                Activate(action.Window.Handle);
                break;
            case UiActionKind.Exit:
                running = false;
                break;
        }
        stackDirty = redraw = true;
    }

    void Launch(string path, GroupEntry? entry)
    {
        var processId = AppLauncher.Launch(path);
        if (processId is not null)
            tracker.TrackLaunch(processId.Value, entry);
        stackDirty = true;
    }

    void AddEntries(IReadOnlyList<string> paths)
    {
        var added = false;
        foreach (var path in paths)
        {
            if (settings.Entries.Any(e => e.HasPath(path)))
                continue;
            var entry = EntryFactory.Create(path);
            if (entry is null)
                continue;
            settings.Entries.Add(entry);
            added = true;
        }
        if (!added)
            return;
        SaveSettings();
        jumpListDirty = true;
        stackDirty = redraw = true;
    }

    void RefreshStack()
    {
        stackDirty = false;
        lastRefresh = Environment.TickCount64;
        if (tracker.Refresh(settings.Entries))
            SaveSettings();
        icons.Prune(tracker.Windows);
        watcher.SetKnownWindows(tracker.Windows);
        badge.Update(hwnd, tracker.GroupedCount);
    }

    void RebuildJumpList()
    {
        jumpListDirty = false;
        var removed = jumpList.Rebuild(settings.Entries);
        if (settings.Entries.RemoveAll(e => removed.Any(e.HasPath)) > 0)
        {
            SaveSettings();
            stackDirty = redraw = true;
        }
    }

    void ShowHub()
    {
        if (User32.IsIconic(hwnd))
            User32.ShowWindow(hwnd, User32.SwRestore);
        User32.SetForegroundWindow(hwnd);
    }

    static void Activate(IntPtr target)
    {
        if (User32.IsIconic(target))
            User32.ShowWindow(target, User32.SwRestore);
        User32.SetForegroundWindow(target);
    }

    void Subscribe()
    {
        window.Closed += (_, _) => User32.ShowWindow(hwnd, User32.SwMinimize);
        window.Resized += (_, e) =>
        {
            UpdateCamera(e.Width, e.Height);
            redraw = true;
        };
        window.GainedFocus += (_, _) => jumpListDirty = stackDirty = redraw = true;
        window.MouseMoved += (_, e) => MovePointer(new Vector2f(e.X, e.Y));
        window.MouseLeft += (_, _) => MovePointer(new Vector2f(-1, -1));
        window.MouseWheelScrolled += (_, e) =>
        {
            view.Scroll(e.Delta);
            redraw = true;
        };
        window.MouseButtonPressed += (_, e) =>
        {
            if (e.Button != Mouse.Button.Left)
                return;
            var action = view.HitTest(new Vector2f(e.X, e.Y));
            if (action is not null)
                Handle(action);
        };
    }

    void MovePointer(Vector2f position)
    {
        pointer = position;
        redraw = true;
    }

    void UpdateCamera(uint width, uint height)
    {
        var previous = camera;
        camera = new View(new FloatRect(0, 0, width, height));
        window.SetView(camera);
        previous?.Dispose();
    }

    void RestorePlacement()
    {
        if (settings.WindowX is not int x || settings.WindowY is not int y)
            return;
        var left = User32.GetSystemMetrics(User32.SmXVirtualScreen);
        var top = User32.GetSystemMetrics(User32.SmYVirtualScreen);
        var right = left + User32.GetSystemMetrics(User32.SmCxVirtualScreen);
        var bottom = top + User32.GetSystemMetrics(User32.SmCyVirtualScreen);
        if (x >= left && y >= top && x + 100 <= right && y + 50 <= bottom)
            window.Position = new Vector2i(x, y);
    }

    void SavePlacement()
    {
        if (User32.IsIconic(hwnd))
            return;
        settings.WindowX = window.Position.X;
        settings.WindowY = window.Position.Y;
        settings.WindowWidth = (int)window.Size.X;
        settings.WindowHeight = (int)window.Size.Y;
    }

    void SaveSettings() => store.Save(settings);

    void Shutdown()
    {
        tracker.ReleaseAll();
        badge.Clear(hwnd);
        SavePlacement();
        SaveSettings();
    }

    public void Dispose()
    {
        watcher.Dispose();
        dropHook.Dispose();
        view.Dispose();
        icons.Dispose();
        badge.Dispose();
        camera?.Dispose();
        window.Close();
        window.Dispose();
        font.Dispose();
    }
}
