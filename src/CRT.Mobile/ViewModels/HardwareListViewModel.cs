using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using CRT.Mobile.Data;
using CRT.Mobile.Logic;

namespace CRT.Mobile.ViewModels;

// The first page: every hardware the main file lists, and the gear to Settings.
public sealed partial class HardwareListViewModel(DataClient data, INavigator navigator, PhoneSettings settings, FeedbackSender feedback, UsageReporter usage) : PageViewModel
{
    public override string Title => "Classic Repair Toolbox";

    public ObservableCollection<HardwareItem> Hardware { get; } = [];

    protected override async Task LoadCoreAsync()
    {
        Loaded<MainFile> main = await data.GetMainFileAsync(this.Closing);

        this.Hardware.Clear();

        foreach (HardwareGroup group in HardwareGroups.From(main.Value.Boards))
            this.Hardware.Add(new HardwareItem(group, this.OpenAsync));

        this.Notice = PageViewModel.NoticeFor(main.From);
    }

    // The boards' dates the phone has are read first, so they show with the names (BoardListViewModel).
    private async Task OpenAsync(HardwareItem item)
    {
        var boards = new BoardListViewModel(data, navigator, settings, usage, item.Group);
        await boards.ReadSavedDatesAsync();
        await navigator.OpenAsync(boards);
    }

    [RelayCommand]
    private Task OpenSettings() => navigator.OpenAsync(new SettingsViewModel(navigator, settings, feedback, data));
}

public sealed partial class HardwareItem(HardwareGroup group, Func<HardwareItem, Task> open)
{
    public HardwareGroup Group { get; } = group;

    public string Name => this.Group.Name;

    public string Summary => this.Group.Boards.Count == 1 ? "1 board" : $"{this.Group.Boards.Count} boards";

    [RelayCommand]
    private Task Open() => open(this);
}
