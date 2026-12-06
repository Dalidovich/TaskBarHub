using System.Runtime.InteropServices;
using System.Text;
using TaskBarHub.Core;
using TaskBarHub.Interop.Com;
using TaskBarHub.Interop.Com.Interfaces;
using TaskBarHub.Interop.Com.Properties;
using TaskBarHub.Ipc;
using TaskBarHub.Localization;
using TaskBarHub.Settings;

namespace TaskBarHub.Taskbar;

public sealed class JumpListService
{
    const int ExitIconIndex = 27;

    readonly Localizer localizer;

    public JumpListService(Localizer localizer)
    {
        this.localizer = localizer;
    }

    public IReadOnlyList<string> Rebuild(IReadOnlyList<GroupEntry> entries)
    {
        var list = (ICustomDestinationList)new DestinationListClass();
        try
        {
            list.SetAppID(AppIdentity.AppId);
            var arrayId = typeof(IObjectArray).GUID;
            list.BeginList(out _, ref arrayId, out var removedObject);
            var removed = ReadRemovedPaths((IObjectArray)removedObject);

            var links = entries
                .Where(e => !removed.Any(e.HasPath))
                .Select(e => CreateLink(e.Name, HubCommand.FormatLaunchArguments(e.Path), e.IconPath, e.IconIndex, e.Path))
                .ToList();

            var tasks = (IObjectCollection)new EnumerableObjectCollectionClass();
            if (links.Count > 0)
            {
                var category = (IObjectCollection)new EnumerableObjectCollectionClass();
                links.ForEach(category.AddObject);
                if (list.AppendCategory(localizer["JumpList.Category"], (IObjectArray)category) < 0)
                    links.ForEach(tasks.AddObject);
            }

            var exe = PortablePaths.ExecutablePath;
            tasks.AddObject(CreateLink(localizer["JumpList.Show"], HubCommand.ShowSwitch, exe, 0, null));
            tasks.AddObject(CreateLink(localizer["JumpList.Exit"], HubCommand.ExitSwitch, Path.Combine(Environment.SystemDirectory, "shell32.dll"), ExitIconIndex, null));
            list.AddUserTasks((IObjectArray)tasks);
            list.CommitList();
            return removed;
        }
        catch (COMException)
        {
            TryAbort(list);
            return [];
        }
        finally
        {
            Marshal.ReleaseComObject(list);
        }
    }

    static List<string> ReadRemovedPaths(IObjectArray removed)
    {
        var result = new List<string>();
        if (removed.GetCount(out var count) != 0)
            return result;
        var linkId = typeof(IShellLinkW).GUID;
        for (uint i = 0; i < count; i++)
        {
            if (removed.GetAt(i, ref linkId, out var item) != 0)
                continue;
            var arguments = new StringBuilder(2048);
            ((IShellLinkW)item).GetArguments(arguments, arguments.Capacity);
            var path = HubCommand.ParseLaunchArguments(arguments.ToString());
            if (path is not null)
                result.Add(path);
        }
        return result;
    }

    static IShellLinkW CreateLink(string title, string arguments, string iconPath, int iconIndex, string? description)
    {
        var link = (IShellLinkW)new ShellLinkClass();
        link.SetPath(PortablePaths.ExecutablePath);
        link.SetArguments(arguments);
        link.SetWorkingDirectory(PortablePaths.AppDirectory);
        if (!string.IsNullOrEmpty(iconPath))
            link.SetIconLocation(iconPath, iconIndex);
        if (!string.IsNullOrEmpty(description))
            link.SetDescription(description);

        var store = (IPropertyStore)link;
        var key = PropertyKeys.Title;
        var value = PropVariant.FromString(title);
        store.SetValue(ref key, ref value);
        store.Commit();
        value.Clear();
        return link;
    }

    static void TryAbort(ICustomDestinationList list)
    {
        try
        {
            list.AbortList();
        }
        catch (COMException)
        {
        }
    }
}
