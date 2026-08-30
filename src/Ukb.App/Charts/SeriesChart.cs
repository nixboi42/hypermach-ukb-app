using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Ukb.App.Charts;

public sealed class SeriesChart : Control
{
    public static readonly StyledProperty<ChartSeriesDescriptor?> SeriesProperty = AvaloniaProperty.Register<SeriesChart, ChartSeriesDescriptor?>(nameof(Series));
    public ChartSeriesDescriptor? Series { get => GetValue(SeriesProperty); set => SetValue(SeriesProperty, value); }
    static SeriesChart() => AffectsRender<SeriesChart>(SeriesProperty);
    public override void Render(DrawingContext context)
    {
        base.Render(context); context.FillRectangle(new SolidColorBrush(Color.Parse("#250606")), Bounds);
        ChartSeriesDescriptor? series = Series; if (series is null) return;ChartLine[] lines=[new(series.Name,series.Points),..(series.AdditionalLines??[])];ChartPoint[] all=lines.SelectMany(x=>x.Points).ToArray();if(all.Length<2)return;
        double minX = all.Min(p => p.X), maxX = all.Max(p => p.X), minY = series.MinimumY??all.Min(p => p.Y), maxY = series.MaximumY??all.Max(p => p.Y);
        if (maxX == minX) maxX++; if (maxY == minY) { minY--; maxY++; }
        foreach (ChartSection section in series.Sections ?? [])
        {
            double x = (section.Start - minX) / (maxX - minX) * Bounds.Width;
            double width = Math.Max(2, (section.End - section.Start) / (maxX - minX) * Bounds.Width);
            context.FillRectangle(new SolidColorBrush(Color.FromArgb(45, 255, 190, 70)), new Rect(x, 0, width, Bounds.Height));
        }
        Pen gridPen=new(new SolidColorBrush(Color.Parse("#4A2020")),1);for(int i=1;i<5;i++){double y=Bounds.Height*i/5;context.DrawLine(gridPen,new(0,y),new(Bounds.Width,y));}
        Color[] colors=[Color.Parse("#E07B7B"),Color.Parse("#E0A94F"),Color.Parse("#62B58A")];for(int i=0;i<lines.Length;i++){Pen pen=new(new SolidColorBrush(colors[i%colors.Length]),2);Point? previous=null;foreach(ChartPoint point in lines[i].Points){Point current=new((point.X-minX)/(maxX-minX)*Bounds.Width,Bounds.Height-(point.Y-minY)/(maxY-minY)*Bounds.Height);if(previous is Point p)context.DrawLine(pen,p,current);previous=current;}}
    }
}
