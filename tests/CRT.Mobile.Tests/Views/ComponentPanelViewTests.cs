using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CRT.Mobile.Data;
using CRT.Mobile.Tests.Shared;
using CRT.Mobile.ViewModels;
using CRT.Mobile.Views;

namespace CRT.Mobile.Tests.Views;

public sealed class ComponentPanelViewTests : IDisposable
{
    private readonly TempFolder cache = new();
    private readonly FakeServer server = Fixtures.ServerWithBoard();

    public void Dispose()
    {
        this.server.Dispose();
        this.cache.Dispose();
    }

    // The line at the top saying how many pins have a baseline takes the panel down to the pins.
    [Fact]
    public void Tapping_the_baselines_line_scrolls_the_pins_to_the_top()
    {
        UiTest.Run(() =>
        {
            using var panel = new ComponentPanel(this.server.ClientCachingIn(this.cache.Path), new RecordingNavigator(), new PhoneSettings(), Fixtures.Board(), Fixtures.BoardTitle, "U7");
            var view = new ComponentPanelView { DataContext = panel };
            var window = new Window { Width = 400, Height = 300, Content = view };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            try
            {
                ScrollViewer scroller = view.FindControl<ScrollViewer>("Scroller")!;
                StackPanel pins = view.FindControl<StackPanel>("PinsSection")!;
                Button link = view.FindControl<Button>("BaselinesLink")!;
                Assert.True(link.IsVisible);

                // The strip comes first, so the link is scrolled to first, as a finger would.
                link.BringIntoView();
                Dispatcher.UIThread.RunJobs();
                double before = scroller.Offset.Y;
                double linkBottom = link.TranslatePoint(new Point(0, link.Bounds.Height), window)!.Value.Y;
                Assert.True(linkBottom <= window.Height, $"the link ends at {linkBottom}, below the window's {window.Height}");

                new Touch(window).Tap(link);

                Assert.True(scroller.Offset.Y > before);
                Assert.Equal(0, pins.TranslatePoint(default, scroller)!.Value.Y, tolerance: 1);
            }
            finally
            {
                window.Close();
            }
        });
    }

    // The strip of pictures and baselines, then right under it the box with the baselines line
    // and the region buttons (owner request, 2026-12-11: "directly below the new Pictures and
    // oscilloscope baselines"), then the files.
    [Fact]
    public void The_baselines_and_regions_box_comes_right_under_the_strip_and_before_the_files()
    {
        UiTest.Run(() =>
        {
            using var panel = new ComponentPanel(this.server.ClientCachingIn(this.cache.Path), new RecordingNavigator(), new PhoneSettings(), Fixtures.Board(), Fixtures.BoardTitle, "U7");
            var view = new ComponentPanelView { DataContext = panel };
            var window = new Window { Width = 400, Height = 2000, Content = view };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            try
            {
                ScrollViewer strip = view.FindControl<ScrollViewer>("Strip")!;
                Button link = view.FindControl<Button>("BaselinesLink")!;
                TextBlock files = view.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == "Component local files");

                double stripBottom = strip.TranslatePoint(new Point(0, strip.Bounds.Height), view)!.Value.Y;
                double linkTop = link.TranslatePoint(default, view)!.Value.Y;
                double filesTop = files.TranslatePoint(default, view)!.Value.Y;

                Assert.InRange(linkTop - stripBottom, 0, 24);
                Assert.True(filesTop > linkTop, $"The files start at {filesTop}, the baselines box at {linkTop}.");
            }
            finally
            {
                window.Close();
            }
        });
    }

    // A pin's "Baseline" sits under its reading, starting where the reading starts (owner
    // request, 2026-12-11: "it looks wrong that the badge and the text for Expected reading is not
    // aligned").
    [Fact]
    public void A_pins_baseline_mark_lines_up_under_its_reading()
    {
        UiTest.Run(() =>
        {
            using var panel = new ComponentPanel(this.server.ClientCachingIn(this.cache.Path), new RecordingNavigator(), new PhoneSettings(), Fixtures.Board(), Fixtures.BoardTitle, "U7");
            var view = new ComponentPanelView { DataContext = panel };
            var window = new Window { Width = 400, Height = 2000, Content = view };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            try
            {
                List<TextBlock> marks = view.GetVisualDescendants().OfType<TextBlock>()
                    .Where(t => t.Classes.Contains("baselineMark") && t.IsEffectivelyVisible).ToList();
                Assert.Equal(2, marks.Count);

                foreach (TextBlock mark in marks)
                {
                    TextBlock reading = mark.GetVisualParent()!.GetVisualChildren().OfType<TextBlock>().First();
                    Point readingAt = reading.TranslatePoint(default, view)!.Value;
                    Point markAt = mark.TranslatePoint(default, view)!.Value;

                    Assert.Equal(readingAt.X, markAt.X, tolerance: 0.5);
                    Assert.True(markAt.Y >= readingAt.Y + reading.Bounds.Height - 0.5, $"The mark is at {markAt.Y}, the reading ends at {readingAt.Y + reading.Bounds.Height}.");
                }
            }
            finally
            {
                window.Close();
            }
        });
    }

    // The strip is a row swiped sideways, on the schematic page, where the navigation's
    // swipe-back also watches every finger that moves sideways: the strip must keep the finger.
    // A finger moving up on it scrolls the panel instead.
    [Fact]
    public void The_strip_scrolls_sideways_under_a_finger_and_the_panel_up_and_down()
    {
        UiTest.Run(() =>
        {
            BoardFile board = Fixtures.Board();

            for (int pin = 100; pin < 110; pin++)
                board.ScopeBaselines.Add(new ComponentImageRow { BoardLabel = "U7", Region = "PAL", Pin = $"{pin}", Name = "More", File = "Scope baseline/U7_2_PAL.png" });

            DataClient data = this.server.ClientCachingIn(this.cache.Path);
            var model = new SchematicViewModel(data, new RecordingNavigator(), new PhoneSettings(), board, Fixtures.BoardTitle, board.Schematics[0], new BoardTraces(data, board));
            model.Select("U7");
            var page = new SchematicPage { DataContext = model };
            Window window = UiTest.ShowInPages(page);

            try
            {
                ScrollViewer strip = page.GetVisualDescendants().OfType<ScrollViewer>().Single(s => s.Name == "Strip");
                ScrollViewer scroller = page.GetVisualDescendants().OfType<ScrollViewer>().Single(s => s.Name == "Scroller");
                Assert.True(strip.Extent.Width > strip.Viewport.Width + 200, $"The strip is {strip.Extent.Width} wide in {strip.Viewport.Width}.");

                var touch = new Touch(window);
                var start = new Point(300, 40);
                var finger = touch.Press(strip, start);

                for (int step = 1; step <= 60; step++)
                    touch.Move(strip, finger, start - new Vector(2 * step, 0));

                touch.Release(strip, finger, start - new Vector(120, 0));
                Assert.True(strip.Offset.X > 60, $"The strip moved {strip.Offset.X} under a finger moved 120 sideways.");

                finger = touch.Press(strip, start);

                for (int step = 1; step <= 40; step++)
                    touch.Move(strip, finger, start - new Vector(0, 2 * step));

                touch.Release(strip, finger, start - new Vector(0, 80));
                Assert.True(scroller.Offset.Y > 30, $"The panel scrolled {scroller.Offset.Y} under a finger moved 80 up.");
            }
            finally
            {
                window.Close();
                model.Dispose();
            }
        });
    }

    // What the strip shows, and a screen more: on a 375-point phone, the first 7 tiles at first.
    [Fact]
    public void The_thumbnails_wanted_are_those_on_screen_and_a_screen_more()
    {
        Assert.Equal(7, ComponentPanelView.ThumbnailsFor(0, 375));
        Assert.Equal(17, ComponentPanelView.ThumbnailsFor(10 * ComponentPanelView.TileStride, 375));
    }
}
