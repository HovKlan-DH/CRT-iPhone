using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using CRT.Mobile.Data;
using CRT.Mobile.Tests.Shared;
using CRT.Mobile.ViewModels;
using CRT.Mobile.Views;

namespace CRT.Mobile.Tests.Views;

public sealed class SchematicPageTests : IDisposable
{
    private readonly TempFolder cache = new();
    private readonly FakeServer server = Fixtures.ServerWithBoard();

    public void Dispose()
    {
        this.server.Dispose();
        this.cache.Dispose();
    }

    // The component panel's handle, dragged up a fifth of the page by a finger that strays
    // sideways as a finger does: the panel follows it, and the phone remembers the size - the
    // swipe-back must not take the finger on the way.
    [Fact]
    public void Dragging_the_panels_handle_resizes_it_and_the_size_is_remembered()
    {
        UiTest.Run(() =>
        {
            var settings = new PhoneSettings();
            BoardFile board = Fixtures.Board();
            DataClient data = this.server.ClientCachingIn(this.cache.Path);
            var model = new SchematicViewModel(data, new RecordingNavigator(), settings, board, Fixtures.BoardTitle, board.Schematics[0], new BoardTraces(data, board));
            model.Select("U7");
            var page = new SchematicPage { DataContext = model };
            Window window = UiTest.ShowInPages(page);

            try
            {
                Grid layout = page.FindControl<Grid>("Layout")!;
                Grid handle = page.FindControl<Grid>("Handle")!;
                Border sheet = page.FindControl<Border>("Sheet")!;
                double pageHeight = layout.Bounds.Height;
                Assert.True(pageHeight > 400, $"The page was laid out {layout.Bounds.Size}.");
                // Within a point: layout rounds to whole pixels.
                Assert.Equal(0.4 * pageHeight, sheet.Bounds.Height, tolerance: 1);

                var touch = new Touch(window);
                var start = new Point(40, 20);
                var finger = touch.Press(handle, start);

                for (int step = 1; step <= 4; step++)
                    touch.Move(handle, finger, start + new Vector(10 * step, -0.05 * pageHeight * step));

                touch.Release(handle, finger, start + new Vector(40, -0.2 * pageHeight));
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(0.6, settings.SheetShare, precision: 3);
                Assert.Equal(0.6 * pageHeight, sheet.Bounds.Height, tolerance: 1);
            }
            finally
            {
                window.Close();
                model.Dispose();
            }
        });
    }

    // *** A DRAG THE SYSTEM TOOK THE FINGER FROM WAS NOT REMEMBERED (2026-12-11). *** Notification
    // Center pulled down mid-drag: the panel stayed where it was dragged, but the next schematic
    // opened it at the old size.
    [Fact]
    public void A_drag_that_loses_the_finger_keeps_the_size_it_reached()
    {
        UiTest.Run(() =>
        {
            var settings = new PhoneSettings();
            BoardFile board = Fixtures.Board();
            DataClient data = this.server.ClientCachingIn(this.cache.Path);
            var model = new SchematicViewModel(data, new RecordingNavigator(), settings, board, Fixtures.BoardTitle, board.Schematics[0], new BoardTraces(data, board));
            model.Select("U7");
            var page = new SchematicPage { DataContext = model };
            Window window = UiTest.ShowInPages(page);

            try
            {
                Grid handle = page.FindControl<Grid>("Handle")!;
                double pageHeight = page.FindControl<Grid>("Layout")!.Bounds.Height;
                IPointer? pointer = null;
                handle.AddHandler(InputElement.PointerPressedEvent, (_, e) => pointer = e.Pointer, RoutingStrategies.Bubble, handledEventsToo: true);

                var touch = new Touch(window);
                var start = new Point(40, 20);
                var finger = touch.Press(handle, start);
                int steps = (int)Math.Ceiling(0.2 * pageHeight / 2);

                for (int step = 1; step <= steps; step++)
                    touch.Move(handle, finger, start + new Vector(0, -0.2 * pageHeight * step / steps));

                pointer!.Capture(null);
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(0.6, settings.SheetShare, precision: 3);
                touch.Release(handle, finger, start);
            }
            finally
            {
                window.Close();
                model.Dispose();
            }
        });
    }

    // "A button in top-right corner showing "Clear", that will deselect the component again"
    // (owner request, 2026-12-11) - in the page's top bar, outside the page, so tapped there.
    [Fact]
    public void Clear_in_the_top_bar_shows_while_a_component_is_chosen_and_lets_it_go()
    {
        UiTest.Run(() =>
        {
            BoardFile board = Fixtures.Board();
            DataClient data = this.server.ClientCachingIn(this.cache.Path);
            var model = new SchematicViewModel(data, new RecordingNavigator(), new PhoneSettings(), board, Fixtures.BoardTitle, board.Schematics[0], new BoardTraces(data, board));
            var page = new SchematicPage { DataContext = model };
            Window window = UiTest.ShowInPages(page);

            try
            {
                Button clear = page.FindControl<Button>("ClearButton")!;
                Assert.False(clear.IsEffectivelyVisible);

                model.Select("U7");
                Dispatcher.UIThread.RunJobs();
                Assert.True(clear.IsEffectivelyVisible);

                new Touch(window).Tap(clear);

                Assert.Null(model.Selected);
                Assert.False(clear.IsEffectivelyVisible);
            }
            finally
            {
                window.Close();
                model.Dispose();
            }
        });
    }
}
