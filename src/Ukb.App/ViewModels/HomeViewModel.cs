using Ukb.App.Services;
using Ukb.Core.Protocol;

namespace Ukb.App.ViewModels;

public sealed class HomeViewModel : ViewModelBase
{
    private string _testType = "SIT";
    private string _resistance = "0";
    public HomeViewModel(INavigationService navigation)
    {
        StartCommand = new(() => navigation.Navigate(TestType == "SIT" ? Destination.Sit : Destination.Sut));
    }
    public IReadOnlyList<string> TestTypes { get; } = ["SIT", "SUT"];
    public IReadOnlyList<string> Resistances { get; } = ["0", "1", "2.2", "3.3", "4.7", "10"];
    public string TestType { get => _testType; set => Set(ref _testType, value); }
    public string Resistance { get => _resistance; set => Set(ref _resistance, value); }
    public DelegateCommand StartCommand { get; }
    public string CommandDescription => TestType == "SIT" ? Convert.ToHexString(UkbCommands.DashboardSit) : Convert.ToHexString(UkbCommands.DashboardSut);
}
