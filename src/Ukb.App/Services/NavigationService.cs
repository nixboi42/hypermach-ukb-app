using Ukb.App.ViewModels;

namespace Ukb.App.Services;

public enum Destination { Launcher, Home, Sit, Sut, Results, Teams, Settings, Info }

public interface INavigationService
{
    Destination Current { get; }
    event Action<Destination>? Changed;
    bool Navigate(Destination destination);
}

public sealed class NavigationService : INavigationService
{
    private readonly IApplicationSessionCoordinator _sessions;
    public NavigationService(IApplicationSessionCoordinator sessions) => _sessions = sessions;
    public Destination Current { get; private set; } = Destination.Launcher;
    public event Action<Destination>? Changed;
    public bool Navigate(Destination destination)
    {
        if (!_sessions.CanNavigate(destination)) return false;
        Current = destination;
        Changed?.Invoke(destination);
        return true;
    }
}

public interface IApplicationSessionCoordinator : IAsyncDisposable
{
    string? SelectedPort { get; }
    string? ActiveTest { get; }
    bool IsActive { get; }
    void SelectPort(string port);
    bool CanNavigate(Destination destination);
    Task RunSitAsync(SitSessionViewModel owner, CancellationToken cancellationToken);
    Task RunSutAsync(SutSessionViewModel owner, CancellationToken cancellationToken);
    Task StopAsync();
}
