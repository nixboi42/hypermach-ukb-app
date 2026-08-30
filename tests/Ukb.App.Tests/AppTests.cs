using Ukb.App.Charts;
using Ukb.App.Services;
using Ukb.App.ViewModels;
using Ukb.Core.Models;
using Ukb.Core.Platform;
using Ukb.Infrastructure.Storage;
using Xunit;

public sealed class AppTests:IDisposable
{
    private readonly string _root=Path.Combine(Path.GetTempPath(),"ukb-app-tests-"+Guid.NewGuid().ToString("N"));private readonly TestPaths _paths;
    public AppTests(){_paths=new(_root);_paths.EnsureCreated();}
    [Fact] public void NavigationChangesDestination(){StubCoordinator c=new();NavigationService n=new(c);Assert.True(n.Navigate(Destination.Sit));Assert.Equal(Destination.Sit,n.Current);}
    [Fact] public void NavigationIsBlockedDuringHardwareRun(){StubCoordinator c=new(){Active=true};NavigationService n=new(c);Assert.False(n.Navigate(Destination.Settings));}
    [Fact] public void PopupRowsPreserveOrderAndClassifyErrors(){PyroTable t=PyroTableFactory.Create([new(1,"100",0,"Yok"),new(2,"200",0,"Var"),new(9,"300",1,"Var")],0);Assert.Equal([1d,2d],t.Rows.Select(x=>x.Value));Assert.False(t.Rows[0].HasError);Assert.True(t.Rows[1].HasError);Assert.Equal("Hata Oranı: 50.00%",t.ErrorRateText);}
    [Fact] public void SitReplayBuildsPresentationWithoutCoordinatorRun(){StubCoordinator c=new();SitSessionViewModel vm=new(c,new(_paths),()=>null,new StubDialogs());vm.LoadReplay(new(){TeamNo="1",TeamName="A",UKBList=[new(10,"100",0,"Yok"),new(20,"100",1,"Var")],DETAILS=[new(1,"10",0,"Yok")]});Assert.Equal("Replay",vm.Mode);Assert.Single(vm.Telemetry);Assert.False(vm.Indicators[1].Active);Assert.Equal(0,c.RunCount);}
    [Fact] public void SutReplayBuildsEventsWithoutCoordinatorRun(){StubCoordinator c=new();SutSessionViewModel vm=new(c,new StubDialogs(),new(),new(_paths),()=>null);vm.LoadReplay(new(){TeamNo="1",TeamName="A",Prog1Zaman=10,Prog1Irtifa=100,DETAILS2=[new(1,"10",0,"Yok")]});Assert.Equal("Replay",vm.Mode);Assert.Single(vm.Events);Assert.Equal(0,c.RunCount);}
    [Fact] public void SitChartDescriptorUsesHundredSamplesPerSecondAndTwoPyroLines(){var x=ChartSeriesFactory.Sit([new(12,"10",0,"Yok"),new(13,"10",1,"Yok")]);Assert.Single(x);Assert.Equal(new ChartPoint(0,12),x[0].Points[0]);Assert.Single(x[0].AdditionalLines!);}
    [Fact] public void SutDescriptorsExposeFiveSurfacesAndEventSection(){var x=ChartSeriesFactory.Sut([new(0,12,34,1,2,3,4,5,6)],[new(1,0,12)]);Assert.Equal(5,x.Count);Assert.Single(x[0].Sections!);}
    [Fact] public void LocalizationContainsKeyOperationalResources(){string[] required=["NavHome","NavSit","NavSut","NavResults","NavSettings","Start","Stop","Delete","SaveSettings","CreateTeam","Yes","No","Cancel"];foreach(string key in required){Assert.Contains(key,LocalizationService.Keys);Assert.NotEqual(key,LocalizationService.Get(key,new("tr-TR")));Assert.NotEmpty(LocalizationService.Get(key,new("en-US")));}}
    public void Dispose(){if(Directory.Exists(_root))Directory.Delete(_root,true);}
}
file sealed class StubCoordinator:IApplicationSessionCoordinator{public bool Active;public int RunCount;public string? SelectedPort=>"fake";public string? ActiveTest=>Active?"SIT":null;public bool IsActive=>Active;public void SelectPort(string p){}public bool CanNavigate(Destination d)=>!Active||d is Destination.Sit or Destination.Sut;public Task RunSitAsync(SitSessionViewModel o,CancellationToken c){RunCount++;return Task.CompletedTask;}public Task RunSutAsync(SutSessionViewModel o,CancellationToken c){RunCount++;return Task.CompletedTask;}public Task StopAsync(){Active=false;return Task.CompletedTask;}public ValueTask DisposeAsync()=>ValueTask.CompletedTask;}
file sealed class StubDialogs:IDialogService{public Task<DialogChoice> ConfirmAsync(string t,string m,bool c=true)=>Task.FromResult(DialogChoice.Yes);public Task<string?> OpenFileAsync(string t,params string[] p)=>Task.FromResult<string?>(null);public Task<string?> SaveFileAsync(string t,string n,string e)=>Task.FromResult<string?>(null);public Task<string?> SelectFolderAsync(string t)=>Task.FromResult<string?>(null);public Task ShowPyroAsync(PyroTable t)=>Task.CompletedTask;}
sealed class TestPaths(string root):IAppPaths{public string ConfigurationDirectory=>Path.Combine(root,"config");public string DataDirectory=>Path.Combine(root,"data");public string CacheDirectory=>Path.Combine(root,"cache");public string TemporaryDirectory=>Path.Combine(root,"tmp");public string TestRunsDirectory=>Path.Combine(root,"data","Test");public void EnsureCreated(){Directory.CreateDirectory(ConfigurationDirectory);Directory.CreateDirectory(DataDirectory);Directory.CreateDirectory(CacheDirectory);Directory.CreateDirectory(TemporaryDirectory);Directory.CreateDirectory(TestRunsDirectory);}}
