using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Ukb.App.Services;

namespace Ukb.App;

public sealed partial class App : Application
{
    public override void Initialize() { AvaloniaXamlLoader.Load(this); LocalizationService.Apply(Resources); }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow();
        }
        base.OnFrameworkInitializationCompleted();
    }
}
