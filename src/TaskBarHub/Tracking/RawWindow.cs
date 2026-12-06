namespace TaskBarHub.Tracking;

internal readonly record struct RawWindow(IntPtr Handle, uint ProcessId, string Title);
