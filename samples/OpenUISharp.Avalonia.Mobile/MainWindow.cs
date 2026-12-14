using Avalonia.Controls;

namespace OpenUISharp.Avalonia.Mobile;

/// <summary>Phone-sized desktop window that hosts <see cref="MainView"/>, for previewing the mobile layout without a device.</summary>
public sealed class MainWindow : Window
{
    public MainWindow()
    {
        Title = "OpenUISharp — Mobile Preview";
        Width = 412;
        Height = 860;
        MinWidth = 320;
        MinHeight = 480;
        Content = new MainView();
    }
}
