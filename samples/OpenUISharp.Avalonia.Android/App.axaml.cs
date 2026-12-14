using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using OpenUISharp.Avalonia.Theming;

namespace OpenUISharp.Avalonia.Android;

public sealed partial class App : global::Avalonia.Application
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
        if (ApplicationLifetime is ISingleViewApplicationLifetime singleView)
        {
            singleView.MainView = new MainView();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
