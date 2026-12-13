using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using CRT.Mobile.Data;
using CRT.Mobile.ViewModels;
using CRT.Mobile.Views;

namespace CRT.Mobile;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
#if DEBUG
        // The developer tools (F12) - in the desktop preview only: on a phone they have no
        // window to open, and keep trying to reach one.
        if (OperatingSystem.IsMacOS() || OperatingSystem.IsWindows() || OperatingSystem.IsLinux())
            this.AttachDeveloperTools();
#endif
    }

    public override void OnFrameworkInitializationCompleted()
    {
        HttpClient http = App.CreateHttpClient();
        PhoneSettings settings = PhoneSettings.Load(Path.Combine(App.AppFolder(), "settings.json"));
        var data = new DataClient(http, DataTree.LiveRoot, App.CacheFolder())
        {
            UpdatesWait = () => settings.UpdatesOnWifiOnly && MobileData.InUse(),
        };
        string version = AboutViewModel.VersionOf(typeof(App).Assembly);
        var feedback = new FeedbackSender(http, FeedbackSender.LiveAddress, FeedbackSender.VersionLine(version));
        var usage = new UsageReporter(http, App.UsageServer(), Path.Combine(App.AppFolder(), "board-views.json"), settings, UsageMachine.Of(version));
        var main = new MainView(data, settings, feedback, usage);
        usage.Start();

        // What no saved board names any more goes, once the start's own work is done (CacheCleanup).
        _ = data.CleanUpSoon();

        switch (this.ApplicationLifetime)
        {
            // The desktop preview: a phone-sized window, for trying a change without the simulator.
            case IClassicDesktopStyleApplicationLifetime desktop:
                desktop.MainWindow = new Window
                {
                    Title = "Classic Repair Toolbox - phone preview",
                    Width = 420,
                    Height = 860,
                    Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://CRT.Mobile/Assets/CRT_icon.png"))),
                    Content = main,
                };
                break;

            // iOS.
            case ISingleViewApplicationLifetime singleView:
                singleView.MainView = new PageNavigationHost { Page = main };
                break;
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static HttpClient CreateHttpClient()
    {
        var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("CRT-Mobile");
        return http;
    }

    // The phone's cache folder (iOS: Library/Caches; macOS: ~/Library/Caches). Everything in it
    // can be downloaded again, so the system may empty it when the phone runs out of space.
    private static string CacheFolder()
    {
        string root = Environment.GetFolderPath(Environment.SpecialFolder.InternetCache);

        if (string.IsNullOrEmpty(root))
            root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        if (string.IsNullOrEmpty(root))
            root = Path.GetTempPath();

        return Path.Combine(root, "CRT-Mobile");
    }

    // Usage statistics are sent from a phone's Release build only: the desktop preview and the
    // simulator's Debug builds are the developer trying things, and would be counted as use. The
    // developer's own Release build on the iPhone (bundle id ".dev") sends like any other, on
    // purpose (owner decision, 2026-12-12: "Dev build should send for me to test/check this").
    private static Uri? UsageServer()
    {
#if DEBUG
        return null;
#else
        return OperatingSystem.IsIOS() || OperatingSystem.IsAndroid() ? UsageContract.LiveServer : null;
#endif
    }

    // What the phone remembers (PhoneSettings) and the board views waiting to be sent
    // (UsageReporter) - in the app's own folder, which the system never empties: Library/
    // Application Support on iOS, ~/Library/Application Support on the Mac. .NET names no folder
    // for it on iOS - its LocalApplicationData there is Documents, which Apple keeps for what the
    // person using the app makes - so it is found from Library ("Resources").
    private static string AppFolder()
    {
        string root = OperatingSystem.IsIOS()
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Resources), "Application Support")
            : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        if (string.IsNullOrEmpty(root))
            root = Path.GetTempPath();

        return Path.Combine(root, "CRT-Mobile");
    }
}
