using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Runtime;
using Android.Views;
using AndroidX.Core.View;
using Avalonia;
using Avalonia.Android;
using OpenUISharp.Avalonia.Media;
using OpenUISharp.Avalonia.Media.LibVLC;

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

        MediaPlatform.SetScreenOrientation = orientation => RunOnUiThread(() =>
        {
            RequestedOrientation = orientation switch
            {
                MediaScreenOrientation.Landscape => ScreenOrientation.SensorLandscape,
                MediaScreenOrientation.Portrait => ScreenOrientation.SensorPortrait,
                _ => ScreenOrientation.Unspecified
            };
        });

        MediaPlatform.SetFullscreenSystemUi = fullscreen => RunOnUiThread(() => ApplyImmersiveMode(fullscreen));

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

    protected override void OnDestroy()
    {
        MediaPlatform.SetScreenOrientation = null;
        MediaPlatform.SetFullscreenSystemUi = null;
        base.OnDestroy();
    }

    private void ApplyImmersiveMode(bool fullscreen)
    {
        var window = Window;
        if (window is null) return;

        if (OperatingSystem.IsAndroidVersionAtLeast(28) && window.Attributes is { } attrs)
        {
            attrs.LayoutInDisplayCutoutMode = fullscreen
                ? LayoutInDisplayCutoutMode.ShortEdges
                : LayoutInDisplayCutoutMode.Default;
            window.Attributes = attrs;
        }

        var controller = WindowCompat.GetInsetsController(window, window.DecorView);
        if (controller is null) return;

        if (fullscreen)
        {
            controller.SystemBarsBehavior = WindowInsetsControllerCompat.BehaviorShowTransientBarsBySwipe;
            controller.Hide(WindowInsetsCompat.Type.SystemBars());
        }
        else
        {
            controller.Show(WindowInsetsCompat.Type.SystemBars());
        }
    }
}
