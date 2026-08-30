using Ukb.Core.Models;
using Ukb.Core.Sessions;

namespace Ukb.App.Charts;

public sealed record ChartPoint(double X, double Y);
public sealed record ChartSection(double Start, double End, string Label);
public sealed record ChartSeriesDescriptor(string Name, string Unit, IReadOnlyList<ChartPoint> Points,
    IReadOnlyList<ChartSection>? Sections = null, IReadOnlyList<ChartLine>? AdditionalLines = null, double? MinimumY = null, double? MaximumY = null);
public sealed record ChartLine(string Name,IReadOnlyList<ChartPoint> Points);

public static class ChartSeriesFactory
{
    public static IReadOnlyList<ChartSeriesDescriptor> Sit(IReadOnlyList<PyroSample> samples)
    {
        ChartPoint[] p1=samples.Where(x=>x.Type==0).Select((x,i)=>new ChartPoint(i/100d,x.Value)).ToArray();ChartPoint[] p2=samples.Where(x=>x.Type==1).Select((x,i)=>new ChartPoint(i/100d,x.Value)).ToArray();double max=Math.Max(p1.Select(x=>x.Y).DefaultIfEmpty().Max(),p2.Select(x=>x.Y).DefaultIfEmpty().Max());double rounded=Math.Ceiling(max+(max<1?.01:max*.1));return [new("Pyro Kanalları Voltaj Grafiği","V",p1,null,[new("Pyro 2",p2)],0,rounded)];
    }
    public static IReadOnlyList<ChartSeriesDescriptor> Sut(IReadOnlyList<ScenarioSample> samples, IReadOnlyList<SutProgramEvent> events,IReadOnlyList<PyroSample>? pyro=null) =>
    [
        Series("İrtifa","m",samples,x=>x.Altitude,events),
        Pyro("Pyro Voltaj","V",pyro??[],0,1),Pyro("Pyro Akım","A",pyro??[],2,3),
        Triple("İvme","m/s²",samples,x=>x.AccelerationX,x=>x.AccelerationY,x=>x.AccelerationZ,"İvme Y","İvme Z"),
        Triple("Açı","°",samples,x=>x.AngleX,x=>x.AngleY,x=>x.AngleZ,"Açı Y","Açı Z")
    ];
    private static ChartSeriesDescriptor Series(string name, string unit, IReadOnlyList<TelemetrySample> source, Func<TelemetrySample,double> select) => new(name, unit, source.Select(x => new ChartPoint(x.Time / 1000d, select(x))).ToArray());
    private static ChartSeriesDescriptor Series(string name, string unit, IReadOnlyList<ScenarioSample> source, Func<ScenarioSample,double> select, IReadOnlyList<SutProgramEvent>? events = null) => new(name, unit, source.Select((x,i) => new ChartPoint(i / 10d, select(x))).ToArray(), events?.Select(x => new ChartSection(x.TimeIndex / 10d, x.TimeIndex / 10d + .1, $"P{x.Program}")).ToArray());
    private static ChartSeriesDescriptor Pyro(string name,string unit,IReadOnlyList<PyroSample> source,int first,int second)=>new(name,unit,source.Where(x=>x.Type==first).Select((x,i)=>new ChartPoint(i/100d,x.Value)).ToArray(),null,[new($"{name} 2",source.Where(x=>x.Type==second).Select((x,i)=>new ChartPoint(i/100d,x.Value)).ToArray())],0,null);
    private static ChartSeriesDescriptor Triple(string name,string unit,IReadOnlyList<ScenarioSample>s,Func<ScenarioSample,double>a,Func<ScenarioSample,double>b,Func<ScenarioSample,double>c,string bn,string cn)=>new(name,unit,s.Select((x,i)=>new ChartPoint(i/10d,a(x))).ToArray(),null,[new(bn,s.Select((x,i)=>new ChartPoint(i/10d,b(x))).ToArray()),new(cn,s.Select((x,i)=>new ChartPoint(i/10d,c(x))).ToArray())]);
}
