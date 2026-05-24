using System.IO.Pipes;
using System.Threading;

namespace Image2Client.Core.SingleInstance;

public sealed class SingleInstanceGuard : IAsyncDisposable
{
    private readonly string _name;
    private readonly Mutex _mutex;
    private readonly CancellationTokenSource _cts = new();
    private Task? _serverTask;

    private SingleInstanceGuard(string name, Mutex mutex, bool ownsInstance)
    {
        _name = name;
        _mutex = mutex;
        OwnsInstance = ownsInstance;
    }

    public bool OwnsInstance { get; }
    public event Action? ActivationRequested;

    public static SingleInstanceGuard Create(string name)
    {
        var mutex = new Mutex(initiallyOwned: true, name, out var createdNew);
        return new SingleInstanceGuard(name, mutex, createdNew);
    }

    public void StartActivationServer()
    {
        if (!OwnsInstance || _serverTask is not null)
        {
            return;
        }

        _serverTask = Task.Run(async () =>
        {
            while (!_cts.IsCancellationRequested)
            {
                try
                {
                    await using var pipe = new NamedPipeServerStream(_name, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                    await pipe.WaitForConnectionAsync(_cts.Token);
                    ActivationRequested?.Invoke();
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch
                {
                    await Task.Delay(500, _cts.Token).ConfigureAwait(false);
                }
            }
        }, _cts.Token);
    }

    public static async Task NotifyExistingInstanceAsync(string name, CancellationToken cancellationToken = default)
    {
        await using var pipe = new NamedPipeClientStream(".", name, PipeDirection.Out, PipeOptions.Asynchronous);
        await pipe.ConnectAsync(500, cancellationToken);
        await pipe.WriteAsync(new byte[] { 1 }, cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        _cts.Cancel();
        if (_serverTask is not null)
        {
            try
            {
                await _serverTask.ConfigureAwait(false);
            }
            catch
            {
            }
        }

        if (OwnsInstance)
        {
            _mutex.ReleaseMutex();
        }

        _mutex.Dispose();
        _cts.Dispose();
    }
}
