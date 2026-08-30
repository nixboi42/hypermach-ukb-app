namespace Ukb.Core.Models;

public sealed class TeamModel
{
    public string TeamNo { get; set; } = string.Empty;
    public string TeamName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public double BasincReferans { get; set; }
    public double IrtifaReferans { get; set; }
    public List<PyroSample> UKBList { get; set; } = [];
    public List<PyroSample> DETAILS { get; set; } = [];
}

public sealed class TeamListModel
{
    public int LineNo { get; set; }
    public string TeamNo { get; set; } = string.Empty;
    public string TeamName { get; set; } = string.Empty;
}
