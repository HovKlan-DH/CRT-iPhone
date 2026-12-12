using CRT.Mobile.Data;
using CRT.Mobile.Logic;
using CRT.Mobile.Tests.Shared;
using CRT.Mobile.ViewModels;

namespace CRT.Mobile.Tests.ViewModels;

public sealed class SettingsViewModelTests : IDisposable
{
    private readonly TempFolder folder = new();
    private readonly RecordingNavigator navigator = new();

    public void Dispose() => this.folder.Dispose();

    private string File => Path.Combine(this.folder.Path, "settings.json");

    [Fact]
    public void A_theme_chosen_is_put_on_at_once_marked_and_saved()
    {
        var page = new SettingsViewModel(this.navigator, PhoneSettings.Load(this.File), new FeedbackServer().Sender());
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
        var page = new SettingsViewModel(this.navigator, PhoneSettings.Load(this.File), new FeedbackServer().Sender());
        Assert.True(page.SendUsage);

        page.SendUsage = false;
        page.SendUsage = false;

        Assert.Equal(1, this.navigator.SettingsApplied);
        Assert.False(PhoneSettings.Load(this.File).SendUsage);
    }

    [Fact]
    public void The_click_and_the_vibration_are_saved_and_put_on_when_switched()
    {
        var page = new SettingsViewModel(this.navigator, PhoneSettings.Load(this.File), new FeedbackServer().Sender());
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
        var page = new SettingsViewModel(this.navigator, new PhoneSettings(), new FeedbackServer().Sender());

        await page.OpenAboutCommand.ExecuteAsync(null);

        Assert.IsType<AboutViewModel>(Assert.Single(this.navigator.Pages));
    }

    // About is a page further in; feedback a sheet over Settings, as an iPhone writes a mail.
    [Fact]
    public async Task Send_feedback_opens_the_feedback_sheet()
    {
        var page = new SettingsViewModel(this.navigator, new PhoneSettings(), new FeedbackServer().Sender());

        await page.OpenFeedbackCommand.ExecuteAsync(null);

        Assert.IsType<FeedbackViewModel>(Assert.Single(this.navigator.Sheets));
        Assert.Empty(this.navigator.Pages);
    }
}
