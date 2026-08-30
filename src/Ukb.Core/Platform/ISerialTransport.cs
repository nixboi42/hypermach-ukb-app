namespace Ukb.Core.Platform;

public interface ISerialTransport : IAsyncDisposable
{
    bool IsOpen { get; }
    ValueTask OpenAsync(string portName, int baudRate, CancellationToken cancellationToken);
    ValueTask WriteAsync(ReadOnlyMemory<byte> data, CancellationToken cancellationToken);
    IAsyncEnumerable<ReadOnlyMemory<byte>> ReadAllAsync(CancellationToken cancellationToken);
    ValueTask CloseAsync(CancellationToken cancellationToken);
}

public interface ISerialPortCatalog
{
    IReadOnlyList<string> GetPortNames();
}
