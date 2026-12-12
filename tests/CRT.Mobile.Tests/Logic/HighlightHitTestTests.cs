using Avalonia;
using CRT.Mobile.Data;
using CRT.Mobile.Logic;

namespace CRT.Mobile.Tests.Logic;

public sealed class HighlightHitTestTests
{
    private static HighlightRow Rect(string label, int x, int y, int width, int height) =>
        new() { BoardLabel = label, X = x, Y = y, Width = width, Height = height };

    [Fact]
    public void Of_two_rectangles_holding_the_tap_the_smaller_wins()
    {
        HighlightRow[] highlights = [HighlightHitTestTests.Rect("U7", 0, 0, 400, 400), HighlightHitTestTests.Rect("R1", 100, 100, 20, 20)];

        Assert.Equal("R1", HighlightHitTest.LabelAt(highlights, new Point(110, 110), reach: 0));
        Assert.Equal("U7", HighlightHitTest.LabelAt(highlights, new Point(300, 300), reach: 0));
    }

    [Fact]
    public void A_rectangle_holding_the_tap_beats_a_nearer_small_one_beside_it()
    {
        HighlightRow[] highlights = [HighlightHitTestTests.Rect("R1", 0, 0, 10, 10), HighlightHitTestTests.Rect("U7", 12, 0, 400, 400)];

        Assert.Equal("U7", HighlightHitTest.LabelAt(highlights, new Point(13, 5), reach: 50));
    }

    [Fact]
    public void A_tap_beside_every_rectangle_takes_the_nearest_within_reach()
    {
        HighlightRow[] highlights = [HighlightHitTestTests.Rect("R1", 0, 0, 10, 10), HighlightHitTestTests.Rect("R2", 40, 0, 10, 10)];

        Assert.Equal("R2", HighlightHitTest.LabelAt(highlights, new Point(32, 5), reach: 20));
        Assert.Null(HighlightHitTest.LabelAt(highlights, new Point(25, 100), reach: 20));
    }

    [Fact]
    public void A_rectangle_with_a_negative_size_is_the_same_rectangle()
    {
        Assert.Equal(new Rect(70, 80, 30, 20), HighlightHitTest.RectOf(HighlightHitTestTests.Rect("C1", 100, 100, -30, -20)));
    }
}
