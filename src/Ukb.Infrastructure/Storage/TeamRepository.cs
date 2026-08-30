using System.Text.Json;
using Ukb.Core.Models;
using Ukb.Core.Platform;

namespace Ukb.Infrastructure.Storage;

public sealed class TeamRepository
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };
    private readonly string _path;
    public TeamRepository(IAppPaths paths) => _path = Path.Combine(paths.DataDirectory, "teamList.json");
    public async Task<IReadOnlyList<TeamModel>> LoadAsync(CancellationToken token = default)
    {
        if (!File.Exists(_path)) return [];
        await using var stream = File.OpenRead(_path);
        return await JsonSerializer.DeserializeAsync<List<TeamModel>>(stream, Options, token) ?? [];
    }
    public async Task SaveAsync(IEnumerable<TeamModel> teams, CancellationToken token = default)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        string temporary = _path + ".tmp";
        await File.WriteAllBytesAsync(temporary, JsonSerializer.SerializeToUtf8Bytes(teams, Options), token);
        File.Move(temporary, _path, true);
    }
}

public sealed class ExtendedSettingsStore
{
    private readonly string _path;
    public ExtendedSettingsStore(IAppPaths paths) => _path = Path.Combine(paths.ConfigurationDirectory, "settings2.txt");
    public async Task<double[]> ReadLimitsAsync(CancellationToken token = default)
    {
        if (!File.Exists(_path)) return [-1000, 100000, 0, 200000, -100, 100, -180, 180];
        string[] values = await File.ReadAllLinesAsync(_path, token);
        if (values.Length < 8) return [-1000, 100000, 0, 200000, -100, 100, -180, 180];
        return values.Take(8).Select(x => double.TryParse(x, System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out double value) ? value : 0).ToArray();
    }
    public Task WriteLimitsAsync(IEnumerable<double> limits, CancellationToken token = default) =>
        File.WriteAllLinesAsync(_path, limits.Select(x => x.ToString(System.Globalization.CultureInfo.InvariantCulture)), token);
}

public sealed record LegacyImportReport(int Settings, int Teams, int Results, int Scenarios);
public sealed class LegacyDataImporter(IAppPaths paths)
{
    public LegacyImportReport Scan(string sourceDirectory)
    {
        if(!Directory.Exists(sourceDirectory))throw new DirectoryNotFoundException(sourceDirectory);
        int settings=new[]{"settings.txt","settings2.txt"}.Count(x=>File.Exists(Path.Combine(sourceDirectory,x)));
        int teams=new[]{"teamList.json","teams.json"}.Count(x=>File.Exists(Path.Combine(sourceDirectory,x)));
        int results=Directory.Exists(Path.Combine(sourceDirectory,"Test"))?Directory.EnumerateFiles(Path.Combine(sourceDirectory,"Test"),"*.json").Count():0;
        int scenarios=Directory.EnumerateFiles(sourceDirectory,"*.xlsx").Count();return new(settings,teams,results,scenarios);
    }
    public LegacyImportReport Import(string sourceDirectory)
    {
        if (!Directory.Exists(sourceDirectory)) throw new DirectoryNotFoundException(sourceDirectory);
        int settings = 0, teams = 0, results = 0, scenarios = 0;
        foreach (string name in new[] { "settings.txt", "settings2.txt" })
        {
            string source = Path.Combine(sourceDirectory, name); if (!File.Exists(source)) continue;
            File.Copy(source, Path.Combine(paths.ConfigurationDirectory, name), true); settings++;
        }
        foreach (string name in new[] { "teamList.json", "teams.json" })
        {
            string source = Path.Combine(sourceDirectory, name); if (!File.Exists(source)) continue;
            File.Copy(source, Path.Combine(paths.DataDirectory, name), true); teams++;
        }
        string tests = Path.Combine(sourceDirectory, "Test");
        if (Directory.Exists(tests)) foreach (string source in Directory.EnumerateFiles(tests, "*.json"))
        { File.Copy(source, Path.Combine(paths.TestRunsDirectory, Path.GetFileName(source)), true); results++; }
        foreach (string source in Directory.EnumerateFiles(sourceDirectory, "*.xlsx"))
        { File.Copy(source, Path.Combine(paths.DataDirectory, Path.GetFileName(source)), true); scenarios++; }
        return new(settings, teams, results, scenarios);
    }
}
