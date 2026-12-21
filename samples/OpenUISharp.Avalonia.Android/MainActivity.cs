using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Runtime;
using Avalonia;
using Avalonia.Android;
using OpenUISharp.Avalonia.Media;

namespace OpenUISharp.Avalonia.Android;

[Application]
public class MainApplication : AvaloniaAndroidApplication<App>
{
    protected MainApplication(IntPtr javaReference, JniHandleOwnership transfer)
        : base(javaReference, transfer)
    {
    }

    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder) =>
        App.Customize(base.CustomizeAppBuilder(builder));
}

[Activity(
    Label = "OpenUISharp",
    Theme = "@style/MyTheme.NoActionBar",
    Icon = "@drawable/icon",
    MainLauncher = true,
    Exported = true,
    WindowSoftInputMode = global::Android.Views.SoftInput.AdjustResize,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize)]
public class MainActivity : AvaloniaMainActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        LibVlcRuntime.SetScreenOrientation = orientation => RunOnUiThread(() =>
        {
            RequestedOrientation = orientation switch
            {
                MediaScreenOrientation.Landscape => ScreenOrientation.SensorLandscape,
                MediaScreenOrientation.Portrait => ScreenOrientation.SensorPortrait,
                _ => ScreenOrientation.Unspecified
            };
        });

        try
        {
            Java.Lang.JavaSystem.LoadLibrary("c++_shared");
            Java.Lang.JavaSystem.LoadLibrary("vlc");
            LibVlcRuntime.PreInitializeCore(ApplicationInfo?.NativeLibraryDir);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"LibVLC native preload warning: {ex.Message}");
        }
    }
}
