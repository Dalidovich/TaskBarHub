using TaskBarHub.App;
using TaskBarHub.Ipc;

namespace TaskBarHub;

public class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        var command = HubCommand.Parse(args);
        using var instance = SingleInstance.Acquire();
        if (!instance.IsPrimary)
        {
            instance.SendToPrimary(command);
            return;
        }

        using var app = new HubApp(instance);
        app.Run(command);
    }
}
