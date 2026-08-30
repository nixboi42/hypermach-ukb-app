namespace Ukb.Core.Storage;

public interface ISettingsStore
{
    ValueTask<string?> ReadSelectedPortAsync(CancellationToken cancellationToken = default);
    ValueTask WriteSelectedPortAsync(string portName, CancellationToken cancellationToken = default);
}
