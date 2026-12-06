using TaskBarHub.Settings;
using TaskBarHub.Tracking;

namespace TaskBarHub.Ui.Actions;

public sealed record UiAction(UiActionKind Kind, GroupEntry? Entry = null, TrackedWindow? Window = null);
