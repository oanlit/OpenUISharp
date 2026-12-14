using Avalonia;
using OpenUISharp.Avalonia.Mobile;

namespace OpenUISharp.Avalonia.Mobile.Desktop;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args) => BuildAvaloniaApp()
        .StartWithClassicDesktopLifetime(args);

    public static AppBuilder BuildAvaloniaApp() => App.Customize(
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace());
}
