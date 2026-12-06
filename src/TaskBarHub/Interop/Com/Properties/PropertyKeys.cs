namespace TaskBarHub.Interop.Com.Properties;

internal static class PropertyKeys
{
    static readonly Guid AppUserModel = new("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3");

    public static readonly PropertyKey RelaunchCommand = new(AppUserModel, 2);
    public static readonly PropertyKey RelaunchIconResource = new(AppUserModel, 3);
    public static readonly PropertyKey RelaunchDisplayNameResource = new(AppUserModel, 4);
    public static readonly PropertyKey AppUserModelId = new(AppUserModel, 5);
    public static readonly PropertyKey Title = new(new Guid("F29F85E0-4FF9-1068-AB91-08002B27B3D9"), 2);
}
