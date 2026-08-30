using Ukb.Core.Platform;

namespace Ukb.Infrastructure.Platform;

public sealed class AppPaths : IAppPaths
{
    public AppPaths(string applicationName = "UKB")
    {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (OperatingSystem.IsMacOS())
        {
            ConfigurationDirectory = Path.Combine(home, "Library", "Application Support", applicationName);
            DataDirectory = ConfigurationDirectory;
            CacheDirectory = Path.Combine(home, "Library", "Caches", applicationName);
        }
        else if (OperatingSystem.IsLinux())
        {
            ConfigurationDirectory = CombineEnvironment("XDG_CONFIG_HOME", Path.Combine(home, ".config"), applicationName.ToLowerInvariant());
            DataDirectory = CombineEnvironment("XDG_DATA_HOME", Path.Combine(home, ".local", "share"), applicationName.ToLowerInvariant());
            CacheDirectory = CombineEnvironment("XDG_CACHE_HOME", Path.Combine(home, ".cache"), applicationName.ToLowerInvariant());
        }
        else
        {
            ConfigurationDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), applicationName);
            DataDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), applicationName);
            CacheDirectory = Path.Combine(DataDirectory, "Cache");
        }
        TemporaryDirectory = Path.Combine(Path.GetTempPath(), applicationName);
        TestRunsDirectory = Path.Combine(DataDirectory, "Test");
    }

    public string ConfigurationDirectory { get; }
    public string DataDirectory { get; }
    public string CacheDirectory { get; }
    public string TemporaryDirectory { get; }
    public string TestRunsDirectory { get; }

    public void EnsureCreated()
    {
        Directory.CreateDirectory(ConfigurationDirectory);
        Directory.CreateDirectory(DataDirectory);
        Directory.CreateDirectory(CacheDirectory);
        Directory.CreateDirectory(TemporaryDirectory);
        Directory.CreateDirectory(TestRunsDirectory);
    }

    private static string CombineEnvironment(string name, string fallback, string suffix) =>
        Path.Combine(Environment.GetEnvironmentVariable(name) is { Length: > 0 } value ? value : fallback, suffix);
}
