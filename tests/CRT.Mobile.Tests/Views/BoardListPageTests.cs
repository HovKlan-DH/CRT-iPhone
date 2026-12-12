using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CRT.Mobile.Data;
using CRT.Mobile.Logic;
using CRT.Mobile.Tests.Shared;
using CRT.Mobile.ViewModels;
using CRT.Mobile.Views;

namespace CRT.Mobile.Tests.Views;

public sealed class BoardListPageTests : IDisposable
{
    private readonly TempFolder cache = new();
    private readonly FakeServer server = new();

    public void Dispose()
    {
        this.server.Dispose();
        this.cache.Dispose();
    }

    // The boards' dates come one by one after the list shows (BoardListViewModel). Each row has
    // its date's line from the start, so a date coming moves nothing (owner request, 2026-12-12:
    // "the UI flickers a little ... Can this please be more stable and not flicker?") - shown only
    // once read, a row grew by a line, and every row under it moved down.
    [Fact]
    public void A_date_coming_moves_no_row()
    {
        UiTest.Run(() =>
        {
            var settings = new PhoneSettings();
            var hardware = new HardwareGroup("Commodore 64",
            [
                new BoardListing { BoardId = "Commodore/C64/250407", HardwareName = "Commodore 64", BoardName = "250407 (long board)" },
                new BoardListing { BoardId = "Commodore/C64/250425", BoardName = "250425 (long board)", HardwareNotes = "The second long board" },
                new BoardListing { BoardId = "Commodore/C64/250469", BoardName = "250469 (short board)" },
            ]);
            using var boards = new BoardListViewModel(this.server.ClientCachingIn(this.cache.Path), new RecordingNavigator(), settings, UsageServer.Off(settings), hardware);
            var page = new BoardListPage { DataContext = boards };
            Window window = UiTest.ShowInPages(page);

            try
            {
                List<Rect> before = BoardListPageTests.Rows(page);
                Assert.Equal(3, before.Count);
                Assert.All(BoardListPageTests.DateLines(page), line => Assert.Equal(0, line.Opacity));

                boards.Boards[0].DateText = "Data from 2026-November-22";
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(before, BoardListPageTests.Rows(page));

                boards.Boards[1].DateText = "Data from 2026-December-1";
                boards.Boards[2].DateText = "Data from 2026-October-3";
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(before, BoardListPageTests.Rows(page));
                Assert.All(BoardListPageTests.DateLines(page), line => Assert.Contains("dated", line.Classes));
            }
            finally
            {
                window.Close();
            }
        });
    }

    // Each board's row, where it is on the page.
    private static List<Rect> Rows(BoardListPage page) =>
        page.GetVisualDescendants().OfType<Button>().Where(button => button.Classes.Contains("row"))
            .Select(row => new Rect(row.TranslatePoint(default, page)!.Value, row.Bounds.Size))
            .ToList();

    private static List<TextBlock> DateLines(BoardListPage page) =>
        page.GetVisualDescendants().OfType<TextBlock>().Where(text => text.Name == "DateLine").ToList();
}
