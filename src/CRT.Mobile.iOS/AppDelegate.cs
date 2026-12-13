using Avalonia;
using Avalonia.iOS;
using CRT.Mobile.Views;
using Foundation;
#if DEBUG
using Avalonia.Threading;
using UIKit;
#endif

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
        WindowControls.Width = IosWindowControls.Width;
        builder = base.CustomizeAppBuilder(builder).WithInterFont();
#if DEBUG
        builder = builder.AfterSetup(_ => AppDelegate.TurnToLandscapeIfAsked());
#endif
        return builder;
    }

#if DEBUG
    // ###########################################################################################
    // CRT_LANDSCAPE set (Debug builds only) turns the app to landscape a second after it starts -
    // the simulator has no command to turn the phone, and Xcode 27 no Simulator.app with a menu
    // for it. iOS turns the app itself, safe areas and all, as when the phone is turned.
    // ###########################################################################################
    private static void TurnToLandscapeIfAsked()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("CRT_LANDSCAPE")) || !OperatingSystem.IsIOSVersionAtLeast(16))
            return;

        DispatcherTimer.RunOnce(
            () =>
            {
                foreach (UIWindowScene scene in UIApplication.SharedApplication.ConnectedScenes.ToArray().OfType<UIWindowScene>())
                {
                    scene.RequestGeometryUpdate(
                        new UIWindowSceneGeometryPreferencesIOS(UIInterfaceOrientationMask.LandscapeRight),
                        error => Console.WriteLine($"CRT_LANDSCAPE: {error.LocalizedDescription}"));
                }
            },
            TimeSpan.FromSeconds(1));
    }
#endif
}
