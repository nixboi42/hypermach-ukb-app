using Ukb.Core.Models;
using Ukb.Core.Platform;
using Ukb.Core.Protocol;

namespace Ukb.Core.Sessions;

public sealed class SutSession : IAsyncDisposable
{
    private readonly ISerialTransport _transport;
    private readonly UkbStreamFramer _framer = new(acceptTelemetry: false, acceptStatus: true);
    private readonly List<SutDetail> _details = [];
    private readonly List<PyroSample> _pyro = [];
    private readonly List<SutProgramEvent> _events = [];
    private readonly bool[] _programSeen = new bool[8];
    private int _statusMilliseconds;
    private int _pyroMilliseconds;
    private int _altitudeIndex;
    private double _lastAltitude;
    private readonly TimeProvider _timeProvider;

    public SutSession(ISerialTransport transport, TimeProvider? timeProvider = null) { _transport = transport; _timeProvider=timeProvider??TimeProvider.System; }
    public SessionState State { get; private set; } = SessionState.Idle;
    public SessionError? Error { get; private set; }
    public SutProgramEvent? FirstSeparation { get; private set; }
    public SutProgramEvent? SecondSeparation { get; private set; }
    public event Action<SessionState>? StateChanged;

    public async Task RunAsync(string portName, IReadOnlyList<ScenarioSample> scenario, string resistance,
        byte resistanceValue, TimeSpan interval, CancellationToken cancellationToken)
    {
        using CancellationTokenSource receiveStop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task? receiveTask = null;
        try
        {
            SetState(SessionState.Opening);
            await _transport.OpenAsync(portName, UkbProtocol.SerialBaudRate, cancellationToken);
            SetState(SessionState.Initializing);
            if (resistance != "0")
            {
                await _transport.WriteAsync(UkbCommands.Resistance(resistance, resistanceValue), cancellationToken);
                await Task.Delay(TimeSpan.FromSeconds(1), _timeProvider, cancellationToken);
            }
            await _transport.WriteAsync(UkbCommands.StartSut.ToArray(), cancellationToken);
            SetState(SessionState.Running);
            receiveTask = ReceiveAsync(receiveStop.Token);
            foreach (ScenarioSample sample in scenario)
            {
                cancellationToken.ThrowIfCancellationRequested();
                _lastAltitude = sample.Altitude;
                _altitudeIndex++;
                await _transport.WriteAsync(UkbFrameCodec.EncodeScenario(sample), cancellationToken);
                await Task.Delay(interval, _timeProvider, cancellationToken);
                if (State == SessionState.Faulted) break;
            }
            if (State != SessionState.Faulted)
            {
                SetState(SessionState.Completing);
                await _transport.WriteAsync(UkbCommands.SecondaryTest.ToArray(), cancellationToken);
                SetState(SessionState.Completed);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { SetState(SessionState.Cancelled); }
        catch (Exception ex) { Error = new(null, ex.Message, ex); SetState(SessionState.Faulted); }
        finally
        {
            receiveStop.Cancel();
            if (receiveTask is not null) try { await receiveTask; } catch (OperationCanceledException) { }
            await _transport.CloseAsync(CancellationToken.None);
        }
    }

    public SutSnapshot Snapshot() => new(_details.ToArray(), _pyro.ToArray(), _events.ToArray(), FirstSeparation, SecondSeparation);

    private async Task ReceiveAsync(CancellationToken cancellationToken)
    {
        await foreach (ReadOnlyMemory<byte> chunk in _transport.ReadAllAsync(cancellationToken))
            foreach (UkbFrame frame in _framer.Append(chunk.Span)) Process(frame);
    }

    private void Process(UkbFrame frame)
    {
        if (frame.Kind == UkbFrameKind.Emergency)
        {
            Error = new(frame.Bytes[1], UkbFrameCodec.EmergencyMessage(frame.Bytes[1]));
            SetState(SessionState.Faulted);
        }
        else if (frame.Kind == UkbFrameKind.Pyro)
        {
            _pyroMilliseconds += 10;
            PyroMeasurements value = UkbFrameCodec.ParsePyro(frame.Bytes);
            string time = _pyroMilliseconds.ToString();
            _pyro.Add(new(value.Pyro1Voltage, time, 0, "Yok"));
            _pyro.Add(new(value.Pyro2Voltage, time, 1, "Yok"));
            _pyro.Add(new(value.Pyro1Current, time, 2, "Yok"));
            _pyro.Add(new(value.Pyro2Current, time, 3, "Yok"));
            if (value.Pyro1Voltage > 1 && FirstSeparation is null) FirstSeparation = new(10, _altitudeIndex - 1, _lastAltitude);
            if (value.Pyro2Voltage > 1 && SecondSeparation is null) SecondSeparation = new(11, _altitudeIndex - 1, _lastAltitude);
        }
        else if (frame.Kind == UkbFrameKind.SutStatus)
        {
            _statusMilliseconds += 100;
            string time = _statusMilliseconds.ToString();
            byte status = frame.Bytes[1];
            for (int bit = 0; bit < 8; bit++)
            {
                bool active = (status & (1 << bit)) != 0;
                if (!_programSeen[bit]) _details.Add(new() { Type = bit + 1, Time = time, Value = active ? 1 : 0 });
                if (!active || _programSeen[bit]) continue;
                _programSeen[bit] = true;
                _events.Add(new(bit + 1, _altitudeIndex - 1, _lastAltitude));
            }
        }
    }

    private void SetState(SessionState state) { State = state; StateChanged?.Invoke(state); }
    public async ValueTask DisposeAsync() { await _transport.DisposeAsync(); if(State is not (SessionState.Completed or SessionState.Cancelled or SessionState.Faulted))SetState(SessionState.Disposed); }
}
