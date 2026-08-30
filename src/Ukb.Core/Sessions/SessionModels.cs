using Ukb.Core.Models;
using Ukb.Core.Protocol;

namespace Ukb.Core.Sessions;

public enum SessionState { Idle, Opening, Initializing, Running, Completing, Completed, Cancelled, Faulted, Disposed }

public sealed record SessionError(byte? DeviceCode, string Message, Exception? Exception = null);

public sealed record SitLimits(double AltitudeMin, double AltitudeMax, double PressureMin, double PressureMax,
    double AccelerationMin, double AccelerationMax, double AngleMin, double AngleMax)
{
    public (bool OutOfRange, int Type)[] Evaluate(TelemetrySample sample)
    {
        double[] values = [sample.Altitude, sample.Pressure, sample.AccelerationX, sample.AccelerationY,
            sample.AccelerationZ, sample.AngleX, sample.AngleY, sample.AngleZ];
        double[] minima = [AltitudeMin, PressureMin, AccelerationMin, AccelerationMin, AccelerationMin, AngleMin, AngleMin, AngleMin];
        double[] maxima = [AltitudeMax, PressureMax, AccelerationMax, AccelerationMax, AccelerationMax, AngleMax, AngleMax, AngleMax];
        return values.Select((value, index) => (value < minima[index] || value > maxima[index], index)).ToArray();
    }
}

public sealed record SitSnapshot(IReadOnlyList<TelemetrySample> Telemetry, IReadOnlyList<PyroSample> Details,
    IReadOnlyList<PyroSample> Measurements, IReadOnlyList<int> ErrorCounts);

public sealed record SutProgramEvent(int Program, int TimeIndex, double Altitude);

public sealed record SutSnapshot(IReadOnlyList<SutDetail> StatusDetails, IReadOnlyList<PyroSample> PyroDetails,
    IReadOnlyList<SutProgramEvent> ProgramEvents, SutProgramEvent? FirstSeparation, SutProgramEvent? SecondSeparation);
