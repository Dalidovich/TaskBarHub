using System.Runtime.InteropServices;

namespace TaskBarHub.Interop.Com.Properties;

[StructLayout(LayoutKind.Explicit, Size = 24)]
internal struct PropVariant
{
    const ushort LpwStr = 31;

    [FieldOffset(0)] public ushort VarType;
    [FieldOffset(8)] public IntPtr Pointer;

    public static PropVariant FromString(string? value) =>
        value is null ? default : new PropVariant { VarType = LpwStr, Pointer = Marshal.StringToCoTaskMemUni(value) };

    public readonly string? ReadString() => VarType == LpwStr ? Marshal.PtrToStringUni(Pointer) : null;

    public void Clear() => PropVariantClear(ref this);

    [DllImport("ole32.dll")]
    static extern int PropVariantClear(ref PropVariant value);
}
