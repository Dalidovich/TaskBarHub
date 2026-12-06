using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO.Pipes;
using System.Text;
using TaskBarHub.Interop.Win32;

namespace TaskBarHub.Ipc;

public sealed class SingleInstance : IDisposable
{
    const string MutexName = "Local\\TaskBarHub.Hub";

    readonly Mutex mutex;
    readonly ConcurrentQueue<HubCommand> received = new();
    readonly AutoResetEvent signal = new(false);
    readonly CancellationTokenSource cancellation = new();
    readonly string pipeName;

    public bool IsPrimary { get; }

    SingleInstance(Mutex mutex, bool isPrimary)
    {
        this.mutex = mutex;
        IsPrimary = isPrimary;
        using var process = Process.GetCurrentProcess();
        pipeName = $"TaskBarHub.Hub.{Environment.UserName}.{process.SessionId}";
    }

    public static SingleInstance Acquire()
    {
        var mutex = new Mutex(true, MutexName, out var createdNew);
        return new SingleInstance(mutex, createdNew);
    }

    public void StartServer() => Task.Run(() => ServeAsync(cancellation.Token));

    public WaitHandle CommandSignal => signal;

    public bool TryTake(out HubCommand command) => received.TryDequeue(out command!);

    public bool SendToPrimary(HubCommand command)
    {
        User32.AllowSetForegroundWindow(User32.AsfwAny);
        var payload = Encoding.UTF8.GetBytes(command.Serialize());
        for (var attempt = 0; attempt < 20; attempt++)
        {
            try
            {
                using var client = new NamedPipeClientStream(".", pipeName, PipeDirection.Out);
                client.Connect(500);
                client.Write(payload);
                client.Flush();
                return true;
            }
            catch (Exception e) when (e is TimeoutException or IOException)
            {
                Thread.Sleep(100);
            }
        }
        return false;
    }

    async Task ServeAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                await using var server = new NamedPipeServerStream(pipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                await server.WaitForConnectionAsync(token);
                using var reader = new StreamReader(server, Encoding.UTF8);
                var text = await reader.ReadToEndAsync(token);
                var command = HubCommand.Deserialize(text);
                if (command is not null)
                {
                    received.Enqueue(command);
                    signal.Set();
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (IOException)
            {
                await Task.Delay(100, CancellationToken.None);
            }
        }
    }

    public void Dispose()
    {
        cancellation.Cancel();
        if (IsPrimary)
            mutex.ReleaseMutex();
        mutex.Dispose();
        cancellation.Dispose();
        signal.Dispose();
    }
}
