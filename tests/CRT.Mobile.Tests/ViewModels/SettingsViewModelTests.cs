using CRT.Mobile.Data;
using CRT.Mobile.Logic;
using CRT.Mobile.Tests.Shared;
using CRT.Mobile.ViewModels;

namespace CRT.Mobile.Tests.ViewModels;

public sealed class SettingsViewModelTests : IDisposable
{
    private readonly TempFolder folder = new();
    private readonly RecordingNavigator navigator = new();
    private readonly FakeServer server = new();

    public void Dispose()
    {
        this.server.Dispose();
        this.folder.Dispose();
    }

    private string File => Path.Combine(this.folder.Path, "settings.json");

    private string CacheFolder => Path.Combine(this.folder.Path, "cache");

    private DataClient Data => this.server.ClientCachingIn(this.CacheFolder);

    // Owner request, 2026-12-13: "show the data amount somewhere in Settings" - everything in the
    // cache, its board files and ETags too, counted as the page opens, in the desktop's wording.
    [Fact]
    public async Task The_data_on_the_phone_is_counted_as_the_page_opens()
    {
        Directory.CreateDirectory(Path.Combine(this.CacheFolder, "Files", "ab"));
        await System.IO.File.WriteAllBytesAsync(Path.Combine(this.CacheFolder, "main.json"), new byte[1024], TestContext.Current.CancellationToken);
        await System.IO.File.WriteAllBytesAsync(Path.Combine(this.CacheFolder, "Files", "ab", "x.png"), new byte[1536 * 1024], TestContext.Current.CancellationToken);
        var page = new SettingsViewModel(this.navigator, new PhoneSettings(), new FeedbackServer().Sender(), this.Data);
        Assert.Null(page.SavedData);

        await page.CountSavedDataAsync();

        Assert.Equal("1.5 MB", page.SavedData);
    }

    [Fact]
    public async Task A_phone_with_no_data_yet_says_so_in_bytes()
    {
        var page = new SettingsViewModel(this.navigator, new PhoneSettings(), new FeedbackServer().Sender(), this.Data);

        await page.CountSavedDataAsync();

        Assert.Equal("0 bytes", page.SavedData);
    }

    // Off at first; switched on, saved - the data client reads it as each board is opened.
    [Fact]
    public void Updates_over_wifi_only_start_off_and_switched_on_are_saved()
    {
        var page = new SettingsViewModel(this.navigator, PhoneSettings.Load(this.File), new FeedbackServer().Sender(), this.Data);
        Assert.False(page.UpdatesOnWifiOnly);

        page.UpdatesOnWifiOnly = true;

        Assert.True(PhoneSettings.Load(this.File).UpdatesOnWifiOnly);
        Assert.Equal(1, this.navigator.SettingsApplied);
    }

    [Fact]
    public void A_theme_chosen_is_put_on_at_once_marked_and_saved()
    {
        var page = new SettingsViewModel(this.navigator, PhoneSettings.Load(this.File), new FeedbackServer().Sender(), this.Data);
        Assert.Equal(["System", "Light", "Dark"], page.Themes.Select(t => t.Name));
        Assert.Equal(["System"], page.Themes.Where(t => t.IsChosen).Select(t => t.Name));

        page.Themes.Single(t => t.Name == "Dark").ChooseCommand.Execute(null);
        page.Themes.Single(t => t.Name == "Dark").ChooseCommand.Execute(null);

        Assert.Equal(1, this.navigator.SettingsApplied);
        Assert.Equal(["Dark"], page.Themes.Where(t => t.IsChosen).Select(t => t.Name));
        Assert.Equal(AppTheme.Dark, PhoneSettings.Load(this.File).Theme);
    }

    // On at first; turned off, saved and put on the app - which deletes what still waits to be
    // sent (MainViewTests).
    [Fact]
    public void Usage_statistics_start_on_and_switched_off_are_saved_and_put_on()
    {
        var page = new SettingsViewModel(this.navigator, PhoneSettings.Load(this.File), new FeedbackServer().Sender(), this.Data);
        Assert.True(page.SendUsage);

        page.SendUsage = false;
        page.SendUsage = false;

        Assert.Equal(1, this.navigator.SettingsApplied);
        Assert.False(PhoneSettings.Load(this.File).SendUsage);
    }

    [Fact]
    public void The_click_and_the_vibration_are_saved_and_put_on_when_switched()
    {
        var page = new SettingsViewModel(this.navigator, PhoneSettings.Load(this.File), new FeedbackServer().Sender(), this.Data);
        var changed = new List<string?>();
        page.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        page.TapSound = true;
        page.TapVibration = true;
        page.TapVibration = false;
        page.TapVibration = false;

        PhoneSettings saved = PhoneSettings.Load(this.File);
        Assert.True(saved.TapSound);
        Assert.False(saved.TapVibration);
        Assert.Equal(["TapSound", "TapVibration", "TapVibration"], changed);
        Assert.Equal(3, this.navigator.SettingsApplied);
    }

    [Fact]
    public async Task About_opens_from_settings()
    {
        var page = new SettingsViewModel(this.navigator, new PhoneSettings(), new FeedbackServer().Sender(), this.Data);

        await page.OpenAboutCommand.ExecuteAsync(null);

        Assert.IsType<AboutViewModel>(Assert.Single(this.navigator.Pages));
    }

    // About is a page further in; feedback a sheet over Settings, as an iPhone writes a mail.
    [Fact]
    public async Task Send_feedback_opens_the_feedback_sheet()
    {
        var page = new SettingsViewModel(this.navigator, new PhoneSettings(), new FeedbackServer().Sender(), this.Data);

        await page.OpenFeedbackCommand.ExecuteAsync(null);

        Assert.IsType<FeedbackViewModel>(Assert.Single(this.navigator.Sheets));
        Assert.Empty(this.navigator.Pages);
    }
}
