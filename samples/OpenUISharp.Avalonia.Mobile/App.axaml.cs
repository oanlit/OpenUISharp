using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using OpenUISharp.Avalonia.Theming;

namespace OpenUISharp.Avalonia.Mobile;

public sealed partial class App : Application
{
    /// <summary>Shared builder customisation (fonts) applied by every platform head.</summary>
    public static AppBuilder Customize(AppBuilder builder) => builder.WithInterFont();

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
        OpenUITheme.ApplyMinimalScrollBars(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        switch (ApplicationLifetime)
        {
            case ISingleViewApplicationLifetime singleView:
                // Android / iOS / browser: a single full-screen view.
                singleView.MainView = new MainView();
                break;
            case IClassicDesktopStyleApplicationLifetime desktop:
                // Desktop preview head: host the same view in a phone-sized window.
                desktop.MainWindow = new MainWindow();
                break;
        }

        base.OnFrameworkInitializationCompleted();
    }
}
