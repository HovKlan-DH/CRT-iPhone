using CRT.Mobile.ViewModels;

namespace CRT.Mobile.Tests.Shared;

// Writes down where a tap would have taken the person using the app.
internal sealed class RecordingNavigator : INavigator
{
    public List<PageViewModel> Pages { get; } = [];

    public List<PageViewModel> Sheets { get; } = [];

    public List<PageViewModel> ClosedSheets { get; } = [];

    public List<(string Path, string Title)> Files { get; } = [];

    public List<Uri> Links { get; } = [];

    public Task OpenAsync(PageViewModel page)
    {
        this.Pages.Add(page);
        return Task.CompletedTask;
    }

    public Task OpenSheetAsync(PageViewModel page)
    {
        this.Sheets.Add(page);
        return Task.CompletedTask;
    }

    public Task CloseSheetAsync(PageViewModel page)
    {
        this.ClosedSheets.Add(page);
        return Task.CompletedTask;
    }

    public Task OpenFileAsync(string path, string title)
    {
        this.Files.Add((path, title));
        return Task.CompletedTask;
    }

    public Task OpenLinkAsync(Uri link)
    {
        this.Links.Add(link);
        return Task.CompletedTask;
    }

    // How often the Settings page had its choices put on the app.
    public int SettingsApplied { get; private set; }

    public void ApplySettings() => this.SettingsApplied++;
}
