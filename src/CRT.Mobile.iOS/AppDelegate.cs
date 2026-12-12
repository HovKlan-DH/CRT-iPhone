using Avalonia;
using Avalonia.iOS;
using CRT.Mobile.Views;
using Foundation;

namespace CRT.Mobile.iOS;

// iOS starts the app through its application delegate; Avalonia's starts CRT.Mobile's App.
[Register("AppDelegate")]
#pragma warning disable CA1711 // "Delegate" is the name iOS gives it.
public partial class AppDelegate : AvaloniaAppDelegate<App>
#pragma warning restore CA1711
{
    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
    {
        PlatformOpener.Current = new IosOpener();
        return base.CustomizeAppBuilder(builder).WithInterFont();
    }
}
