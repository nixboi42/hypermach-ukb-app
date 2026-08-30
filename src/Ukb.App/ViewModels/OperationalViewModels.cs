using System.Collections.ObjectModel;
using Avalonia.Threading;
using Ukb.App.Charts;
using Ukb.App.Services;
using Ukb.Core.Models;
using Ukb.Core.Sessions;
using Ukb.Infrastructure.Storage;

namespace Ukb.App.ViewModels;

public sealed class StatusIndicator(string name, string description, Func<Task>? open = null) : ViewModelBase
{
    private bool _active;
    public string Name { get; } = name;
    public string Description { get; } = description;
    public bool Active { get => _active; set => Set(ref _active, value); }
    public AsyncDelegateCommand? OpenCommand { get; } = open is null ? null : new(open);
}

public sealed record PyroRow(double Value,string Time,string Error,bool HasError);
public sealed record PyroTable(string Title,string ErrorRateText,IReadOnlyList<PyroRow> Rows);
public static class PyroTableFactory
{
    private static readonly string[] Titles=["İRTİFA DEĞERLERİ","BASINÇ DEĞERLERİ","İVME X DEĞERLERİ","İVME Y DEĞERLERİ","İVME Z DEĞERLERİ","AÇI X DEĞERLERİ","AÇI Y DEĞERLERİ","AÇI Z DEĞERLERİ"];
    public static PyroTable Create(IEnumerable<PyroSample> values,int type){PyroRow[] rows=values.Where(x=>x.Type==type).Select(x=>new PyroRow(x.Value,x.Time,x.Error,x.Error=="Var")).ToArray();double rate=rows.Length==0?0:rows.Count(x=>x.HasError)*100d/rows.Length;return new(Titles[type],"Hata Oranı: "+rate.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)+"%",rows);}
}

public sealed class SitSessionViewModel : ViewModelBase
{
    private readonly IApplicationSessionCoordinator _coordinator;
    private readonly JsonResultRepository _results;
    private readonly Func<TeamModel?> _selectedTeam;
    private readonly IDialogService _dialogs;
    private CancellationTokenSource? _cancellation;
    private SitSession? _session;
    private string _state = "Idle", _error = "", _mode = "Live";
    private double _progress;
    private bool _completed;
    public SitSessionViewModel(IApplicationSessionCoordinator coordinator, JsonResultRepository results, Func<TeamModel?> selectedTeam, IDialogService dialogs)
    {
        _coordinator = coordinator; _results = results; _selectedTeam = selectedTeam; _dialogs=dialogs;
        StartCommand = new(StartAsync, () => IsLive && _cancellation is null);
        StopCommand = new(StopAsync, () => IsLive && _cancellation is not null);
        Indicators = new(StatusNames.Select((x, i) => new StatusIndicator(x, $"SIT measurement channel {i + 1}",()=>_dialogs.ShowPyroAsync(PyroTableFactory.Create(_session?.Snapshot().Details??[],i)))));
    }
    private static readonly string[] StatusNames = ["Altitude", "Pressure", "Acceleration X", "Acceleration Y", "Acceleration Z", "Angle X", "Angle Y", "Angle Z"];
    public SitLimits Limits { get; set; } = new(-1000, 100000, 0, 200000, -100, 100, -180, 180);
    public ObservableCollection<TelemetrySample> Telemetry { get; } = [];
    public ObservableCollection<PyroSample> Pyro { get; } = [];
    public ObservableCollection<StatusIndicator> Indicators { get; }
    public ObservableCollection<ChartSeriesDescriptor> Charts { get; } = [];
    public AsyncDelegateCommand StartCommand { get; }
    public AsyncDelegateCommand StopCommand { get; }
    public string State { get => _state; private set => Set(ref _state, value); }
    public string Error { get => _error; private set => Set(ref _error, value); }
    public string Mode { get => _mode; private set { if (Set(ref _mode, value)) Raise(nameof(IsLive)); } }
    public bool IsLive => Mode == "Live";
    public double Progress { get => _progress; private set => Set(ref _progress, value); }
    public void Attach(SitSession session) { _session = session; session.StateChanged += OnState; }
    private async Task StartAsync()
    {
        Mode = "Live"; _completed=false; _cancellation = new(); CommandsChanged();
        try { await _coordinator.RunSitAsync(this, _cancellation.Token); if (_completed) await PersistAsync(); }
        catch (Exception ex) { Error = ex.Message; State = "Faulted"; }
        finally { Refresh(); _cancellation.Dispose(); _cancellation = null; CommandsChanged(); }
    }
    private async Task StopAsync()
    {
        if(await _dialogs.ConfirmAsync("Finish SIT","Finish the active SIT run?",true)!=DialogChoice.Yes)return;
        if (_session?.State == SessionState.Running) await _session.CompleteAsync(CancellationToken.None);
        else { _cancellation?.Cancel(); await _coordinator.StopAsync(); }
    }
    private void OnState(SessionState state) { if(state==SessionState.Completed)_completed=true; Dispatcher.UIThread.Post(() => { State = state.ToString(); Refresh(); }); }
    private void Refresh()
    {
        if (_session is null) return; SitSnapshot snapshot = _session.Snapshot();
        Telemetry.ReplaceWith(snapshot.Telemetry.TakeLast(300)); Pyro.ReplaceWith(snapshot.Measurements.TakeLast(100));
        Charts.ReplaceWith(ChartSeriesFactory.Sit(snapshot.Measurements));
        for (int i = 0; i < 8; i++) Indicators[i].Active = snapshot.ErrorCounts[i] == 0;
        Progress = Math.Min(100, snapshot.Telemetry.Count / 10d); Error = _session.Error?.Message ?? Error;
    }
    private async Task PersistAsync()
    {
        SitSnapshot snapshot = _session!.Snapshot(); if (snapshot.Telemetry.Count == 0) return;
        TeamModel team = _selectedTeam() ?? UnknownTeam();
        await _results.SaveSitAsync(ResultFactory.CreateSit(snapshot,team), DateTime.Now, default);
    }
    public void LoadReplay(TeamResult result)
    {
        Mode="Replay"; State=$"Replay · {result.TeamNo} · {result.TeamName}"; Error="";
        List<TelemetrySample> samples=[];
        foreach (var group in result.UKBList.GroupBy(x=>x.Time)) { double V(int type)=>group.FirstOrDefault(x=>x.Type==type)?.Value??0; _=double.TryParse(group.Key,out double t); samples.Add(new(t,V(0),V(1),V(5),V(6),V(7),V(2),V(3),V(4))); }
        Telemetry.ReplaceWith(samples); Pyro.ReplaceWith(result.DETAILS); Charts.ReplaceWith(ChartSeriesFactory.Sit(result.DETAILS));
        for(int i=0;i<8;i++) Indicators[i].Active=!result.UKBList.Any(x=>x.Type==i&&x.Error=="Var"); Progress=100; CommandsChanged();
    }
    private void CommandsChanged() { StartCommand.RaiseCanExecuteChanged(); StopCommand.RaiseCanExecuteChanged(); }
    private static TeamModel UnknownTeam()=>new(){TeamNo="UNKNOWN",TeamName="Unknown",CategoryName="Unknown"};
}

public sealed class SutSessionViewModel : ViewModelBase
{
    private readonly IApplicationSessionCoordinator _coordinator;
    private readonly IDialogService _dialogs;
    private readonly ScenarioWorkbookService _workbooks;
    private readonly JsonResultRepository _results;
    private readonly Func<TeamModel?> _selectedTeam;
    private CancellationTokenSource? _cancellation;
    private SutSession? _session;
    private string _state="Load a scenario workbook.", _mode="Live";
    private double _progress;
    private bool _completed;
    private bool _faulted;
    public SutSessionViewModel(IApplicationSessionCoordinator coordinator, IDialogService dialogs, ScenarioWorkbookService workbooks, JsonResultRepository results, Func<TeamModel?> selectedTeam)
    {
        _coordinator=coordinator; _dialogs=dialogs; _workbooks=workbooks; _results=results; _selectedTeam=selectedTeam;
        LoadScenarioCommand=new(LoadScenarioAsync,()=>IsLive&&_cancellation is null); StartCommand=new(StartAsync,()=>IsLive&&Scenario.Count>0&&_cancellation is null); StopCommand=new(StopAsync,()=>IsLive&&_cancellation is not null);
        Programs=new(StatusLabels.Select(x=>new StatusIndicator(x,x)));
    }
    private static readonly string[] StatusLabels=["Launch","Burnout","Altitude threshold","Attitude","Descent","Drogue","Main altitude","Main parachute"];
    public IReadOnlyList<ScenarioSample> Scenario { get; private set; }=[];
    public string Resistance { get; set; }="0";
    public byte ResistanceValue { get; set; }
    public ObservableCollection<ScenarioSample> ScenarioPreview { get; }=[];
    public ObservableCollection<SutProgramEvent> Events { get; }=[];
    public ObservableCollection<PyroSample> Pyro { get; }=[];
    public ObservableCollection<StatusIndicator> Programs { get; }
    public ObservableCollection<ChartSeriesDescriptor> Charts { get; }=[];
    public AsyncDelegateCommand StartCommand { get; }
    public AsyncDelegateCommand StopCommand { get; }
    public AsyncDelegateCommand LoadScenarioCommand { get; }
    public string State { get=>_state; private set=>Set(ref _state,value); }
    public string Mode { get=>_mode; private set { if(Set(ref _mode,value)) Raise(nameof(IsLive)); } }
    public bool IsLive=>Mode=="Live";
    public double Progress { get=>_progress; private set=>Set(ref _progress,value); }
    public void LoadScenario(ScenarioWorkbook workbook) { Mode="Live"; Scenario=workbook.Samples; ScenarioPreview.ReplaceWith(Scenario.Take(250)); Charts.ReplaceWith(ChartSeriesFactory.Sut(Scenario,[])); State=$"{Scenario.Count} scenario samples loaded."; CommandsChanged(); }
    public void Attach(SutSession session){_session=session;session.StateChanged+=OnState;}
    private async Task LoadScenarioAsync(){string? path=await _dialogs.OpenFileAsync("Open scenario workbook","*.xlsx","*.xls");if(path is null)return;try{LoadScenario(_workbooks.Read(path));}catch(Exception ex){State=$"Scenario could not be loaded: {ex.Message}";}}
    private async Task StartAsync(){Mode="Live";_completed=false;_faulted=false;_cancellation=new();CommandsChanged();try{await _coordinator.RunSutAsync(this,_cancellation.Token);if(_completed||_faulted)await PersistAsync();}catch(Exception ex){State=ex.Message;}finally{Refresh();_cancellation.Dispose();_cancellation=null;CommandsChanged();}}
    private async Task StopAsync(){if(await _dialogs.ConfirmAsync("Cancel SUT","Cancel the active SUT run? No successful result will be saved.",true)!=DialogChoice.Yes)return;_cancellation?.Cancel();await _coordinator.StopAsync();}
    private void OnState(SessionState state){if(state==SessionState.Completed)_completed=true;if(state==SessionState.Faulted)_faulted=true;Dispatcher.UIThread.Post(()=>{State=state.ToString();Refresh();});}
    private void Refresh(){if(_session is null)return;SutSnapshot s=_session.Snapshot();Events.ReplaceWith(s.ProgramEvents);Charts.ReplaceWith(ChartSeriesFactory.Sut(Scenario,s.ProgramEvents,s.PyroDetails));Pyro.ReplaceWith(s.PyroDetails.TakeLast(100));for(int i=0;i<8;i++)Programs[i].Active=s.ProgramEvents.Any(x=>x.Program==i+1);Progress=Scenario.Count==0?0:Math.Min(100,s.StatusDetails.Count*100d/Scenario.Count);if(_session.Error is not null)State=_session.Error.Message;}
    private async Task PersistAsync(){SutSnapshot s=_session!.Snapshot();if(Scenario.Count==0)return;TeamModel team=_selectedTeam()??new(){TeamNo="UNKNOWN",TeamName="Unknown",CategoryName="Unknown"};await _results.SaveSutAsync(ResultFactory.CreateSut(s,team,error:_session.Error?.Message??""),DateTime.Now,default);}
    public void LoadReplay(SutResult r){Mode="Replay";State=$"Replay · {r.TeamNo} · {r.TeamName}";Scenario=[];ScenarioPreview.Clear();Pyro.ReplaceWith(r.DETAILS2);Events.Clear();double[] t=[r.Prog1Zaman,r.Prog2Zaman,r.Prog3Zaman,r.Prog4Zaman,r.Prog5Zaman,r.Prog6Zaman,r.Prog7Zaman,r.Prog8Zaman,r.Prog10Zaman,r.Prog11Zaman];double[] a=[r.Prog1Irtifa,r.Prog2Irtifa,r.Prog3Irtifa,r.Prog4Irtifa,r.Prog5Irtifa,r.Prog6Irtifa,r.Prog7Irtifa,r.Prog8Irtifa,r.Prog10Irtifa,r.Prog11Irtifa];int[] p=[1,2,3,4,5,6,7,8,10,11];for(int i=0;i<p.Length;i++)if(t[i]!=0||a[i]!=0)Events.Add(new(p[i],(int)t[i],a[i]));for(int i=0;i<8;i++)Programs[i].Active=Events.Any(x=>x.Program==i+1);Charts.ReplaceWith(ChartSeriesFactory.Sut([],Events.ToArray(),r.DETAILS2));Progress=100;CommandsChanged();}
    private void CommandsChanged(){StartCommand.RaiseCanExecuteChanged();StopCommand.RaiseCanExecuteChanged();LoadScenarioCommand.RaiseCanExecuteChanged();}
}

internal static class ObservableCollectionExtensions
{
    public static void ReplaceWith<T>(this ObservableCollection<T> target,IEnumerable<T> values){target.Clear();foreach(T value in values)target.Add(value);}
}
