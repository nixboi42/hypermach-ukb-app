using System.Collections.ObjectModel;
using Ukb.App.Services;
using Ukb.Core.Models;
using Ukb.Core.Platform;
using Ukb.Core.Sessions;
using Ukb.Core.Storage;
using Ukb.Infrastructure.Storage;

using System.Reflection;

namespace Ukb.App.ViewModels;

public sealed class ResultsViewModel : ViewModelBase
{
    private readonly JsonResultRepository _repository;
    private readonly ResultWorkbookExporter _exporter;
    private readonly IDialogService _dialogs;
    private readonly IAppPaths _paths;
    private readonly SitSessionViewModel _sit;
    private readonly SutSessionViewModel _sut;
    private readonly INavigationService _navigation;
    private string _filter = string.Empty;
    private ResultFile? _selected;
    private string _status = "";
    public ResultsViewModel(JsonResultRepository repository, ResultWorkbookExporter exporter, IDialogService dialogs, IAppPaths paths,
        SitSessionViewModel sit, SutSessionViewModel sut, INavigationService navigation)
    {
        _repository = repository; _exporter = exporter; _dialogs = dialogs; _paths = paths; _sit=sit; _sut=sut; _navigation=navigation;
        RefreshCommand = new(Refresh); DeleteCommand = new AsyncDelegateCommand(DeleteAsync, () => Selected is not null);
        ExportCommand = new AsyncDelegateCommand(ExportAsync, () => Selected is not null); ImportCommand = new AsyncDelegateCommand(ImportAsync); OpenCommand = new AsyncDelegateCommand(OpenAsync, () => Selected is not null); Refresh();
    }
    public ObservableCollection<ResultFile> Results { get; } = [];
    public string Filter { get => _filter; set { if (Set(ref _filter, value)) Refresh(); } }
    public ResultFile? Selected { get => _selected; set { if (Set(ref _selected, value)) { DeleteCommand.RaiseCanExecuteChanged(); ExportCommand.RaiseCanExecuteChanged(); OpenCommand.RaiseCanExecuteChanged(); } } }
    public string Status { get => _status; private set => Set(ref _status, value); }
    public DelegateCommand RefreshCommand { get; } public AsyncDelegateCommand DeleteCommand { get; }
    public AsyncDelegateCommand OpenCommand { get; } public AsyncDelegateCommand ExportCommand { get; } public AsyncDelegateCommand ImportCommand { get; }
    private void Refresh() { Results.Clear(); foreach (var item in _repository.List(Filter)) Results.Add(item); Status = $"{Results.Count} saved test(s)"; }
    private async Task DeleteAsync() { if (Selected is null || await _dialogs.ConfirmAsync("Delete result", $"Delete {Selected.FileName}?", false)!=DialogChoice.Yes) return; _repository.Delete(Selected.Path); Selected = null; Refresh(); }
    private async Task OpenAsync()
    {
        if (Selected is null) return;
        if (Selected.Kind == "SIT") { TeamResult? value = await JsonResultRepository.LoadFirstAsync<TeamResult>(Selected.Path, default); if(value is null){Status="Invalid SIT result.";return;} _sit.LoadReplay(value); _navigation.Navigate(Destination.Sit); }
        else { SutResult? value = await JsonResultRepository.LoadFirstAsync<SutResult>(Selected.Path, default); if(value is null){Status="Invalid SUT result.";return;} _sut.LoadReplay(value); _navigation.Navigate(Destination.Sut); }
    }
    private async Task ExportAsync()
    {
        if (Selected is null) return; string? output = await _dialogs.SaveFileAsync("Export result workbook", Path.GetFileNameWithoutExtension(Selected.FileName), "xlsx"); if (output is null) return;
        byte[] data = Selected.Kind == "SIT" ? _exporter.ExportSit((await JsonResultRepository.LoadFirstAsync<TeamResult>(Selected.Path, default)) ?? throw new InvalidDataException("Invalid SIT result.")) : _exporter.ExportSut((await JsonResultRepository.LoadFirstAsync<SutResult>(Selected.Path, default)) ?? throw new InvalidDataException("Invalid SUT result."));
        await File.WriteAllBytesAsync(output, data); Status = $"Exported {Path.GetFileName(output)}";
    }
    private async Task ImportAsync()
    {
        string? source = await _dialogs.OpenFileAsync("Import UKB result", "*.json"); if (source is null) return;
        string destination = Path.Combine(_paths.TestRunsDirectory, Path.GetFileName(source)); if(File.Exists(destination)&&await _dialogs.ConfirmAsync("Replace result",$"Replace {Path.GetFileName(source)}?",true)!=DialogChoice.Yes)return; File.Copy(source, destination, true); Refresh(); Status = $"Imported {Path.GetFileName(source)}";
    }
}

public sealed class SettingsViewModel : ViewModelBase
{
    private readonly ISettingsStore _settings; private readonly ExtendedSettingsStore _extended; private readonly IApplicationSessionCoordinator _sessions; private readonly LegacyDataImporter _legacy; private readonly IDialogService _dialogs;
    private string _selectedPort = string.Empty; private string _status = string.Empty;
    public SettingsViewModel(ISerialPortCatalog ports, ISettingsStore settings, ExtendedSettingsStore extended, IApplicationSessionCoordinator sessions, TeamViewModel teams, LegacyDataImporter legacy, IDialogService dialogs)
    {
        _settings = settings; _extended = extended; _sessions = sessions; Teams = teams; _legacy=legacy; _dialogs=dialogs; foreach (var port in ports.GetPortNames()) Ports.Add(port);
        SaveCommand = new AsyncDelegateCommand(SaveAsync, () => !_sessions.IsActive); ImportLegacyCommand=new AsyncDelegateCommand(ImportLegacyAsync,()=>!_sessions.IsActive); _ = LoadAsync();
    }
    public ObservableCollection<string> Ports { get; } = [];
    public ObservableCollection<LimitSetting> Limits { get; } = [];
    public TeamViewModel Teams { get; }
    public string SelectedPort { get => _selectedPort; set => Set(ref _selectedPort, value); }
    public string Status { get => _status; private set => Set(ref _status, value); }
    public AsyncDelegateCommand SaveCommand { get; }
    public AsyncDelegateCommand ImportLegacyCommand { get; }
    private async Task LoadAsync() { SelectedPort = await _settings.ReadSelectedPortAsync() ?? ""; Limits.Clear(); foreach (double v in await _extended.ReadLimitsAsync()) Limits.Add(new(v.ToString(System.Globalization.CultureInfo.InvariantCulture))); }
    private async Task SaveAsync()
    {
        if (_sessions.IsActive) { Status = "Settings are locked while a test is active."; return; }
        if (!string.IsNullOrWhiteSpace(SelectedPort)) { await _settings.WriteSelectedPortAsync(SelectedPort); _sessions.SelectPort(SelectedPort); }
        await _extended.WriteLimitsAsync(Limits.Select(x => double.TryParse(x.Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double v) ? v : 0)); Status = "Settings saved.";
    }
    private async Task ImportLegacyAsync(){string? folder=await _dialogs.SelectFolderAsync("Select original UKB data directory");if(folder is null)return;LegacyImportReport p=_legacy.Scan(folder);if(await _dialogs.ConfirmAsync("Import legacy data",$"Import {p.Settings} settings files, {p.Teams} team files, {p.Results} results and {p.Scenarios} workbooks? Source files will not be changed.",true)!=DialogChoice.Yes)return;LegacyImportReport r=_legacy.Import(folder);Status=$"Imported {r.Settings+r.Teams+r.Results+r.Scenarios} legacy items.";await LoadAsync();}
}

public sealed class LimitSetting(string value) : ViewModelBase
{
    private string _value = value;
    public string Value { get => _value; set => Set(ref _value, value); }
}

public sealed class TeamViewModel : ViewModelBase
{
    private readonly TeamRepository _repository; private readonly TeamWorkbookImporter _importer; private readonly IDialogService _dialogs; private string _search = ""; private TeamModel? _selected; private string _status="";
    public TeamViewModel(TeamRepository repository,TeamWorkbookImporter importer,IDialogService dialogs) { _repository = repository;_importer=importer;_dialogs=dialogs; SaveCommand = new AsyncDelegateCommand(SaveAsync);ImportCommand=new AsyncDelegateCommand(ImportAsync); _ = RefreshAsync(); }
    public ObservableCollection<TeamModel> Teams { get; } = []; public string NewTeamNo { get; set; } = ""; public string NewTeamName { get; set; } = ""; public string NewCategory { get; set; } = "";
    public string Search { get => _search; set { if (Set(ref _search, value)) _ = RefreshAsync(); } }
    public TeamModel? Selected { get => _selected; set => Set(ref _selected, value); }
    public string Status { get=>_status;private set=>Set(ref _status,value); }
    public AsyncDelegateCommand SaveCommand { get; }
    public AsyncDelegateCommand ImportCommand { get; }
    private async Task RefreshAsync() { Teams.Clear(); foreach (var x in (await _repository.LoadAsync()).Where(x => string.IsNullOrWhiteSpace(Search) || x.TeamNo.Contains(Search, StringComparison.OrdinalIgnoreCase) || x.TeamName.Contains(Search, StringComparison.OrdinalIgnoreCase))) Teams.Add(x); }
    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(NewTeamNo) || string.IsNullOrWhiteSpace(NewTeamName) || string.IsNullOrWhiteSpace(NewCategory)) return;
        var all = (await _repository.LoadAsync()).ToList(); all.Add(new() { TeamNo = NewTeamNo.Trim(), TeamName = NewTeamName.Trim(), CategoryName = NewCategory.Trim() }); await _repository.SaveAsync(all); await RefreshAsync();
    }
    private async Task ImportAsync(){string? path=await _dialogs.OpenFileAsync("Import team workbook","*.xlsx");if(path is null)return;TeamWorkbookImport import=_importer.Read(path);IReadOnlyList<TeamModel> old=await _repository.LoadAsync();if(old.Count>0&&await _dialogs.ConfirmAsync("Replace teams",$"Replace {old.Count} existing teams with {import.Teams.Count} imported teams?",true)!=DialogChoice.Yes)return;await _repository.SaveAsync(import.Teams);await RefreshAsync();Status=$"Imported {import.Teams.Count} teams; skipped {import.SkippedRows.Count} malformed rows.";}
}

public sealed class InfoViewModel
{
    public string Title => "UKB";
    public string Description => "SIT and SUT ground test, live telemetry, pyrotechnic measurements, scenario playback, and result management.";
    public string Version => typeof(InfoViewModel).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
        ?? "0.0.1-alpha.1";
    public string Company => "Hypermach";
    public string Runtime => $"{Environment.OSVersion.Platform} · .NET {Environment.Version}";
}
