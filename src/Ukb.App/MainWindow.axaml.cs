using Avalonia.Controls;
using Ukb.App.ViewModels;
using Ukb.App.Services;
using Ukb.Infrastructure.Platform;
using Ukb.Infrastructure.Storage;

namespace Ukb.App;

public sealed partial class MainWindow : Window
{
    private readonly IApplicationSessionCoordinator _sessions;
    public MainWindow()
    {
        InitializeComponent();
        AppPaths paths = new();
        paths.EnsureCreated();
        SerialPortCatalog ports = new();
        TextSettingsStore settingsStore = new(paths);
        _sessions = new ApplicationSessionCoordinator(static () => new SerialPortTransport());
        NavigationService navigation = new(_sessions);
        DialogService dialogs = new(() => this);
        LauncherViewModel launcher = new(ports, static () => new SerialPortTransport(), settingsStore, _sessions, navigation);
        HomeViewModel home = new(navigation);
        TeamViewModel teams = new(new TeamRepository(paths),new TeamWorkbookImporter(),dialogs);
        JsonResultRepository resultRepository = new(paths);
        SitSessionViewModel sit = new(_sessions, resultRepository, () => teams.Selected, dialogs);
        SutSessionViewModel sut = new(_sessions, dialogs, new ScenarioWorkbookService(), resultRepository, () => teams.Selected);
        ResultsViewModel results = new(resultRepository, new ResultWorkbookExporter(), dialogs, paths, sit, sut, navigation);
        SettingsViewModel settings = new(ports, settingsStore, new ExtendedSettingsStore(paths), _sessions, teams, new LegacyDataImporter(paths), dialogs);
        DataContext = new ShellViewModel(navigation, launcher, home, sit, sut, results, teams, settings, new InfoViewModel());
        Closing += OnClosing;
    }

    private async void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        if (!_sessions.IsActive) return; e.Cancel = true;
        if (DataContext is not ShellViewModel || await new DialogService(() => this).ConfirmAsync("Exit", "A test is active. Cancel it and exit?", true) != DialogChoice.Yes) return;
        await _sessions.StopAsync(); Closing -= OnClosing; Close();
    }
}
