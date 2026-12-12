using Avalonia;
using CRT.Mobile.Controls;
using CRT.Mobile.Data;
using CRT.Mobile.Tests.Shared;
using CRT.Mobile.ViewModels;

namespace CRT.Mobile.Tests.ViewModels;

public sealed class SchematicViewModelTests : IDisposable
{
    private readonly TempFolder cache = new();
    private readonly FakeServer server = Fixtures.ServerWithBoard();
    private readonly PhoneSettings settings = new();

    public void Dispose()
    {
        this.server.Dispose();
        this.cache.Dispose();
    }

    private SchematicViewModel BoardLayout()
    {
        BoardFile board = Fixtures.Board();
        DataClient data = this.server.ClientCachingIn(this.cache.Path);
        return new SchematicViewModel(data, new RecordingNavigator(), this.settings, board, Fixtures.BoardTitle, board.Schematics[0], new BoardTraces(data, board));
    }

    [Fact]
    public void A_tap_on_a_component_marks_every_rectangle_it_has_on_this_schematic_only_and_opens_its_panel()
    {
        SchematicViewModel page = this.BoardLayout();

        page.SelectAtCommand.Execute(new ImageTap(new Point(150, 220), Reach: 5));

        Assert.Equal([new Rect(100, 200, 300, 80), new Rect(900, 200, 40, 40)], page.SelectedRects);
        Assert.Equal("U7 | CPU | 6510", page.Selected?.Title);
        Assert.False(page.ShowsHint);
    }

    [Fact]
    public void A_tap_beside_every_component_closes_the_panel()
    {
        SchematicViewModel page = this.BoardLayout();
        page.Select("U7");

        page.SelectAtCommand.Execute(new ImageTap(new Point(3000, 3000), Reach: 5));

        Assert.Null(page.Selected);
        Assert.Empty(page.SelectedRects);
        Assert.Null(page.CentreOn);
        Assert.True(page.ShowsHint);
    }

    // The picture centres the rectangle the finger chose - U7 has two, far apart - and, chosen
    // another way, all of them; chosen so again, it centres them again.
    [Fact]
    public void A_chosen_component_is_centred_on_the_rectangle_tapped_or_on_all_of_them()
    {
        SchematicViewModel page = this.BoardLayout();

        page.SelectAtCommand.Execute(new ImageTap(new Point(905, 210), Reach: 5));
        Assert.Equal(new Rect(900, 200, 40, 40), page.CentreOn?.Area);

        page.Select("U7");
        PictureFocus all = Assert.IsType<PictureFocus>(page.CentreOn);
        Assert.Equal(new Rect(100, 200, 840, 80), all.Area);

        page.Select("U7");
        Assert.NotSame(all, page.CentreOn);
    }

    // *** A TAP ON THE CHOSEN COMPONENT CHOSE IT AGAIN (owner request, 2026-12-11). *** It lets
    // it go - on any of its rectangles - and the next tap chooses it again.
    [Fact]
    public void A_tap_on_the_chosen_component_again_lets_it_go()
    {
        SchematicViewModel page = this.BoardLayout();

        page.SelectAtCommand.Execute(new ImageTap(new Point(150, 220), Reach: 5));
        Assert.NotNull(page.Selected);

        page.SelectAtCommand.Execute(new ImageTap(new Point(905, 210), Reach: 5));
        Assert.Null(page.Selected);
        Assert.Empty(page.SelectedRects);
        Assert.Null(page.CentreOn);
        Assert.True(page.ShowsHint);

        page.SelectAtCommand.Execute(new ImageTap(new Point(905, 210), Reach: 5));
        Assert.Equal("U7 | CPU | 6510", page.Selected?.Title);
    }

    [Fact]
    public void The_panel_opens_as_tall_as_it_was_last_left()
    {
        SchematicViewModel page = this.BoardLayout();

        page.KeepSheetShare(0.7);
        Assert.Equal(0.7, this.BoardLayout().SheetShare);

        page.KeepSheetShare(5);
        Assert.Equal(0.9, this.BoardLayout().SheetShare);
    }

    [Fact]
    public void The_schematic_colours_its_rectangles_as_the_board_says()
    {
        SchematicViewModel page = this.BoardLayout();

        Assert.Equal(0.30, ((Avalonia.Media.ISolidColorBrush)page.HighlightFill).Opacity, precision: 6);
        Assert.Equal(Avalonia.Media.Colors.Red, ((Avalonia.Media.ISolidColorBrush)page.HighlightStroke).Color);
    }
}
