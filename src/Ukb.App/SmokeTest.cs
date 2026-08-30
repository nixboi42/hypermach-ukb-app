using Ukb.App.Services;
using Ukb.Core.Platform;
using Ukb.Infrastructure.Storage;

namespace Ukb.App;

internal static class SmokeTest
{
    public static int Run()
    {
        string root=Path.Combine(Path.GetTempPath(),"ukb-smoke-"+Guid.NewGuid().ToString("N"));
        try{SmokePaths paths=new(root);paths.EnsureCreated();_=new JsonResultRepository(paths).List();_=new TeamRepository(paths).LoadAsync().GetAwaiter().GetResult();_=new NavigationService(new SmokeCoordinator());return 0;}
        catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        finally{if(Directory.Exists(root))Directory.Delete(root,true);}
    }
    private sealed class SmokePaths(string root):IAppPaths{public string ConfigurationDirectory=>Path.Combine(root,"config");public string DataDirectory=>Path.Combine(root,"data");public string CacheDirectory=>Path.Combine(root,"cache");public string TemporaryDirectory=>Path.Combine(root,"tmp");public string TestRunsDirectory=>Path.Combine(root,"data","Test");public void EnsureCreated(){Directory.CreateDirectory(ConfigurationDirectory);Directory.CreateDirectory(DataDirectory);Directory.CreateDirectory(CacheDirectory);Directory.CreateDirectory(TemporaryDirectory);Directory.CreateDirectory(TestRunsDirectory);}}
    private sealed class SmokeCoordinator:IApplicationSessionCoordinator{public string? SelectedPort=>null;public string? ActiveTest=>null;public bool IsActive=>false;public void SelectPort(string p){}public bool CanNavigate(Destination d)=>true;public Task RunSitAsync(ViewModels.SitSessionViewModel o,CancellationToken c)=>Task.CompletedTask;public Task RunSutAsync(ViewModels.SutSessionViewModel o,CancellationToken c)=>Task.CompletedTask;public Task StopAsync()=>Task.CompletedTask;public ValueTask DisposeAsync()=>ValueTask.CompletedTask;}
}
