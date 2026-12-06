using System.Runtime.InteropServices;
using System.Text;
using TaskBarHub.Interop.Win32;

namespace TaskBarHub.Tracking;

internal static class ProcessInfo
{
    public static string? GetImagePath(uint processId)
    {
        var handle = Kernel32.OpenProcess(Kernel32.ProcessQueryLimitedInformation, false, processId);
        if (handle == IntPtr.Zero)
            return null;
        try
        {
            var size = 1024u;
            var buffer = new StringBuilder((int)size);
            return Kernel32.QueryFullProcessImageName(handle, 0, buffer, ref size) ? buffer.ToString() : null;
        }
        finally
        {
            Kernel32.CloseHandle(handle);
        }
    }

    public static Dictionary<uint, uint> GetParentMap()
    {
        var result = new Dictionary<uint, uint>();
        var snapshot = Kernel32.CreateToolhelp32Snapshot(Kernel32.Th32csSnapProcess, 0);
        if (snapshot == Kernel32.InvalidHandle)
            return result;
        try
        {
            var entry = new Kernel32.ProcessEntry32 { Size = (uint)Marshal.SizeOf<Kernel32.ProcessEntry32>() };
            if (!Kernel32.Process32First(snapshot, ref entry))
                return result;
            do
            {
                result[entry.ProcessId] = entry.ParentProcessId;
            }
            while (Kernel32.Process32Next(snapshot, ref entry));
            return result;
        }
        finally
        {
            Kernel32.CloseHandle(snapshot);
        }
    }
}
