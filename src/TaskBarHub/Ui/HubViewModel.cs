using TaskBarHub.Settings;
using TaskBarHub.Tracking;

namespace TaskBarHub.Ui;

public sealed record HubViewModel(IReadOnlyList<GroupEntry> Entries, IReadOnlyList<TrackedWindow> Windows, bool SettingsReadOnly);
