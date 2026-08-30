using Ukb.App.Services;

namespace Ukb.App.ViewModels;

public sealed class ShellViewModel : ViewModelBase
{
    private readonly INavigationService _navigation;
    private object _currentViewModel;
    public ShellViewModel(INavigationService navigation, LauncherViewModel launcher, HomeViewModel home,
        SitSessionViewModel sit, SutSessionViewModel sut, ResultsViewModel results, TeamViewModel teams, SettingsViewModel settings, InfoViewModel info)
    {
        _navigation = navigation;
        Launcher = launcher; Home = home; Sit = sit; Sut = sut; Results = results; Teams = teams; Settings = settings; Info = info;
        _currentViewModel = launcher;
        _navigation.Changed += OnChanged;
        HomeCommand = Go(Destination.Home); SitCommand = Go(Destination.Sit); SutCommand = Go(Destination.Sut);
        ResultsCommand = Go(Destination.Results); TeamsCommand = Go(Destination.Teams); SettingsCommand = Go(Destination.Settings); InfoCommand = Go(Destination.Info);
    }
    public LauncherViewModel Launcher { get; }
    public HomeViewModel Home { get; }
    public SitSessionViewModel Sit { get; }
    public SutSessionViewModel Sut { get; }
    public ResultsViewModel Results { get; }
    public TeamViewModel Teams { get; }
    public SettingsViewModel Settings { get; }
    public InfoViewModel Info { get; }
    public object CurrentViewModel { get => _currentViewModel; private set => Set(ref _currentViewModel, value); }
    public DelegateCommand HomeCommand { get; } public DelegateCommand SitCommand { get; } public DelegateCommand SutCommand { get; }
    public DelegateCommand ResultsCommand { get; } public DelegateCommand TeamsCommand { get; } public DelegateCommand SettingsCommand { get; } public DelegateCommand InfoCommand { get; }
    public bool IsHome => _navigation.Current==Destination.Home; public bool IsSit=>_navigation.Current==Destination.Sit; public bool IsSut=>_navigation.Current==Destination.Sut; public bool IsResults=>_navigation.Current==Destination.Results; public bool IsTeams=>_navigation.Current==Destination.Teams; public bool IsSettings=>_navigation.Current==Destination.Settings; public bool IsInfo=>_navigation.Current==Destination.Info;
    private DelegateCommand Go(Destination value) => new(() => _navigation.Navigate(value));
    private void OnChanged(Destination value){CurrentViewModel=value switch{Destination.Launcher=>Launcher,Destination.Home=>Home,Destination.Sit=>Sit,Destination.Sut=>Sut,Destination.Results=>Results,Destination.Teams=>Teams,Destination.Settings=>Settings,_=>Info};foreach(string property in new[]{nameof(IsHome),nameof(IsSit),nameof(IsSut),nameof(IsResults),nameof(IsTeams),nameof(IsSettings),nameof(IsInfo)})Raise(property);}
}
