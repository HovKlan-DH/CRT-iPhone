using Avalonia;
using CRT.Mobile.Logic;

namespace CRT.Mobile.Tests.Logic;

public sealed class ZoomViewTests
{
    // A 6000 x 3000 schematic on a 400 x 800 phone screen, held upright.
    private static ZoomView Upright()
    {
        var view = new ZoomView();
        view.SetViewport(new Size(400, 800));
        view.SetImage(new Size(6000, 3000));
        return view;
    }

    [Fact]
    public void A_new_picture_is_shown_whole_and_centred()
    {
        ZoomView view = ZoomViewTests.Upright();

        Assert.Equal(400.0 / 6000, view.Scale, precision: 9);
        Assert.Equal(new Vector(0, 300), view.Offset);
    }

    // Zoomed far enough to cover the screen both ways - a picture still shorter than the screen
    // is centred instead (the next test).
    [Fact]
    public void A_pinch_keeps_the_point_between_the_fingers_where_it_is()
    {
        ZoomView view = ZoomViewTests.Upright();
        var fingers = new Point(150, 380);
        Point before = view.ToImage(fingers);

        view.ZoomAt(fingers, 5);

        Point after = view.ToImage(fingers);
        Assert.Equal(before.X, after.X, precision: 6);
        Assert.Equal(before.Y, after.Y, precision: 6);
    }

    [Fact]
    public void A_picture_still_shorter_than_the_screen_stays_centred_while_zooming()
    {
        ZoomView view = ZoomViewTests.Upright();

        view.ZoomAt(new Point(150, 380), 3);

        Assert.Equal((800 - (3000 * view.Scale)) / 2, view.Offset.Y, precision: 6);
    }

    [Fact]
    public void The_zoom_stops_at_the_whole_picture_and_at_the_closest_zoom()
    {
        ZoomView view = ZoomViewTests.Upright();

        view.ZoomAt(new Point(200, 400), 0.1);
        Assert.True(view.IsFitted);

        view.ZoomAt(new Point(200, 400), 1000);
        Assert.Equal(ZoomView.MostZoom, view.Scale);
    }

    [Fact]
    public void Dragging_never_leaves_a_gap_at_an_edge_the_picture_covers()
    {
        ZoomView view = ZoomViewTests.Upright();
        view.ZoomAt(new Point(200, 400), 10);

        view.PanBy(new Vector(1e6, 1e6));
        Assert.Equal(new Vector(0, 0), view.Offset);

        view.PanBy(new Vector(-1e7, -1e7));
        Assert.Equal(400 - (6000 * view.Scale), view.Offset.X, precision: 6);
        Assert.Equal(800 - (3000 * view.Scale), view.Offset.Y, precision: 6);
    }

    [Fact]
    public void Turning_the_phone_keeps_a_whole_picture_whole()
    {
        ZoomView view = ZoomViewTests.Upright();

        view.SetViewport(new Size(800, 400));

        Assert.True(view.IsFitted);
        Assert.Equal(800.0 / 6000, view.Scale, precision: 9);
    }

    [Fact]
    public void Turning_the_phone_keeps_the_zoom_and_what_was_in_the_middle()
    {
        ZoomView view = ZoomViewTests.Upright();
        view.ZoomAt(new Point(200, 400), 5);
        double scale = view.Scale;
        Point middle = view.ToImage(new Point(200, 400));

        view.SetViewport(new Size(800, 400));

        Assert.Equal(scale, view.Scale, precision: 9);
        Point after = view.ToImage(new Point(400, 200));
        Assert.Equal(middle.X, after.X, precision: 6);
        Assert.Equal(middle.Y, after.Y, precision: 6);
    }

    // A chosen component brought to the middle, at the zoom it is at (owner request, 2026-12-11) -
    // or as near as the picture's edges let it come.
    [Fact]
    public void Centring_a_point_keeps_the_zoom_and_stops_at_the_pictures_edges()
    {
        ZoomView view = ZoomViewTests.Upright();
        view.ZoomAt(new Point(200, 400), 6);
        double scale = view.Scale;

        view.PanTo(view.OffsetCentring(new Point(3000, 1500)));
        Assert.Equal(scale, view.Scale);
        Assert.Equal(new Point(3000, 1500), view.ToImage(new Point(200, 400)));

        // Where a glide aims: already at the edge, so it slows into a place it stays.
        Assert.Equal(new Vector(0, 0), view.OffsetCentring(new Point(100, 100)));
    }
}
