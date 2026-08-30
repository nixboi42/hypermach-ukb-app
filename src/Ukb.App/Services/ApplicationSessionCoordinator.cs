using Ukb.App.ViewModels;
using Ukb.Core.Platform;
using Ukb.Core.Sessions;
using Ukb.Core.Protocol;

namespace Ukb.App.Services;

public sealed class ApplicationSessionCoordinator(Func<ISerialTransport> transportFactory) : IApplicationSessionCoordinator
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private CancellationTokenSource? _activeCancellation;
    private IAsyncDisposable? _activeSession;
    public string? SelectedPort { get; private set; }
    public string? ActiveTest { get; private set; }
    public bool IsActive => _activeCancellation is not null;
    public void SelectPort(string port)
    {
        if (IsActive) throw new InvalidOperationException("An active test is using the selected device.");
        SelectedPort = port;
    }

    public bool CanNavigate(Destination destination) => !IsActive || destination is Destination.Sit or Destination.Sut;

    public async Task RunSitAsync(SitSessionViewModel owner, CancellationToken cancellationToken)
    {
        string port = SelectedPort ?? throw new InvalidOperationException("Select and connect a serial device first.");
        await BeginAsync("SIT", cancellationToken);
        SitSession session = new(transportFactory(), owner.Limits);
        _activeSession = session;
        owner.Attach(session);
        try { await session.RunAsync(port, _activeCancellation!.Token); }
        finally { await EndAsync(); }
    }

    public async Task RunSutAsync(SutSessionViewModel owner, CancellationToken cancellationToken)
    {
        string port = SelectedPort ?? throw new InvalidOperationException("Select and connect a serial device first.");
        await BeginAsync("SUT", cancellationToken);
        SutSession session = new(transportFactory());
        _activeSession = session;
        owner.Attach(session);
        try { await session.RunAsync(port, owner.Scenario, owner.Resistance, owner.ResistanceValue, TimeSpan.FromMilliseconds(UkbProtocol.SutCadenceMilliseconds), _activeCancellation!.Token); }
        finally { await EndAsync(); }
    }

    private async Task BeginAsync(string kind, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        if (_activeCancellation is not null) { _gate.Release(); throw new InvalidOperationException("Another hardware test is already active."); }
        ActiveTest = kind;
        _activeCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    }

    private async Task EndAsync()
    {
        if (_activeSession is not null) await _activeSession.DisposeAsync();
        _activeSession = null;
        _activeCancellation?.Dispose();
        _activeCancellation = null;
        ActiveTest = null;
        _gate.Release();
    }

    public Task StopAsync() { _activeCancellation?.Cancel(); return Task.CompletedTask; }
    public async ValueTask DisposeAsync() => await StopAsync();
}
