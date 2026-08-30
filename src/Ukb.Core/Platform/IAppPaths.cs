namespace Ukb.Core.Platform;

public interface IAppPaths
{
    string ConfigurationDirectory { get; }
    string DataDirectory { get; }
    string CacheDirectory { get; }
    string TemporaryDirectory { get; }
    string TestRunsDirectory { get; }
    void EnsureCreated();
}
