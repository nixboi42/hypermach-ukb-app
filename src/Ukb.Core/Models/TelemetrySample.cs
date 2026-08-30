namespace Ukb.Core.Models;

public sealed record TelemetrySample(
    double Time,
    double Altitude,
    double Pressure,
    double AngleX,
    double AngleY,
    double AngleZ,
    double AccelerationX,
    double AccelerationY,
    double AccelerationZ);

public sealed class TeamResult
{
    public string TeamNo { get; set; } = string.Empty;
    public string TeamName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public double BasincReferans { get; set; }
    public double IrtifaReferans { get; set; }
    public List<PyroSample> UKBList { get; set; } = [];
    public List<PyroSample> DETAILS { get; set; } = [];
}

public sealed class SutDetail
{
    public int Type { get; set; }
    public string Time { get; set; } = string.Empty;
    public int Value { get; set; }
}

public sealed class SutResult
{
    public string HataMesaj { get; set; } = string.Empty;
    public string TeamNo { get; set; } = string.Empty;
    public string TeamName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public int FileNo { get; set; }
    public double Prog1Zaman { get; set; }
    public double Prog1Irtifa { get; set; }
    public double Prog2Zaman { get; set; }
    public double Prog2Irtifa { get; set; }
    public double Prog3Zaman { get; set; }
    public double Prog3Irtifa { get; set; }
    public double Prog4Zaman { get; set; }
    public double Prog4Irtifa { get; set; }
    public double Prog5Zaman { get; set; }
    public double Prog5Irtifa { get; set; }
    public double Prog6Zaman { get; set; }
    public double Prog6Irtifa { get; set; }
    public double Prog7Zaman { get; set; }
    public double Prog7Irtifa { get; set; }
    public double Prog8Zaman { get; set; }
    public double Prog8Irtifa { get; set; }
    public double Prog10Zaman { get; set; }
    public double Prog10Irtifa { get; set; }
    public int Prog11Zaman { get; set; }
    public double Prog11Irtifa { get; set; }
    public List<SutDetail> DETAILS { get; set; } = [];
    public List<PyroSample> DETAILS2 { get; set; } = [];
    public List<PyroSample>? DETAILS3 { get; set; }
}

public sealed record ScenarioSample(
    double Time,
    double Altitude,
    double Pressure,
    double AngleX,
    double AngleY,
    double AngleZ,
    double AccelerationX,
    double AccelerationY,
    double AccelerationZ);
