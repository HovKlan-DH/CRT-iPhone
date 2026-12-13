using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using CRT.Mobile.Controls;
using CRT.Mobile.Tests.Shared;

namespace CRT.Mobile.Tests.Controls;

public sealed class ZoomImageTests
{
    // *** ON THE IPHONE A PINCH ZOOMED A FRACTION AND STOPPED (2026-12-11). ***
    // NavigationPage's swipe-back took any finger that moved a few points sideways, and the
    // picture lost it. So: the picture inside the pages, as the app shows it, and a pinch whose
    // fingers move sideways - in to twice the zoom, then back out to the whole picture. The zoom
    // is read from a tap's reach, which shrinks as the picture grows.
    [Fact]
    public void A_pinch_inside_the_pages_zooms_all_the_way_in_and_back_out()
    {
        UiTest.Run(() =>
        {
            var taps = new List<ImageTap>();
            using var bitmap = new WriteableBitmap(new PixelSize(2000, 2000), new Vector(96, 96));
            var picture = new ZoomImage { Source = bitmap, TapCommand = new RelayCommand<ImageTap>(tap => taps.Add(tap!)) };
            Window window = UiTest.ShowInPages(new ContentPage { Content = picture });

            try
            {
                Assert.True(picture.Bounds.Width > 300, $"The picture was laid out {picture.Bounds.Size}.");

                var touch = new Touch(window);
                var middle = new Point(picture.Bounds.Width / 2, picture.Bounds.Height / 2);
                double wholeReach = ZoomImageTests.TapReach(touch, picture, middle, taps);

                ZoomImageTests.Pinch(touch, picture, middle, fromSpread: 100, toSpread: 200);
                Assert.Equal(wholeReach / 2, ZoomImageTests.TapReach(touch, picture, middle, taps), precision: 3);

                ZoomImageTests.Pinch(touch, picture, middle, fromSpread: 200, toSpread: 100);
                Assert.Equal(wholeReach, ZoomImageTests.TapReach(touch, picture, middle, taps), precision: 3);
            }
            finally
            {
                window.Close();
            }
        });
    }

    // "Center this component after showing the panel ... it should not change zoom level" (owner
    // request, 2026-12-11): the part asked for comes to the middle of what the panel, opening at
    // the same time, leaves of the picture.
    [Fact]
    public void A_part_to_centre_comes_to_the_middle_of_what_the_opened_panel_leaves_at_the_same_zoom()
    {
        UiTest.Run(() =>
        {
            using var bitmap = new WriteableBitmap(new PixelSize(2000, 1000), new Vector(96, 96));
            var picture = new ZoomImage { Source = bitmap, GlideTime = TimeSpan.Zero };
            var panel = new Border { Height = 300, IsVisible = false };
            var layout = new Grid { RowDefinitions = new RowDefinitions("*,Auto") };
            layout.Children.Add(picture);
            layout.Children.Add(panel);
            Grid.SetRow(panel, 1);
            Window window = UiTest.ShowInPages(new ContentPage { Content = layout });

            try
            {
                var touch = new Touch(window);
                var middle = new Point(picture.Bounds.Width / 2, picture.Bounds.Height / 2);
                ZoomImageTests.Tap(touch, picture, middle);
                ZoomImageTests.Tap(touch, picture, middle);
                double scale = ZoomImageTests.ScaleOf(picture);
                double fullHeight = picture.Bounds.Height;

                // Low on the picture: centred before the panel took its room, it would stop short
                // at the picture's bottom edge - and stay short; in what the panel leaves, it
                // comes all the way to the middle.
                var part = new Rect(1150, 675, 100, 50);
                picture.CentreOn = new PictureFocus(part);
                panel.IsVisible = true;
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(fullHeight - 300, picture.Bounds.Height, tolerance: 1);
                Assert.Equal(scale, ZoomImageTests.ScaleOf(picture), precision: 6);
                Point centre = picture.OnScreen(part.Center);
                Assert.Equal(picture.Bounds.Width / 2, centre.X, precision: 3);
                Assert.Equal(picture.Bounds.Height / 2, centre.Y, precision: 3);

                // The same part asked for again, after the picture was moved: back in the middle.
                ZoomImageTests.Drag(touch, picture, new Point(100, 100), new Vector(60, 40));
                Assert.NotEqual(picture.Bounds.Width / 2, picture.OnScreen(part.Center).X, precision: 3);
                picture.CentreOn = new PictureFocus(part);
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(picture.Bounds.Width / 2, picture.OnScreen(part.Center).X, precision: 3);
            }
            finally
            {
                window.Close();
            }
        });
    }

#if DEBUG
    // CRT_START's "zoom:" (StartShortcut), for the App Store screenshots: that many times the
    // whole picture, the point in the middle.
    [Fact]
    public void The_start_shortcuts_zoom_puts_the_point_in_the_middle_at_times_the_whole_picture()
    {
        UiTest.Run(() =>
        {
            using var bitmap = new WriteableBitmap(new PixelSize(2000, 2000), new Vector(96, 96));
            var picture = new ZoomImage { Source = bitmap };
            Window window = UiTest.ShowInPages(new ContentPage { Content = picture });

            try
            {
                double whole = ZoomImageTests.ScaleOf(picture);
                var spot = new Point(1300, 1000);

                picture.ZoomForStart(spot, 3);

                Assert.Equal(whole * 3, ZoomImageTests.ScaleOf(picture), precision: 6);
                Point centre = picture.OnScreen(spot);
                Assert.Equal(picture.Bounds.Width / 2, centre.X, precision: 3);
                Assert.Equal(picture.Bounds.Height / 2, centre.Y, precision: 3);
            }
            finally
            {
                window.Close();
            }
        });
    }
#endif

    // The whole picture in view: a finger swiped sideways goes to the next picture or the one
    // before (owner request, 2026-12-11), and one moved up or down does neither.
    [Fact]
    public void A_whole_picture_swiped_sideways_goes_to_the_next_or_the_one_before()
    {
        UiTest.Run(() =>
        {
            int next = 0, previous = 0;
            using var bitmap = new WriteableBitmap(new PixelSize(2000, 1000), new Vector(96, 96));
            var picture = new ZoomImage { Source = bitmap, NextCommand = new RelayCommand(() => next++), PreviousCommand = new RelayCommand(() => previous++) };
            Window window = UiTest.ShowInPages(new ContentPage { Content = picture });

            try
            {
                var touch = new Touch(window);
                var middle = new Point(picture.Bounds.Width / 2, picture.Bounds.Height / 2);

                ZoomImageTests.Drag(touch, picture, middle, new Vector(-80, 6));
                Assert.Equal((1, 0), (next, previous));

                ZoomImageTests.Drag(touch, picture, middle, new Vector(80, 0));
                ZoomImageTests.Drag(touch, picture, middle, new Vector(0, 120));
                Assert.Equal((1, 1), (next, previous));
            }
            finally
            {
                window.Close();
            }
        });
    }

    // Zoomed in, a finger on the picture drags it as ever; one beside it - the dark round a wide
    // picture - swipes.
    [Fact]
    public void Zoomed_in_a_finger_on_the_picture_moves_it_and_one_beside_it_swipes()
    {
        UiTest.Run(() =>
        {
            int next = 0;
            var taps = new List<ImageTap>();
            using var bitmap = new WriteableBitmap(new PixelSize(4000, 500), new Vector(96, 96));
            var picture = new ZoomImage
            {
                Source = bitmap,
                NextCommand = new RelayCommand(() => next++),
                TapCommand = new RelayCommand<ImageTap>(tap => taps.Add(tap!)),
            };
            Window window = UiTest.ShowInPages(new ContentPage { Content = picture });

            try
            {
                var touch = new Touch(window);
                var middle = new Point(picture.Bounds.Width / 2, picture.Bounds.Height / 2);
                ZoomImageTests.Pinch(touch, picture, middle, fromSpread: 50, toSpread: 200);

                // Dragged 80 points left, the picture's pixel under the middle is 80 / zoom further
                // right - the zoom read from a tap's reach (14 points at zoom 1).
                ImageTap before = ZoomImageTests.TapAt(touch, picture, middle, taps);
                ZoomImageTests.Drag(touch, picture, middle, new Vector(-80, 0));
                ImageTap after = ZoomImageTests.TapAt(touch, picture, middle, taps);
                Assert.Equal(0, next);
                Assert.Equal(80 * before.Reach / 14, after.Point.X - before.Point.X, precision: 1);

                ZoomImageTests.Drag(touch, picture, new Point(middle.X, 20), new Vector(-80, 0));
                Assert.Equal(1, next);
            }
            finally
            {
                window.Close();
            }
        });
    }

    // *** SWIPING QUICKLY THROUGH BASELINES ZOOMED IN (2026-12-11). ***
    // Avalonia's touch device counts a second touch soon after the first, and near it, as a
    // double click - a swipe included - and the picture took that for a double tap. Two swipes
    // in a row, and a swipe with a tap at once after it, must each do only what they are; two
    // quick taps zoom in and out; two slow ones do not. Zoomed in, a finger on the picture moves
    // it rather than swiping - which tells the zoom here.
    [Fact]
    public void Only_two_quick_taps_are_a_double_tap()
    {
        UiTest.Run(() =>
        {
            int next = 0;
            using var bitmap = new WriteableBitmap(new PixelSize(2000, 1000), new Vector(96, 96));
            var picture = new ZoomImage { Source = bitmap, NextCommand = new RelayCommand(() => next++) };
            Window window = UiTest.ShowInPages(new ContentPage { Content = picture });

            try
            {
                var touch = new Touch(window);
                var middle = new Point(picture.Bounds.Width / 2, picture.Bounds.Height / 2);
                var left = new Vector(-80, 0);

                ZoomImageTests.Drag(touch, picture, middle, left);
                ZoomImageTests.Drag(touch, picture, middle, left);
                Assert.Equal(2, next);

                ZoomImageTests.Tap(touch, picture, middle);
                ZoomImageTests.Drag(touch, picture, middle, left);
                Assert.Equal(3, next);

                ZoomImageTests.Tap(touch, picture, middle);
                ZoomImageTests.Tap(touch, picture, middle);
                ZoomImageTests.Drag(touch, picture, middle, left);
                Assert.Equal(3, next);

                ZoomImageTests.Tap(touch, picture, middle);
                ZoomImageTests.Tap(touch, picture, middle);
                ZoomImageTests.Drag(touch, picture, middle, left);
                Assert.Equal(4, next);

                ZoomImageTests.Tap(touch, picture, middle);
                Thread.Sleep(400);
                ZoomImageTests.Tap(touch, picture, middle);
                ZoomImageTests.Drag(touch, picture, middle, left);
                Assert.Equal(5, next);
            }
            finally
            {
                window.Close();
            }
        });
    }

    // *** A DOUBLE TAP ZOOMED IN ON THE WRONG SPOT (2026-12-11). *** Its first tap acts at once -
    // a tap waiting for a possible second one was refused by the owner - and on a schematic it
    // opens the component's panel, which moves the picture: the second tap zoomed in on whatever
    // was under the finger by then. It zooms in on the spot the first tap was on, brought under
    // the finger, and is no tap of its own.
    [Fact]
    public void A_double_tap_zooms_in_on_the_spot_its_first_tap_was_on()
    {
        UiTest.Run(() =>
        {
            var taps = new List<ImageTap>();
            using var bitmap = new WriteableBitmap(new PixelSize(2000, 2000), new Vector(96, 96));
            var panel = new Border { Height = 300, IsVisible = false };
            var picture = new ZoomImage
            {
                Source = bitmap,
                TapCommand = new RelayCommand<ImageTap>(tap =>
                {
                    taps.Add(tap!);
                    panel.IsVisible = true;
                }),
            };
            var layout = new Grid { RowDefinitions = new RowDefinitions("*,Auto") };
            layout.Children.Add(picture);
            layout.Children.Add(panel);
            Grid.SetRow(panel, 1);
            Window window = UiTest.ShowInPages(new ContentPage { Content = layout });

            try
            {
                var touch = new Touch(window);
                var spot = new Point(picture.Bounds.Width / 2, picture.Bounds.Height / 2);

                ZoomImageTests.Tap(touch, picture, spot);
                ImageTap first = Assert.Single(taps);
                Dispatcher.UIThread.RunJobs();
                double whole = ZoomImageTests.ScaleOf(picture);
                Assert.NotEqual(spot.Y, picture.OnScreen(first.Point).Y, precision: 3);

                ZoomImageTests.Tap(touch, picture, spot);

                Assert.Single(taps);
                Assert.Equal(4 * whole, ZoomImageTests.ScaleOf(picture), precision: 6);
                Assert.Equal(spot.X, picture.OnScreen(first.Point).X, precision: 3);
                Assert.Equal(spot.Y, picture.OnScreen(first.Point).Y, precision: 3);
            }
            finally
            {
                window.Close();
            }
        });
    }

    // *** A DOUBLE TAP MEANT TO GO OUT WENT IN (2026-12-11). *** Zoomed in slightly with the
    // panel open, its first tap closed the panel, and the picture, given that room, was whole -
    // so the double tap zoomed in. It goes by the picture as it was before the first tap.
    [Fact]
    public void A_double_tap_goes_by_the_zoom_before_its_first_tap()
    {
        UiTest.Run(() =>
        {
            // Tall, so the panel's room changes the whole picture's size.
            using var bitmap = new WriteableBitmap(new PixelSize(1000, 4000), new Vector(96, 96));
            var panel = new Border { Height = 300 };
            var picture = new ZoomImage
            {
                Source = bitmap,
                TapCommand = new RelayCommand<ImageTap>(_ => panel.IsVisible = false),
            };
            var layout = new Grid { RowDefinitions = new RowDefinitions("*,Auto") };
            layout.Children.Add(picture);
            layout.Children.Add(panel);
            Grid.SetRow(panel, 1);
            Window window = UiTest.ShowInPages(new ContentPage { Content = layout });

            try
            {
                var touch = new Touch(window);
                var spot = new Point(picture.Bounds.Width / 2, picture.Bounds.Height / 2);
                double small = ZoomImageTests.ScaleOf(picture);

                window.MouseWheel(picture.TranslatePoint(spot, window)!.Value, new Vector(0, 1));
                Assert.Equal(1.25 * small, ZoomImageTests.ScaleOf(picture), precision: 6);

                ZoomImageTests.Tap(touch, picture, spot);
                Dispatcher.UIThread.RunJobs();
                double whole = Math.Min(picture.Bounds.Width / 1000, picture.Bounds.Height / 4000);
                Assert.True(whole > 1.25 * small, "The panel's room makes the slight zoom whole.");

                ZoomImageTests.Tap(touch, picture, spot);

                Assert.Equal(whole, ZoomImageTests.ScaleOf(picture), precision: 6);
            }
            finally
            {
                window.Close();
            }
        });
    }

    // *** A PICTURE THAT COULD NOT BE HAD LEFT THE SWIPES DEAD (2026-12-11). *** With no picture
    // a swipe across the viewer did nothing; and a step that brought none either - offline, two
    // baselines in a row not on the phone - was never over: the bar's swipes no longer moved the
    // picture, and the next one to come slid in from that step's side.
    [Fact]
    public void An_empty_viewer_swipes_and_a_step_that_brings_no_picture_ends()
    {
        UiTest.Run(() =>
        {
            int next = 0;
            using var bitmap = new WriteableBitmap(new PixelSize(2000, 1000), new Vector(96, 96));
            var picture = new ZoomImage
            {
                NextCommand = new AsyncRelayCommand(() =>
                {
                    next++;
                    return Task.CompletedTask;
                }),
            };
            Window window = UiTest.ShowInPages(new ContentPage { Content = picture });

            try
            {
                var touch = new Touch(window);
                var middle = new Point(picture.Bounds.Width / 2, picture.Bounds.Height / 2);

                ZoomImageTests.Drag(touch, picture, middle, new Vector(-80, 0));
                Assert.Equal(1, next);

                // The picture fits the width: drawn from the left edge, not from the right.
                picture.Source = bitmap;
                Assert.Equal(0, picture.OnScreen(default).X, precision: 3);

                picture.FollowSwipe(30);
                Assert.Equal(30, picture.OnScreen(default).X, precision: 3);
            }
            finally
            {
                window.Close();
            }
        });
    }

    // *** A SWIPE AND A TAP ON THE BAR'S BUTTON AT ONCE BROUGHT THE OLD PICTURE BACK (2026-12-11). ***
    // The swipe's step, its picture dropped for the button's, counted as one that brought none:
    // the picture slid out came back, and the button's then came without sliding in. The swiped
    // step ends once no step is under way.
    [Fact]
    public void A_swiped_step_waits_for_a_later_one_by_the_buttons()
    {
        UiTest.Run(() =>
        {
            var swiped = new TaskCompletionSource();
            var tapped = new TaskCompletionSource();
            using var first = new WriteableBitmap(new PixelSize(2000, 1000), new Vector(96, 96));
            using var second = new WriteableBitmap(new PixelSize(2000, 1000), new Vector(96, 96));
            var picture = new ZoomImage
            {
                Source = first,
                NextCommand = new AsyncRelayCommand(() => swiped.Task),
                PreviousCommand = new AsyncRelayCommand(() => tapped.Task),
            };
            Window window = UiTest.ShowInPages(new ContentPage { Content = picture });

            try
            {
                var touch = new Touch(window);
                var middle = new Point(picture.Bounds.Width / 2, picture.Bounds.Height / 2);

                ZoomImageTests.Drag(touch, picture, middle, new Vector(-80, 0));
                picture.PreviousCommand.Execute(null);
                swiped.SetResult();
                Dispatcher.UIThread.RunJobs();

                // The button's picture comes - sliding in, from the right.
                picture.Source = second;
                Assert.Equal(picture.Bounds.Width, picture.OnScreen(default).X, precision: 3);
                tapped.SetResult();
            }
            finally
            {
                window.Close();
            }
        });
    }

    private static void Tap(Touch touch, ZoomImage picture, Point at) => touch.Release(picture, touch.Press(picture, at), at);

    // Screen points per picture pixel.
    private static double ScaleOf(ZoomImage picture) => (picture.OnScreen(new Point(1000, 0)).X - picture.OnScreen(default).X) / 1000;

    // One finger from the point, moved by `by` in steps of about 2 points, as a hand does - a
    // 20-point jump gets past the swipe-back that a phone's small steps meet - and lifted.
    private static void Drag(Touch touch, ZoomImage picture, Point from, Vector by)
    {
        var finger = touch.Press(picture, from);
        int steps = Math.Max(1, (int)Math.Ceiling(by.Length / 2));

        for (int step = 1; step <= steps; step++)
            touch.Move(picture, finger, from + (by * step / steps));

        touch.Release(picture, finger, from + by);
    }

    // Two fingers either side of the middle, moving apart or together by turns, as a hand does -
    // each step 10 points sideways, past the swipe-back's threshold. The swipe-back follows the
    // finger pressed last, so it is the one that matters.
    private static void Pinch(Touch touch, ZoomImage picture, Point middle, double fromSpread, double toSpread)
    {
        Point left = new(middle.X - (fromSpread / 2), middle.Y);
        Point right = new(middle.X + (fromSpread / 2), middle.Y);
        var first = touch.Press(picture, left);
        var second = touch.Press(picture, right);

        const int Steps = 5;

        for (int step = 1; step <= Steps; step++)
        {
            double half = (fromSpread + ((toSpread - fromSpread) * step / Steps)) / 2;
            left = new Point(middle.X - half, middle.Y);
            right = new Point(middle.X + half, middle.Y);
            touch.Move(picture, first, left);
            touch.Move(picture, second, right);
        }

        touch.Release(picture, first, left);
        touch.Release(picture, second, right);
    }

    // A tap at the point, and the reach the picture gave it.
    private static double TapReach(Touch touch, ZoomImage picture, Point at, List<ImageTap> taps) =>
        ZoomImageTests.TapAt(touch, picture, at, taps).Reach;

    // A tap at the point, as the picture handed it on.
    private static ImageTap TapAt(Touch touch, ZoomImage picture, Point at, List<ImageTap> taps)
    {
        int before = taps.Count;
        touch.Release(picture, touch.Press(picture, at), at);
        Assert.Equal(before + 1, taps.Count);
        return taps[^1];
    }
}
