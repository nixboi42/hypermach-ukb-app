using System.Collections.ObjectModel;
using Ukb.App.Services;
using Ukb.Core.Platform;
using Ukb.Core.Storage;
using Ukb.Core.Protocol;

namespace Ukb.App.ViewModels;

public sealed class LauncherViewModel : ViewModelBase
{
    private readonly ISerialPortCatalog _catalog;
    private readonly Func<ISerialTransport> _transportFactory;
    private readonly ISettingsStore _settings;
    private readonly IApplicationSessionCoordinator _sessions;
    private readonly INavigationService _navigation;
    private string? _selectedPort;
    private bool _isConnected;
    private string _status = "Select a serial port.";

    public LauncherViewModel(ISerialPortCatalog catalog, Func<ISerialTransport> transportFactory, ISettingsStore settings,
        IApplicationSessionCoordinator sessions, INavigationService navigation)
    {
        _catalog = catalog;
        _transportFactory = transportFactory;
        _settings = settings;
        _sessions = sessions;
        _navigation = navigation;
        RefreshPortsCommand = new DelegateCommand(RefreshPorts);
        ConnectCommand = new AsyncDelegateCommand(ConnectAsync, () => SelectedPort is not null);
        StartSitCommand = new DelegateCommand(() => _navigation.Navigate(Destination.Sit), () => IsConnected);
        StartSutCommand = new DelegateCommand(() => _navigation.Navigate(Destination.Sut), () => IsConnected);
        RefreshPorts();
        _ = RestoreSelectionAsync();
    }

    public ObservableCollection<string> PortNames { get; } = [];
    public DelegateCommand RefreshPortsCommand { get; }
    public AsyncDelegateCommand ConnectCommand { get; }
    public DelegateCommand StartSitCommand { get; }
    public DelegateCommand StartSutCommand { get; }

    public string? SelectedPort
    {
        get => _selectedPort;
        set { if (Set(ref _selectedPort, value)) ConnectCommand.RaiseCanExecuteChanged(); }
    }

    public bool IsConnected
    {
        get => _isConnected;
        private set
        {
            if (!Set(ref _isConnected, value)) return;
            StartSitCommand.RaiseCanExecuteChanged();
            StartSutCommand.RaiseCanExecuteChanged();
        }
    }

    public string Status { get => _status; private set => Set(ref _status, value); }

    private void RefreshPorts()
    {
        PortNames.Clear();
        foreach (string port in _catalog.GetPortNames()) PortNames.Add(port);
        SelectedPort = null;
        IsConnected = false;
        Status = PortNames.Count == 0 ? "No suitable serial ports found." : $"{PortNames.Count} serial port(s) found.";
    }

    private async Task ConnectAsync()
    {
        if (SelectedPort is null) return;
        IsConnected = false;
        try
        {
            await using ISerialTransport transport = _transportFactory();
            await transport.OpenAsync(SelectedPort, UkbProtocol.SerialBaudRate, CancellationToken.None);
            await transport.CloseAsync(CancellationToken.None);
            await _settings.WriteSelectedPortAsync(SelectedPort);
            _sessions.SelectPort(SelectedPort);
            IsConnected = true;
            Status = $"Connected to {SelectedPort}.";
        }
        catch (Exception ex) { Status = $"Connection failed: {ex.Message}"; }
    }

    private async Task RestoreSelectionAsync()
    {
        string? saved = await _settings.ReadSelectedPortAsync();
        if (saved is not null && PortNames.Contains(saved)) SelectedPort = saved;
    }
}
