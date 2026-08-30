using Ukb.Core.Models;
using Ukb.Core.Platform;
using Ukb.Core.Protocol;

namespace Ukb.Core.Sessions;

public sealed class SitSession : IAsyncDisposable
{
    private readonly ISerialTransport _transport;
    private readonly SitLimits _limits;
    private readonly UkbStreamFramer _framer = new(acceptTelemetry: true, acceptStatus: false);
    private readonly List<TelemetrySample> _telemetry = [];
    private readonly List<PyroSample> _details = [];
    private readonly List<PyroSample> _measurements = [];
    private readonly int[] _errors = new int[8];
    private int _telemetryMilliseconds;
    private int _pyroMilliseconds;
    private CancellationTokenSource? _runCancellation;

    public SitSession(ISerialTransport transport, SitLimits limits) { _transport = transport; _limits = limits; }
    public SessionState State { get; private set; } = SessionState.Idle;
    public SessionError? Error { get; private set; }
    public event Action<SessionState>? StateChanged;

    public async Task RunAsync(string portName, CancellationToken cancellationToken)
    {
        using CancellationTokenSource runCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _runCancellation = runCancellation;
        try
        {
            SetState(SessionState.Opening);
            await _transport.OpenAsync(portName, UkbProtocol.SerialBaudRate, runCancellation.Token);
            SetState(SessionState.Initializing);
            await _transport.WriteAsync(UkbCommands.StartSit.ToArray(), runCancellation.Token);
            SetState(SessionState.Running);
            await foreach (ReadOnlyMemory<byte> chunk in _transport.ReadAllAsync(runCancellation.Token))
            {
                foreach (UkbFrame frame in _framer.Append(chunk.Span)) Process(frame);
                if (State == SessionState.Faulted) break;
            }
        }
        catch (OperationCanceledException) when (runCancellation.IsCancellationRequested)
        { if (State != SessionState.Completed) SetState(cancellationToken.IsCancellationRequested ? SessionState.Cancelled : SessionState.Completed); }
        catch (Exception ex) { Error = new(null, ex.Message, ex); SetState(SessionState.Faulted); }
        finally { _runCancellation = null; await _transport.CloseAsync(CancellationToken.None); }
    }

    public async Task CompleteAsync(CancellationToken cancellationToken)
    {
        if (State is not SessionState.Running) return;
        SetState(SessionState.Completing);
        await _transport.WriteAsync(UkbCommands.SecondaryTest.ToArray(), cancellationToken);
        await _transport.CloseAsync(cancellationToken);
        SetState(SessionState.Completed);
        _runCancellation?.Cancel();
    }

    public SitSnapshot Snapshot() => new(_telemetry.ToArray(), _details.ToArray(), _measurements.ToArray(), _errors.ToArray());

    private void Process(UkbFrame frame)
    {
        if (frame.Kind == UkbFrameKind.Emergency)
        {
            Error = new(frame.Bytes[1], UkbFrameCodec.EmergencyMessage(frame.Bytes[1]));
            SetState(SessionState.Faulted);
            return;
        }
        if (frame.Kind == UkbFrameKind.Pyro)
        {
            _pyroMilliseconds += 10;
            PyroMeasurements value = UkbFrameCodec.ParsePyro(frame.Bytes);
            _measurements.Add(new(value.Pyro1Voltage, _pyroMilliseconds.ToString(), 0, "Yok"));
            _measurements.Add(new(value.Pyro2Voltage, _pyroMilliseconds.ToString(), 1, "Yok"));
            return;
        }
        if (frame.Kind != UkbFrameKind.SitTelemetry) return;
        _telemetryMilliseconds += 100;
        TelemetrySample sample = UkbFrameCodec.ParseSitTelemetry(frame.Bytes, _telemetryMilliseconds);
        _telemetry.Add(sample);
        double[] values = [sample.Altitude, sample.Pressure, sample.AccelerationX, sample.AccelerationY,
            sample.AccelerationZ, sample.AngleX, sample.AngleY, sample.AngleZ];
        foreach ((bool outOfRange, int type) in _limits.Evaluate(sample))
        {
            if (outOfRange) _errors[type]++;
            _details.Add(new(Math.Round(values[type], 2), _telemetryMilliseconds.ToString(), type, outOfRange ? "Var" : "Yok"));
        }
    }

    private void SetState(SessionState state) { State = state; StateChanged?.Invoke(state); }
    public async ValueTask DisposeAsync() { await _transport.DisposeAsync(); if(State is not (SessionState.Completed or SessionState.Cancelled or SessionState.Faulted))SetState(SessionState.Disposed); }
}
