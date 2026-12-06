namespace TaskBarHub.Tracking;

public sealed record TrackedWindow(IntPtr Handle, uint ProcessId, string Title, string? ProcessPath, WindowState State);
