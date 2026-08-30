using System.Text;
using System.Text.Json;
using Ukb.Core.Models;
using Ukb.Core.Platform;

namespace Ukb.Infrastructure.Storage;

public sealed record ResultFile(string Path, string FileName, string Kind, DateTime LastWriteTimeUtc);

public sealed class JsonResultRepository
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    private readonly string _directory;
    public JsonResultRepository(IAppPaths paths) => _directory = paths.TestRunsDirectory;

    public IReadOnlyList<ResultFile> List(string? filter = null) => Directory.Exists(_directory)
        ? Directory.EnumerateFiles(_directory, "*.json")
            .Where(path => filter is null || Path.GetFileName(path).Contains(filter, StringComparison.OrdinalIgnoreCase))
            .Select(path => new ResultFile(path, Path.GetFileName(path), Path.GetFileName(path).Contains("_SUT", StringComparison.OrdinalIgnoreCase) ? "SUT" : "SIT", File.GetLastWriteTimeUtc(path)))
            .OrderByDescending(static item => item.LastWriteTimeUtc).ThenBy(static item => item.FileName, StringComparer.OrdinalIgnoreCase).ToArray()
        : [];

    public Task<string> SaveSitAsync(TeamResult result, DateTime timestamp, CancellationToken cancellationToken) => SaveAsync($"{result.TeamNo}_{timestamp:yyyyMMdd_HHmmss}_SIT.json", new[] { result }, cancellationToken);
    public Task<string> SaveSutAsync(SutResult result, DateTime timestamp, CancellationToken cancellationToken) => SaveAsync($"{result.TeamNo}_{result.FileNo}_{timestamp:yyyyMMdd_HHmmss}_SUT.json", new[] { result }, cancellationToken);

    public static async Task<T?> LoadFirstAsync<T>(string path, CancellationToken cancellationToken) where T : class
    {
        await using FileStream stream = new(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.Asynchronous);
        return (await JsonSerializer.DeserializeAsync<List<T>>(stream, Options, cancellationToken))?.FirstOrDefault();
    }

    public void Delete(string path)
    {
        string fullDirectory = Path.GetFullPath(_directory) + Path.DirectorySeparatorChar;
        string fullPath = Path.GetFullPath(path);
        if (!fullPath.StartsWith(fullDirectory, StringComparison.Ordinal)) throw new InvalidOperationException("Result is outside the result directory.");
        File.Delete(fullPath);
    }

    private async Task<string> SaveAsync<T>(string fileName, T value, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_directory);
        string destination = Path.Combine(_directory, fileName);
        string temporary = destination + ".tmp";
        await File.WriteAllBytesAsync(temporary, JsonSerializer.SerializeToUtf8Bytes(value, Options), cancellationToken);
        File.Move(temporary, destination, overwrite: true);
        return destination;
    }
}

public sealed class TextSettingsStore : Ukb.Core.Storage.ISettingsStore
{
    private readonly string _path;
    public TextSettingsStore(IAppPaths paths, string fileName = "settings.txt") => _path = Path.Combine(paths.ConfigurationDirectory, fileName);
    public async ValueTask<string?> ReadSelectedPortAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_path)) return null;
        string[] lines = await File.ReadAllLinesAsync(_path, Encoding.UTF8, cancellationToken);
        return lines.FirstOrDefault();
    }
    public async ValueTask WriteSelectedPortAsync(string portName, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        string temporary = _path + ".tmp";
        await File.WriteAllLinesAsync(temporary, [portName], new UTF8Encoding(false), cancellationToken);
        File.Move(temporary, _path, overwrite: true);
    }
}
