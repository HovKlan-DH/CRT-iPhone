using System.Net;
using System.Text.Json;
using CRT.Mobile.Data;
using CRT.Mobile.Tests.Shared;

namespace CRT.Mobile.Tests.Data;

public sealed class DataClientTests : IDisposable
{
    private readonly TempFolder cache = new();
    private readonly FakeServer server = new();
    private readonly DataClient client;

    public DataClientTests()
    {
        this.client = this.server.ClientCachingIn(this.cache.Path);
        this.server.Put(DataTree.MainFilePath, Fixtures.MainJson(), "\"v1\"");
        this.server.Put(DataTree.BoardFilePath(Fixtures.BoardId), Fixtures.BoardJson(), "\"b1\"");
        this.server.Put(DataTree.StoredFilePath(Fixtures.ImageSha256, "x.png"), Fixtures.ImageBytes);
    }

    public void Dispose()
    {
        this.server.Dispose();
        this.cache.Dispose();
    }

    [Fact]
    public async Task The_main_file_is_read_and_the_fields_it_does_not_know_are_skipped()
    {
        Loaded<MainFile> main = await this.client.GetMainFileAsync();

        Assert.Equal(ReadFrom.Server, main.From);
        Assert.Equal(3, main.Value.Boards.Count);
        Assert.Equal("ZX Spectrum/Spectrum 16K-48K/Issue 4B", main.Value.Boards[2].BoardId);
        Assert.Equal("8-pin audio/video port.", main.Value.Boards[0].HardwareNotes);
    }

    // The board list's dates before the server is asked (owner request, 2026-12-12): the date in
    // the board's file as saved on the phone - none before it is - read without the server.
    [Fact]
    public async Task A_saved_boards_date_is_read_without_the_server()
    {
        Assert.Null(this.client.SavedRevisionDate(Fixtures.BoardId));

        await this.client.GetBoardAsync(Fixtures.BoardId);
        this.server.Offline = true;
        int asked = this.server.Requests.Count;

        Assert.Equal("2026-November-22", this.client.SavedRevisionDate(Fixtures.BoardId));
        Assert.Equal(asked, this.server.Requests.Count);
    }

    // Only that field is read, wherever it is - after the rest, as a later desktop could write it -
    // and a copy that will not read gives no date rather than an error.
    [Theory]
    [InlineData("{\"schematics\":[{\"name\":\"a\",\"revisionDate\":\"no\"}],\"components\":{\"x\":[1,2]},\"revisionDate\":\"2026-December-1\"}", "2026-December-1")]
    [InlineData("{\"formatVersion\":1,\"revisionDate\":2026}", null)]
    [InlineData("{\"formatVersion\":1}", null)]
    [InlineData("{\"formatVersion\":", null)]
    [InlineData("[]", null)]
    [InlineData("", null)]
    public async Task Only_the_saved_copys_own_date_is_read_and_a_copy_that_will_not_read_gives_none(string saved, string? date)
    {
        await this.client.GetBoardAsync(Fixtures.BoardId);
        string copy = Directory.GetFiles(Path.Combine(this.cache.Path, "boards"), "board.json", SearchOption.AllDirectories).Single();
        await File.WriteAllTextAsync(copy, saved, TestContext.Current.CancellationToken);

        Assert.Equal(date, this.client.SavedRevisionDate(Fixtures.BoardId));
    }

    // A big file's date is read from its start when it is there, as the desktop writes it, and
    // from the whole file when it is further in.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_big_saved_files_date_is_found_at_its_start_or_further_in(bool atStart)
    {
        string components = "\"components\":[" + string.Join(",", Enumerable.Repeat("{\"boardLabel\":\"U1\",\"note\":\"" + new string('x', 200) + "\"}", 100)) + "]";
        string saved = atStart
            ? "{\"formatVersion\":1,\"revisionDate\":\"2026-December-1\"," + components + "}"
            : "{\"formatVersion\":1," + components + ",\"revisionDate\":\"2026-December-1\"}";
        await this.client.GetBoardAsync(Fixtures.BoardId);
        string copy = Directory.GetFiles(Path.Combine(this.cache.Path, "boards"), "board.json", SearchOption.AllDirectories).Single();
        await File.WriteAllTextAsync(copy, saved, TestContext.Current.CancellationToken);

        Assert.True(saved.Length > 16_000);
        Assert.Equal("2026-December-1", this.client.SavedRevisionDate(Fixtures.BoardId));
    }

    [Fact]
    public async Task A_board_file_is_read_with_its_schematics_components_highlights_and_files()
    {
        BoardFile board = (await this.client.GetBoardAsync(Fixtures.BoardId)).Value;

        Assert.Equal("2026-November-22", board.RevisionDate);
        Assert.Equal(["Board layout", "Schematics 1 of 2"], board.Schematics.Select(s => s.Name));
        Assert.Equal("30%", board.Schematics[0].HighlightOpacity);
        Assert.Equal(3, board.Components.Count);
        Assert.Equal(4, board.Highlights.Count);
        Assert.Equal(900, board.Highlights[1].X);
        Assert.Equal(Fixtures.ImageSha256, board.Files[0].Sha256);
    }

    [Fact]
    public async Task An_unchanged_file_is_not_downloaded_again()
    {
        await this.client.GetMainFileAsync();
        Loaded<MainFile> again = await this.client.GetMainFileAsync();

        Assert.Equal(ReadFrom.Server, again.From);
        Assert.Equal(3, again.Value.Boards.Count);
        Assert.Equal([null, "\"v1\""], this.server.Requests.Select(r => r.IfNoneMatch));
    }

    [Fact]
    public async Task A_changed_file_replaces_the_copy()
    {
        await this.client.GetMainFileAsync();
        this.server.Put(DataTree.MainFilePath, Fixtures.MainJson(boardName: "Renamed"), "\"v2\"");

        Loaded<MainFile> changed = await this.client.GetMainFileAsync();
        this.server.Offline = true;
        Loaded<MainFile> saved = await this.client.GetMainFileAsync();

        Assert.Equal("Renamed", changed.Value.Boards[0].BoardName);
        Assert.Equal("Renamed", saved.Value.Boards[0].BoardName);
    }

    [Fact]
    public async Task Without_a_connection_the_saved_copy_is_shown_and_says_so()
    {
        await this.client.GetBoardAsync(Fixtures.BoardId);
        this.server.Offline = true;

        Loaded<BoardFile> board = await this.client.GetBoardAsync(Fixtures.BoardId);

        Assert.Equal(ReadFrom.SavedCopyNoConnection, board.From);
        Assert.Equal(2, board.Value.Schematics.Count);
    }

    // *** A SERVER ANSWERING WITH AN ERROR WAS SAID AS NO CONNECTION (2026-12-11). *** The copy
    // shown says which, so the person is not sent to check a connection that works.
    [Fact]
    public async Task A_server_that_answers_with_an_error_shows_the_saved_copy_and_says_why()
    {
        await this.client.GetMainFileAsync();
        this.server.FailWith = HttpStatusCode.ServiceUnavailable;

        Loaded<MainFile> main = await this.client.GetMainFileAsync();

        Assert.Equal(ReadFrom.SavedCopyServerFailing, main.From);
    }

    [Fact]
    public async Task Without_a_connection_and_no_saved_copy_the_failure_is_reported()
    {
        this.server.Offline = true;

        await Assert.ThrowsAsync<HttpRequestException>(() => this.client.GetMainFileAsync());
    }

    [Fact]
    public async Task A_newer_format_is_refused_and_the_saved_copy_is_kept()
    {
        await this.client.GetMainFileAsync();
        this.server.Put(DataTree.MainFilePath, Fixtures.MainJson(formatVersion: 2, boardName: "From a later CRT"), "\"v2\"");

        await Assert.ThrowsAsync<DataTooNewException>(() => this.client.GetMainFileAsync());

        this.server.Offline = true;
        Assert.Equal("250407 (long board)", (await this.client.GetMainFileAsync()).Value.Boards[0].BoardName);
    }

    // *** A NEWER FORMAT THAT DID NOT READ AS THIS ONE SHOWED THE COPY, SAYING NOTHING (2026-12-11). ***
    // A later CRT changing a field's shape made the file "unreadable", and the saved copy was shown
    // for good with nothing saying to update the app.
    [Fact]
    public async Task A_newer_format_that_does_not_read_as_this_one_still_says_to_update()
    {
        await this.client.GetMainFileAsync();
        this.server.Put(DataTree.MainFilePath, "{ \"boards\": { \"shape\": [ \"this app does not know\" ] }, \"formatVersion\": 2 }", "\"v2\"");

        await Assert.ThrowsAsync<DataTooNewException>(() => this.client.GetMainFileAsync());
    }

    // *** AN ERROR'S JSON, WITH 200, REPLACED THE COPY WITH AN EMPTY LIST (2026-12-11). *** "{}"
    // read as a main file listing no boards. Every published file says its format; one that does
    // not is not the data.
    [Fact]
    public async Task A_file_without_a_format_version_shows_the_saved_copy_and_does_not_replace_it()
    {
        await this.client.GetMainFileAsync();
        this.server.Put(DataTree.MainFilePath, "{ \"error\": \"Not found\" }", "\"v2\"");

        Loaded<MainFile> main = await this.client.GetMainFileAsync();
        Assert.Equal(ReadFrom.SavedCopyServerFailing, main.From);
        Assert.Equal(3, main.Value.Boards.Count);

        this.server.Offline = true;
        Assert.Equal(3, (await this.client.GetMainFileAsync()).Value.Boards.Count);
    }

    [Fact]
    public async Task A_file_without_a_format_version_and_no_saved_copy_is_reported()
    {
        this.server.Put(DataTree.MainFilePath, "{}", "\"v2\"");

        await Assert.ThrowsAsync<InvalidDataException>(() => this.client.GetMainFileAsync());
    }

    // *** A PAGE SERVED IN THE DATA'S PLACE HID THE SAVED COPY (2026-12-11). *** A host's
    // maintenance page, answered with 200, said "could not be read" with a working copy on the
    // phone. That copy is shown, as for a server answering with an error, and is not replaced.
    [Fact]
    public async Task A_file_that_cannot_be_read_shows_the_saved_copy_and_does_not_replace_it()
    {
        await this.client.GetMainFileAsync();
        this.server.Put(DataTree.MainFilePath, "<html>Down for maintenance</html>", "\"v2\"");

        Loaded<MainFile> main = await this.client.GetMainFileAsync();
        Assert.Equal(ReadFrom.SavedCopyServerFailing, main.From);
        Assert.Equal(3, main.Value.Boards.Count);

        this.server.Offline = true;
        Assert.Equal(3, (await this.client.GetMainFileAsync()).Value.Boards.Count);
    }

    [Fact]
    public async Task A_file_that_cannot_be_read_and_no_saved_copy_is_reported()
    {
        this.server.Put(DataTree.MainFilePath, "{ \"formatVersion\": 1, \"boards\": [ broken", "\"v2\"");

        await Assert.ThrowsAnyAsync<JsonException>(() => this.client.GetMainFileAsync());
    }

    [Fact]
    public async Task A_stored_file_is_downloaded_once_and_then_read_from_the_phone()
    {
        BoardFile board = (await this.client.GetBoardAsync(Fixtures.BoardId)).Value;

        string first = await this.client.GetFileAsync(board, "Board Layout 250407 NTSC.png");
        this.server.Offline = true;
        string second = await this.client.GetFileAsync(board, "Schematics 1.png");

        Assert.Equal(first, second);
        Assert.Equal(Fixtures.ImageBytes, await File.ReadAllBytesAsync(first));
        Assert.Single(this.server.Requests, r => r.Path.Contains("/Files/", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_download_that_does_not_match_its_checksum_is_not_kept()
    {
        BoardFile board = (await this.client.GetBoardAsync(Fixtures.BoardId)).Value;
        this.server.Put(DataTree.StoredFilePath(Fixtures.ImageSha256, "x.png"), "cut short"u8.ToArray());

        await Assert.ThrowsAsync<InvalidDataException>(() => this.client.GetFileAsync(board, "Board Layout 250407 NTSC.png"));

        Assert.DoesNotContain(this.cache.AllFiles(), path => path.Contains($"{Path.DirectorySeparatorChar}Files{Path.DirectorySeparatorChar}", StringComparison.Ordinal));
    }

    // *** A DOWNLOAD ENDED WITH THE APP LEFT ITS PART FOR GOOD (2026-12-11). *** Each try wrote a
    // part named anew, and one iOS ends while suspended never reaches the line deleting it: a
    // 45-MB PCB's parts piled up. One part per file, written over by the next try.
    [Fact]
    public async Task A_part_left_by_a_download_never_finished_is_written_over_by_the_next()
    {
        BoardFile board = (await this.client.GetBoardAsync(Fixtures.BoardId)).Value;
        string stored = Path.Combine([this.cache.Path, .. DataTree.StoredFilePath(Fixtures.ImageSha256, "x.png").Split('/')]);
        Directory.CreateDirectory(Path.GetDirectoryName(stored)!);
        await File.WriteAllTextAsync(stored + ".part", "what a download ended with the app left");

        string path = await this.client.GetFileAsync(board, "Board Layout 250407 NTSC.png");

        Assert.Equal(Fixtures.ImageBytes, await File.ReadAllBytesAsync(path));
        Assert.DoesNotContain(this.cache.AllFiles(), file => file.EndsWith(".part", StringComparison.Ordinal));
    }

    // *** A STALLED DOWNLOAD NEVER ENDED (2026-12-11). *** HttpClient's time-out ends with the
    // headers: a connection gone quiet mid-file held every page waiting for that file. Given up
    // once nothing comes for a while, it says the connection, and the next ask tries anew.
    [Fact]
    public async Task A_download_that_stops_coming_is_given_up_and_the_next_ask_tries_again()
    {
        var client = new DataClient(new HttpClient(this.server), FakeServer.Root, this.cache.Path) { StallAfter = TimeSpan.FromMilliseconds(200) };
        BoardFile board = (await client.GetBoardAsync(Fixtures.BoardId)).Value;
        this.server.StallsMidBody = true;

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetFileAsync(board, "Board Layout 250407 NTSC.png").WaitAsync(TimeSpan.FromSeconds(10)));

        this.server.StallsMidBody = false;
        Assert.Equal(Fixtures.ImageBytes, await File.ReadAllBytesAsync(await client.GetFileAsync(board, "Board Layout 250407 NTSC.png")));
    }

    [Fact]
    public async Task Two_pages_asking_for_the_same_file_at_once_share_one_download()
    {
        BoardFile board = (await this.client.GetBoardAsync(Fixtures.BoardId)).Value;
        this.server.Gate = new TaskCompletionSource();

        Task<string> thumbnail = this.client.GetFileAsync(board, "Board Layout 250407 NTSC.png");
        Task<string> opened = this.client.GetFileAsync(board, "Board Layout 250407 NTSC.png");
        this.server.Gate.SetResult();

        Assert.Equal(await thumbnail, await opened);
        Assert.Single(this.server.Requests, r => r.Path.Contains("/Files/", StringComparison.Ordinal));
    }

    // The board list reads every board's file for its date while a board may be opened: one
    // download between them - and a later ask reads it again, for a newer one.
    [Fact]
    public async Task Two_pages_asking_for_the_same_board_at_once_share_one_download()
    {
        this.server.Gate = new TaskCompletionSource();

        Task<Loaded<BoardFile>> list = this.client.GetBoardAsync(Fixtures.BoardId);
        Task<Loaded<BoardFile>> opened = this.client.GetBoardAsync(Fixtures.BoardId);
        this.server.Gate.SetResult();

        Assert.Same((await list).Value, (await opened).Value);
        Assert.Single(this.server.Requests, r => r.Path.EndsWith("/board.json", StringComparison.Ordinal));

        await this.client.GetBoardAsync(Fixtures.BoardId);
        Assert.Equal(2, this.server.Requests.Count(r => r.Path.EndsWith("/board.json", StringComparison.Ordinal)));
    }

    // A page closed while the board downloads stops waiting; the download goes on for the other.
    [Fact]
    public async Task A_page_that_stops_waiting_for_a_board_leaves_it_to_the_other()
    {
        this.server.Gate = new TaskCompletionSource();
        using var closing = new CancellationTokenSource();

        Task<Loaded<BoardFile>> closed = this.client.GetBoardAsync(Fixtures.BoardId, closing.Token);
        Task<Loaded<BoardFile>> open = this.client.GetBoardAsync(Fixtures.BoardId);
        await closing.CancelAsync();
        this.server.Gate.SetResult();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => closed);
        Assert.Equal("250407", (await open).Value.BoardName);
    }

    // The same bytes, named once a picture and once a datasheet, are two files: the datasheet
    // asked for while the picture downloaded was handed the picture (2026-12-11).
    [Fact]
    public async Task The_same_bytes_under_two_extensions_at_once_are_two_files()
    {
        BoardFile board = (await this.client.GetBoardAsync(Fixtures.BoardId)).Value;
        this.server.Put(DataTree.StoredFilePath(Fixtures.ImageSha256, "x.pdf"), Fixtures.ImageBytes);
        this.server.Gate = new TaskCompletionSource();

        Task<string> picture = this.client.GetFileAsync(board, "Component images/6510.png");
        Task<string> datasheet = this.client.GetFileAsync(board, "Datasheets/6510.pdf");
        this.server.Gate.SetResult();

        Assert.Equal(".png", Path.GetExtension(await picture));
        Assert.Equal(".pdf", Path.GetExtension(await datasheet));
    }

    [Fact]
    public async Task A_file_the_board_does_not_list_is_refused()
    {
        BoardFile board = (await this.client.GetBoardAsync(Fixtures.BoardId)).Value;

        await Assert.ThrowsAsync<InvalidDataException>(() => this.client.GetFileAsync(board, "../../secret.png"));
    }

    [Fact]
    public void A_board_folder_in_the_cache_is_named_by_a_checksum_of_its_id()
    {
        Assert.Matches("^[0-9a-f]{16}$", DataClient.FolderNameFor("../../outside"));
        Assert.Equal(DataClient.FolderNameFor("Commodore/C64/250407"), DataClient.FolderNameFor(" /Commodore/C64/250407/ "));
    }

    // Owner request, 2026-12-13: "an option/checkbox for only downloading data updates over WiFi".
    // On mobile data with it on, a saved copy is shown as it is, the server not asked - and once
    // on Wi-Fi again, the update comes.
    [Fact]
    public async Task Updates_waiting_for_wifi_show_the_saved_copy_without_asking()
    {
        bool waiting = false;
        var client = new DataClient(new HttpClient(this.server), FakeServer.Root, this.cache.Path) { UpdatesWait = () => waiting };
        await client.GetMainFileAsync();
        await client.GetBoardAsync(Fixtures.BoardId);
        this.server.Put(DataTree.MainFilePath, Fixtures.MainJson(boardName: "renamed"), "\"v2\"");
        waiting = true;
        int asked = this.server.Requests.Count;

        Loaded<MainFile> main = await client.GetMainFileAsync();
        Loaded<BoardFile> board = await client.GetBoardAsync(Fixtures.BoardId);

        Assert.Equal(ReadFrom.SavedCopyUpdatesWaitForWifi, main.From);
        Assert.Equal("250407 (long board)", main.Value.Boards[0].BoardName);
        Assert.Equal(ReadFrom.SavedCopyUpdatesWaitForWifi, board.From);
        Assert.Equal(asked, this.server.Requests.Count);

        waiting = false;
        Assert.Equal("renamed", (await client.GetMainFileAsync()).Value.Boards[0].BoardName);
    }

    // What is not on the phone yet was asked for, and there is nothing else to show.
    [Fact]
    public async Task Updates_waiting_for_wifi_still_download_what_is_not_on_the_phone()
    {
        var client = new DataClient(new HttpClient(this.server), FakeServer.Root, this.cache.Path) { UpdatesWait = () => true };

        Loaded<BoardFile> board = await client.GetBoardAsync(Fixtures.BoardId);
        string path = await client.GetFileAsync(board.Value, "Board Layout 250407 NTSC.png");

        Assert.Equal(ReadFrom.Server, board.From);
        Assert.Equal(Fixtures.ImageBytes, await File.ReadAllBytesAsync(path, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Updates_waiting_for_wifi_ask_anew_for_a_saved_copy_that_will_not_read()
    {
        var client = new DataClient(new HttpClient(this.server), FakeServer.Root, this.cache.Path) { UpdatesWait = () => true };
        await client.GetMainFileAsync();
        await File.WriteAllTextAsync(Path.Combine(this.cache.Path, DataClient.MainCopyName), "{\"formatVersion\":", TestContext.Current.CancellationToken);

        Loaded<MainFile> main = await client.GetMainFileAsync();

        Assert.Equal(ReadFrom.Server, main.From);
        Assert.Equal(3, main.Value.Boards.Count);
    }

    // A board file that changed may name other bytes than before: once the cleanup that the change
    // asks for has run, what only the old one named is gone (CacheCleanupTests has the rule).
    [Fact]
    public async Task A_board_file_that_changed_lets_go_of_the_files_only_the_old_one_named()
    {
        var client = new DataClient(new HttpClient(this.server), FakeServer.Root, this.cache.Path) { CleanupAfter = TimeSpan.FromMilliseconds(1) };
        await client.GetMainFileAsync();
        string old = await client.GetFileAsync((await client.GetBoardAsync(Fixtures.BoardId)).Value, "Board Layout 250407 NTSC.png");
        File.SetLastWriteTimeUtc(old, DateTime.UtcNow.AddDays(-1));
        string newSha256 = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData("new bytes"u8.ToArray()));
        this.server.Put(DataTree.BoardFilePath(Fixtures.BoardId), Fixtures.BoardJson().Replace(Fixtures.ImageSha256, newSha256, StringComparison.Ordinal), "\"b2\"");

        await client.GetBoardAsync(Fixtures.BoardId);
        await client.CleanUpSoon();

        Assert.False(File.Exists(old));
        Assert.True(File.Exists(Path.Combine(this.cache.Path, DataClient.MainCopyName)));
        Assert.True(File.Exists(Path.Combine([this.cache.Path, .. DataClient.BoardCopyName(Fixtures.BoardId).Split('/')])));
    }

    // Owner request, 2026-12-13: what Settings shows - every byte the phone holds of the data.
    [Fact]
    public async Task What_the_phone_holds_is_counted_in_bytes()
    {
        Assert.Equal(0, this.client.SavedBytes());

        BoardFile board = (await this.client.GetBoardAsync(Fixtures.BoardId)).Value;
        await this.client.GetFileAsync(board, "Board Layout 250407 NTSC.png");

        Assert.Equal(this.cache.AllFiles().Sum(path => new FileInfo(path).Length), this.client.SavedBytes());
        Assert.True(this.client.SavedBytes() > Fixtures.ImageBytes.Length);
    }
}
