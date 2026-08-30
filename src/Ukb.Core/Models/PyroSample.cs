using System.Text.Json.Serialization;

namespace Ukb.Core.Models;

public sealed record PyroSample(double Value, string Time, int Type, [property: JsonPropertyName("Hata")] string Error);

public sealed record PyroMeasurements(
    double Pyro1Voltage,
    double Pyro2Voltage,
    double Pyro1Current,
    double Pyro2Current);
