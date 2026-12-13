using CRT.Mobile.Data;
using CRT.Mobile.Tests.Shared;
using CRT.Mobile.ViewModels;

namespace CRT.Mobile.Tests.ViewModels;

public sealed class HardwareListViewModelTests : IDisposable
{
    private readonly TempFolder cache = new();
    private readonly FakeServer server = new();
    private readonly RecordingNavigator navigator = new();
    private readonly HardwareListViewModel page;

    public HardwareListViewModelTests()
    {
        this.server.Put(DataTree.MainFilePath, Fixtures.MainJson(), "\"v1\"");
        this.page = new HardwareListViewModel(this.server.ClientCachingIn(this.cache.Path), this.navigator, new PhoneSettings(), new FeedbackServer().Sender(), UsageServer.Off(new PhoneSettings()));
    }

    public void Dispose()
    {
        this.server.Dispose();
        this.cache.Dispose();
    }

    [Fact]
    public async Task The_first_page_lists_each_hardware_with_its_boards()
    {
        await this.page.LoadCommand.ExecuteAsync(null);

        Assert.Equal(["Commodore 64", "ZX Spectrum 16K/48K"], this.page.Hardware.Select(h => h.Name));
        Assert.Equal(["2 boards", "1 board"], this.page.Hardware.Select(h => h.Summary));
        Assert.Null(this.page.Problem);
        Assert.Null(this.page.Notice);
        Assert.False(this.page.IsLoading);
    }

    [Fact]
    public async Task Tapping_a_hardware_opens_its_boards()
    {
        await this.page.LoadCommand.ExecuteAsync(null);

        await this.page.Hardware[0].OpenCommand.ExecuteAsync(null);

        BoardListViewModel boards = Assert.IsType<BoardListViewModel>(Assert.Single(this.navigator.Pages));
        Assert.Equal("Commodore 64", boards.Title);
        Assert.Equal(["250407 (long board)", "250469 (short board)"], boards.Boards.Select(b => b.Name));
    }

    [Fact]
    public async Task Offline_the_saved_list_is_shown_with_a_notice()
    {
        await this.page.LoadCommand.ExecuteAsync(null);
        this.server.Offline = true;

        await this.page.LoadCommand.ExecuteAsync(null);

        Assert.Equal(2, this.page.Hardware.Count);
        Assert.Equal(PageViewModel.NoConnectionNotice, this.page.Notice);
    }

    // On mobile data with Settings' "Download updates over Wi-Fi only": the saved list, saying why.
    [Fact]
    public async Task Updates_waiting_for_wifi_show_the_saved_list_with_a_notice()
    {
        await this.page.LoadCommand.ExecuteAsync(null);
        var client = new DataClient(new HttpClient(this.server), FakeServer.Root, this.cache.Path) { UpdatesWait = () => true };
        var waiting = new HardwareListViewModel(client, this.navigator, new PhoneSettings(), new FeedbackServer().Sender(), UsageServer.Off(new PhoneSettings()));

        await waiting.LoadCommand.ExecuteAsync(null);

        Assert.Equal(2, waiting.Hardware.Count);
        Assert.Equal(PageViewModel.UpdatesWaitForWifiNotice, waiting.Notice);
    }

    [Fact]
    public async Task Offline_with_nothing_saved_says_what_to_do_and_can_try_again()
    {
        this.server.Offline = true;

        await this.page.LoadCommand.ExecuteAsync(null);
        Assert.Equal("Could not reach classic-repair-toolbox.dk. Check the connection, and try again.", this.page.Problem);

        this.server.Offline = false;
        await this.page.LoadCommand.ExecuteAsync(null);
        Assert.Null(this.page.Problem);
        Assert.Equal(2, this.page.Hardware.Count);
    }

    // *** A SERVER ERROR SENT THE USER TO CHECK A CONNECTION THAT WORKED (2026-12-11). *** The
    // server answered, with an error: said as such.
    [Fact]
    public async Task A_server_answering_with_an_error_says_so_not_the_connection()
    {
        this.server.FailWith = System.Net.HttpStatusCode.InternalServerError;

        await this.page.LoadCommand.ExecuteAsync(null);

        Assert.Equal("classic-repair-toolbox.dk answered with an error (500). Try again later.", this.page.Problem);
    }

    // *** THE SAVED LIST SAID "NO CONNECTION" WHEN THE SERVER ANSWERED WITH AN ERROR (2026-12-11). ***
    [Fact]
    public async Task A_server_answering_with_an_error_shows_the_saved_list_saying_so_not_the_connection()
    {
        await this.page.LoadCommand.ExecuteAsync(null);
        this.server.FailWith = System.Net.HttpStatusCode.InternalServerError;

        await this.page.LoadCommand.ExecuteAsync(null);

        Assert.Equal(2, this.page.Hardware.Count);
        Assert.Equal(PageViewModel.ServerFailingNotice, this.page.Notice);
    }
}
