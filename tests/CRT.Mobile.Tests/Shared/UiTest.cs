using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Threading;

[assembly: AvaloniaTestApplication(typeof(CRT.Mobile.Tests.Shared.UiTest))]

// One Application for the whole assembly. Avalonia's default rebuilds it, and its dispatcher,
// before every test, which the desktop CRT found to fail at random (its TestAppBuilder.cs).
[assembly: AvaloniaTestIsolation(AvaloniaTestIsolationLevel.PerAssembly)]

namespace CRT.Mobile.Tests.Shared;

// ###########################################################################################
// Runs a test body on Avalonia's UI thread, on its headless platform - as the desktop CRT's
// UI tests do, through the session itself rather than Avalonia's xunit adapter.
//
// The app here is a bare one with the real app's colours and styles (src/CRT.Mobile/Themes/),
// not CRT.Mobile.App: that one starts the developer tools in Debug builds, and its start-up
// reaches the live server. The colours are not only looks: with a page's DynamicResource
// colours missing, a tap on the image viewer's bar landed on the page behind it instead
// (found 2026-12-11).
// ###########################################################################################
public static class UiTest
{
    private static readonly HeadlessUnitTestSession Session =
        HeadlessUnitTestSession.GetOrStartForAssembly(typeof(UiTest).Assembly);

    public static void Run(Action body)
    {
        UiTest.Session.Dispatch(body, CancellationToken.None).GetAwaiter().GetResult();
    }

    // A page shown as the app shows it: pushed on a NavigationPage (with its swipe-back), in a
    // phone-sized window, laid out. Close the window when done.
    public static Window ShowInPages(Page page)
    {
        var pages = new NavigationPage();
        var window = new Window { Width = 400, Height = 800, Content = pages };
        window.Show();
        _ = pages.PushAsync(page, transition: null);
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    // Found by AvaloniaTestApplication, by name.
    public static AppBuilder BuildAvaloniaApp()
    {
        // The debug start shortcut (StartShortcut) is the developer's, for the preview: exported
        // for it, it sent every MainView a test starts off to another page.
        Environment.SetEnvironmentVariable("CRT_START", null);

        return AppBuilder.Configure<TestApp>()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = true });
    }

    private sealed class TestApp : Application
    {
        private static readonly Uri Themes = new("avares://CRT.Mobile/Themes/");

        public override void Initialize()
        {
            this.Resources.MergedDictionaries.Add(new ResourceInclude(TestApp.Themes) { Source = new Uri(TestApp.Themes, "Resources.axaml") });
            this.Styles.Add(new StyleInclude(TestApp.Themes) { Source = new Uri(TestApp.Themes, "Styles.axaml") });
        }
    }
}
