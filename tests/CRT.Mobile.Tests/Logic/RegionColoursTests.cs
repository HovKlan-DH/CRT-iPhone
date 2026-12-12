using CRT.Mobile.Data;
using CRT.Mobile.Logic;

namespace CRT.Mobile.Tests.Logic;

// The desktop CRT's region colours: RegionColors.Of, RegionChoice.ColorsOf and OwnNumberOf, and
// App.axaml's Schematics_Region_* defaults.
public sealed class RegionColoursTests
{
    private static readonly string[] Regions = ["PAL", "Japan", "NTSC", "Euro", "A", "B", "C"];

    [Fact]
    public void Pal_and_ntsc_take_the_desktops_colours()
    {
        var board = new BoardFile();

        Assert.Equal(("#BC5454", "#FFFFFF"), RegionColours.Of(board, RegionColoursTests.Regions, "PAL"));
        Assert.Equal(("#CBD6E5", "#000000"), RegionColours.Of(board, RegionColoursTests.Regions, "ntsc"));
    }

    [Fact]
    public void A_boards_other_regions_take_four_colours_in_turn_by_their_place_among_them()
    {
        var board = new BoardFile();

        Assert.Equal(("#2C8453", "#FFFFFF"), RegionColours.Of(board, RegionColoursTests.Regions, "Japan"));
        Assert.Equal(("#7E57C2", "#FFFFFF"), RegionColours.Of(board, RegionColoursTests.Regions, "Euro"));
        Assert.Equal(("#E0912F", "#000000"), RegionColours.Of(board, RegionColoursTests.Regions, "A"));
        Assert.Equal(("#3A7CA5", "#FFFFFF"), RegionColours.Of(board, RegionColoursTests.Regions, "B"));
        Assert.Equal(("#2C8453", "#FFFFFF"), RegionColours.Of(board, RegionColoursTests.Regions, "C"));
    }

    [Fact]
    public void A_boards_own_colours_win_with_the_text_that_reads_best_when_it_gives_none()
    {
        var board = new BoardFile
        {
            RegionColors =
            [
                new RegionColorRow { Region = " pal ", Background = "#ffff00", Text = "" },
                new RegionColorRow { Region = "Japan", Background = "#102030", Text = "" },
                new RegionColorRow { Region = "Euro", Background = "#102030", Text = "#ff0000" },
            ],
        };

        Assert.Equal(("#FFFF00", "#000000"), RegionColours.Of(board, RegionColoursTests.Regions, "PAL"));
        Assert.Equal(("#102030", "#FFFFFF"), RegionColours.Of(board, RegionColoursTests.Regions, "Japan"));
        Assert.Equal(("#102030", "#FF0000"), RegionColours.Of(board, RegionColoursTests.Regions, "Euro"));
    }

    [Fact]
    public void A_colour_that_is_not_one_or_a_region_the_board_does_not_have_is_left_out()
    {
        var board = new BoardFile
        {
            RegionColors =
            [
                new RegionColorRow { Region = "PAL", Background = "red", Text = "" },
                new RegionColorRow { Region = "NTSC", Background = "#102030", Text = "" },
            ],
        };

        Assert.Equal(("#BC5454", "#FFFFFF"), RegionColours.Of(board, RegionColoursTests.Regions, "PAL"));
        Assert.Equal(("#CBD6E5", "#000000"), RegionColours.Of(board, ["PAL"], "NTSC"));
    }
}
