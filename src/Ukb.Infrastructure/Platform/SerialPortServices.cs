using System.IO.Ports;
using System.Threading.Channels;
using Ukb.Core.Platform;

namespace Ukb.Infrastructure.Platform;

public sealed class SerialPortCatalog : ISerialPortCatalog
{
    public IReadOnlyList<string> GetPortNames() => SerialPort.GetPortNames()
        .Where(IsSuitable).Distinct(StringComparer.OrdinalIgnoreCase)
        .OrderBy(static value => value, StringComparer.OrdinalIgnoreCase).ToArray();

    private static bool IsSuitable(string name)
    {
        if (OperatingSystem.IsWindows()) return name.StartsWith("COM", StringComparison.OrdinalIgnoreCase);
        if (OperatingSystem.IsMacOS()) return name.StartsWith("/dev/cu.", StringComparison.Ordinal) || name.StartsWith("/dev/tty.", StringComparison.Ordinal);
        return name.StartsWith("/dev/ttyUSB", StringComparison.Ordinal) || name.StartsWith("/dev/ttyACM", StringComparison.Ordinal) ||
            name.StartsWith("/dev/ttyAMA", StringComparison.Ordinal) || name.StartsWith("/dev/ttyS", StringComparison.Ordinal);
    }
}

public sealed class SerialPortTransport : ISerialTransport
{
    private readonly Channel<ReadOnlyMemory<byte>> _received = Channel.CreateUnbounded<ReadOnlyMemory<byte>>(
        new UnboundedChannelOptions { SingleReader = true, SingleWriter = true });
    private SerialPort? _port;
    private bool _disposed;
    public bool IsOpen => _port?.IsOpen == true;

    public ValueTask OpenAsync(string portName, int baudRate, CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        if (_port is not null) throw new InvalidOperationException("Serial transport is already initialized.");
        SerialPort port = new(portName, baudRate, Parity.None, 8, StopBits.One)
        { Handshake = Handshake.None, ReadTimeout = 1000, WriteTimeout = 1000 };
        port.DataReceived += OnDataReceived;
        try { port.Open(); port.DiscardInBuffer(); _port = port; }
        catch { port.DataReceived -= OnDataReceived; port.Dispose(); throw; }
        return ValueTask.CompletedTask;
    }

    public async ValueTask WriteAsync(ReadOnlyMemory<byte> data, CancellationToken cancellationToken)
    {
        SerialPort port = RequireOpen();
        await port.BaseStream.WriteAsync(data, cancellationToken);
        await port.BaseStream.FlushAsync(cancellationToken);
    }

    public IAsyncEnumerable<ReadOnlyMemory<byte>> ReadAllAsync(CancellationToken cancellationToken) => _received.Reader.ReadAllAsync(cancellationToken);

    public ValueTask CloseAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        SerialPort? port = Interlocked.Exchange(ref _port, null);
        if (port is null) return ValueTask.CompletedTask;
        port.DataReceived -= OnDataReceived;
        try { if (port.IsOpen) port.Close(); } finally { port.Dispose(); }
        return ValueTask.CompletedTask;
    }

    private void OnDataReceived(object sender, SerialDataReceivedEventArgs args)
    {
        try
        {
            SerialPort port = (SerialPort)sender;
            int count = port.BytesToRead;
            if (count <= 0) return;
            byte[] buffer = new byte[count];
            int read = port.Read(buffer, 0, count);
            if (read > 0) _received.Writer.TryWrite(buffer.AsMemory(0, read).ToArray());
        }
        catch (Exception ex) { _received.Writer.TryComplete(ex); }
    }

    private SerialPort RequireOpen() => _port is { IsOpen: true } port ? port : throw new InvalidOperationException("Serial port is not open.");
    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        await CloseAsync(CancellationToken.None);
        _disposed = true;
        _received.Writer.TryComplete();
    }
}
