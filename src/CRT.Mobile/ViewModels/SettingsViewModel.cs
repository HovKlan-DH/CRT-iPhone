using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CRT.Mobile.Data;
using CRT.Mobile.Logic;

namespace CRT.Mobile.ViewModels;

// ###########################################################################################
// THE SETTINGS PAGE (owner request, 2026-12-11: "an "About" somewhere and a "Settings", so the
// user can decide if he wants e.g. the sound when clicking something"), opened from the gear
// on the first page: the theme, a click and a vibration on every tap, how much data the phone
// holds and whether its updates wait for Wi-Fi, whether usage statistics are sent, and the way
// to About and to sending feedback. Each choice is saved, and takes effect, the moment it is made.
// ###########################################################################################
public sealed partial class SettingsViewModel : PageViewModel
{
    private readonly INavigator navigator;
    private readonly PhoneSettings settings;
    private readonly FeedbackSender feedback;
    private readonly DataClient data;

    public SettingsViewModel(INavigator navigator, PhoneSettings settings, FeedbackSender feedback, DataClient data)
    {
        this.navigator = navigator;
        this.settings = settings;
        this.feedback = feedback;
        this.data = data;
        this.Themes = AppTheme.All.Select(theme => new Choice(theme, this.ChooseTheme)).ToList();
        this.MarkChosenTheme();
    }

    public override string Title => "Settings";

    public IReadOnlyList<Choice> Themes { get; }

    public bool TapSound
    {
        get => this.settings.TapSound;
        set
        {
            if (this.SetProperty(this.settings.TapSound, value, this.settings, (settings, on) => settings.TapSound = on))
                this.Keep();
        }
    }

    public bool TapVibration
    {
        get => this.settings.TapVibration;
        set
        {
            if (this.SetProperty(this.settings.TapVibration, value, this.settings, (settings, on) => settings.TapVibration = on))
                this.Keep();
        }
    }

    // How much of the data the phone holds ("145.3 MB", FileSizeWording) - null until counted, as
    // the page opens (owner request, 2026-12-13: "show the data amount somewhere in Settings").
    [ObservableProperty]
    public partial string? SavedData { get; private set; }

    // On mobile data, boards already on the phone are shown as saved (DataClient.UpdatesWait).
    public bool UpdatesOnWifiOnly
    {
        get => this.settings.UpdatesOnWifiOnly;
        set
        {
            if (this.SetProperty(this.settings.UpdatesOnWifiOnly, value, this.settings, (settings, on) => settings.UpdatesOnWifiOnly = on))
                this.Keep();
        }
    }

    // Usage statistics (UsageReporter) - on at first; turned off, what still waits to be sent is
    // deleted (MainView.ApplySettings).
    public bool SendUsage
    {
        get => this.settings.SendUsage;
        set
        {
            if (this.SetProperty(this.settings.SendUsage, value, this.settings, (settings, on) => settings.SendUsage = on))
                this.Keep();
        }
    }

    // The data counted beside the page's load, not as it: the loading strip would flash over the
    // settings for the moment counting takes. The task ends with the count (the tests wait for it).
    protected override Task LoadCoreAsync()
    {
        _ = this.CountSavedDataAsync();
        return Task.CompletedTask;
    }

    internal async Task CountSavedDataAsync() =>
        this.SavedData = FileSizeWording.Format(await Task.Run(this.data.SavedBytes));

    private void ChooseTheme(string theme)
    {
        if (string.Equals(theme, this.settings.Theme, StringComparison.Ordinal))
            return;

        this.settings.Theme = theme;
        this.MarkChosenTheme();
        this.Keep();
    }

    // Saved, and put on the app.
    private void Keep()
    {
        this.settings.Save();
        this.navigator.ApplySettings();
    }

    private void MarkChosenTheme()
    {
        foreach (Choice choice in this.Themes)
            choice.IsChosen = string.Equals(choice.Name, this.settings.Theme, StringComparison.Ordinal);
    }

    // About is a page further in, as an iPhone's own Settings > General > About; feedback is a
    // task of its own, so a sheet over it, as the phone writes a mail (owner question,
    // 2026-12-11: "a popup/modal? I am not sure here, what is normal for an iPhone app").
    [RelayCommand]
    private Task OpenAbout() => this.navigator.OpenAsync(new AboutViewModel(this.navigator));

    [RelayCommand]
    private Task OpenFeedback() => this.navigator.OpenSheetAsync(new FeedbackViewModel(this.navigator, this.feedback, this.settings));
}
