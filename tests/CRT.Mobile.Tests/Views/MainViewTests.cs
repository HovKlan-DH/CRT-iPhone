using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CRT.Mobile.Controls;
using CRT.Mobile.Data;
using CRT.Mobile.Logic;
using CRT.Mobile.Tests.Shared;
using CRT.Mobile.ViewModels;
using CRT.Mobile.Views;

namespace CRT.Mobile.Tests.Views;

// The app's own navigation stack, tapped and swiped as a finger does: the gear to Settings, the
// theme the window turns to, what a tap gives, and the image viewer's swipes.
public sealed class MainViewTests : IDisposable
{
    private readonly TempFolder cache = new();
    private readonly FakeServer server = Fixtures.ServerWithBoard();
    private readonly PhoneSettings settings = new();

    public void Dispose()
    {
        this.server.Dispose();
        this.cache.Dispose();
    }

    [Fact]
    public void The_gear_on_the_first_page_opens_settings()
    {
        UiTest.Run(() =>
        {
            (Window window, MainView main) = this.Start();

            try
            {
                Assert.IsType<HardwareListPage>(main.CurrentPage);

                new Touch(window).Tap(MainViewTests.Gear(main));

                Assert.IsType<SettingsPage>(main.CurrentPage);
            }
            finally
            {
                window.Close();
            }
        });
    }

    // "Clear" in the top bar lets the component go and stays on the schematic (owner report,
    // 2026-12-11: it "also navigates to the overview on schematic images"): Clear is shorter than
    // the bar and stops short of the screen's edge, and a finger a little low, high or to its
    // right landed on the bar, which goes back. One tap each: two close together are a double tap.
    [Theory]
    [InlineData("on it")]
    [InlineData("low")]
    [InlineData("high")]
    [InlineData("right of it")]
    public void Clear_in_the_bar_lets_the_component_go_without_going_back(string where)
    {
        UiTest.Run(() =>
        {
            (Window window, MainView main) = this.Start();

            try
            {
                BoardFile board = Fixtures.Board();
                DataClient data = this.server.ClientCachingIn(this.cache.Path);
                var model = new SchematicViewModel(data, main, this.settings, board, Fixtures.BoardTitle, board.Schematics[0], new BoardTraces(data, board));
                SchematicPage page = MainViewTests.Open<SchematicPage>(main, model);
                model.Select("U7");
                Dispatcher.UIThread.RunJobs();

                Button clear = page.FindControl<Button>("ClearButton")!;
                Border bar = main.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "PART_NavigationBar");
                Point clearInBar = clear.TranslatePoint(default, bar)!.Value;
                double middleX = clear.Bounds.Width / 2;
                Point at = where switch
                {
                    "low" => new Point(middleX, bar.Bounds.Height - clearInBar.Y - 1),
                    "high" => new Point(middleX, 1 - clearInBar.Y),
                    "right of it" => new Point(bar.Bounds.Width - clearInBar.X - 1, clear.Bounds.Height / 2),
                    _ => new Point(middleX, clear.Bounds.Height / 2),
                };

                var touch = new Touch(window);
                touch.Release(clear, touch.Press(clear, at), at);

                Assert.Same(page, main.CurrentPage);
                Assert.Null(model.Selected);
            }
            finally
            {
                window.Close();
            }
        });
    }

    // Left of the bar's buttons, the bar still goes back.
    [Fact]
    public void A_tap_on_the_bar_left_of_Clear_still_goes_back()
    {
        UiTest.Run(() =>
        {
            (Window window, MainView main) = this.Start();

            try
            {
                BoardFile board = Fixtures.Board();
                DataClient data = this.server.ClientCachingIn(this.cache.Path);
                var model = new SchematicViewModel(data, main, this.settings, board, Fixtures.BoardTitle, board.Schematics[0], new BoardTraces(data, board));
                SchematicPage page = MainViewTests.Open<SchematicPage>(main, model);
                model.Select("U7");
                Dispatcher.UIThread.RunJobs();

                Border bar = main.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "PART_NavigationBar");
                Button clear = page.FindControl<Button>("ClearButton")!;
                double clearLeft = clear.TranslatePoint(default, bar)!.Value.X;
                var at = new Point(clearLeft - 40, bar.Bounds.Height / 2);

                var touch = new Touch(window);
                touch.Release(bar, touch.Press(bar, at), at);

                Assert.NotSame(page, main.CurrentPage);
            }
            finally
            {
                window.Close();
            }
        });
    }

    // "Send feedback" in Settings slides a sheet up over the app, with its own Cancel and Send at
    // its top, inside the window; Cancel closes it, back on Settings.
    [Fact]
    public void Send_feedback_opens_a_sheet_over_settings_that_Cancel_closes()
    {
        UiTest.Run(() =>
        {
            (Window window, MainView main) = this.Start();

            try
            {
                SettingsPage settings = MainViewTests.Open<SettingsPage>(main, new SettingsViewModel(main, this.settings, new FeedbackServer().Sender(), this.server.ClientCachingIn(this.cache.Path)));
                var touch = new Touch(window);

                MainViewTests.ScrollTo(settings.FindControl<Button>("FeedbackRow")!);
                touch.Tap(settings.FindControl<Button>("FeedbackRow")!);

                FeedbackPage sheet = Assert.IsType<FeedbackPage>(Assert.Single(main.ModalStack));
                Button send = sheet.FindControl<Button>("SendButton")!;
                Button cancel = sheet.FindControl<Button>("CancelButton")!;
                Assert.True(send.IsEffectivelyVisible && cancel.IsEffectivelyVisible);
                Assert.False(send.IsEffectivelyEnabled);

                Point sendAt = send.TranslatePoint(default, window)!.Value;
                Assert.InRange(sendAt.X + send.Bounds.Width, 0, window.Width);
                Assert.InRange(sendAt.Y, 0, 100);

                touch.Tap(cancel);

                Assert.Empty(main.ModalStack);
                Assert.Same(settings, main.CurrentPage);
            }
            finally
            {
                window.Close();
            }
        });
    }

    // The iPad's window controls (WindowControls, found 2026-12-13 in the iPad simulator): they
    // covered the back arrow and the feedback sheet's Cancel. Both now start right of them - asked
    // again when the window's size changes, as the controls come and go with the iPad's window
    // modes; without them, where they always did.
    [Fact]
    public void On_an_iPad_the_bars_start_right_of_its_window_controls()
    {
        UiTest.Run(() =>
        {
            double controls = 0;
            WindowControls.Width = () => controls;
            (Window window, MainView main) = this.Start();

            try
            {
                SettingsPage settings = MainViewTests.Open<SettingsPage>(main, new SettingsViewModel(main, this.settings, new FeedbackServer().Sender(), this.server.ClientCachingIn(this.cache.Path)));
                Button back = main.GetVisualDescendants().OfType<Button>().Single(button => button.Name == "PART_BackButton");
                double edge = back.TranslatePoint(default, window)!.Value.X;

                // The iPad put the app in a window, with its controls: the size changes with it.
                controls = 70;
                window.Width = 390;
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                Assert.Equal(edge + 70, back.TranslatePoint(default, window)!.Value.X, precision: 3);

                // As Avalonia does on iOS, which the headless platform does not: the bar's padding
                // set to the safe area, the status bar above its row. That must not undo the room -
                // it did when the room was the bar's padding.
                Border bar = main.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "PART_NavigationBar");
                bar.Padding = new Thickness(0, 32, 0, 0);
                window.UpdateLayout();

                Assert.Equal(edge + 70, back.TranslatePoint(default, window)!.Value.X, precision: 3);

                MainViewTests.ScrollTo(settings.FindControl<Button>("FeedbackRow")!);
                new Touch(window).Tap(settings.FindControl<Button>("FeedbackRow")!);

                FeedbackPage sheet = Assert.IsType<FeedbackPage>(Assert.Single(main.ModalStack));
                Button cancel = sheet.FindControl<Button>("CancelButton")!;
                Assert.InRange(cancel.TranslatePoint(default, window)!.Value.X, 70, 90);
            }
            finally
            {
                WindowControls.Width = null;
                window.Close();
            }
        });
    }

    [Fact]
    public void A_theme_tapped_in_settings_turns_the_app_at_once()
    {
        UiTest.Run(() =>
        {
            (Window window, MainView main) = this.Start();

            try
            {
                SettingsPage page = MainViewTests.Open<SettingsPage>(main, new SettingsViewModel(main, this.settings, new FeedbackServer().Sender(), this.server.ClientCachingIn(this.cache.Path)));

                new Touch(window).Tap(MainViewTests.ThemeButton(page, "Dark"));
                Assert.Equal(ThemeVariant.Dark, window.ActualThemeVariant);

                new Touch(window).Tap(MainViewTests.ThemeButton(page, "Light"));
                Assert.Equal(ThemeVariant.Light, window.ActualThemeVariant);
                Assert.Equal(AppTheme.Light, this.settings.Theme);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void The_theme_chosen_is_on_when_the_app_starts()
    {
        UiTest.Run(() =>
        {
            this.settings.Theme = AppTheme.Dark;
            (Window window, _) = this.Start();

            try
            {
                Assert.Equal(ThemeVariant.Dark, window.ActualThemeVariant);
            }
            finally
            {
                window.Close();
            }
        });
    }

    // *** WITH BOTH SWITCHES OFF, A TAP STILL CLICKED AND VIBRATED ON THE IPHONE (2026-12-11). ***
    // Avalonia gives every Button its own click and vibration by default on iOS. So: no button
    // and no schematic has any while the switches are off - the gear in the top bar neither.
    [Fact]
    public void With_both_switches_off_nothing_clicks_or_vibrates()
    {
        UiTest.Run(() =>
        {
            (Window window, MainView main) = this.Start();

            try
            {
                Assert.Equal(FeedbackType.None, PlatformFeedback.GetFeedbackType(MainViewTests.Gear(main)));
                Assert.Equal(FeedbackType.None, PlatformFeedback.GetFeedbackType(MainViewTests.ShowPicture(main)));
            }
            finally
            {
                window.Close();
            }
        });
    }

    // Usage statistics turned off with a tap: what still waits to be sent is deleted at once.
    [Fact]
    public void The_usage_switch_tapped_off_deletes_what_waits_to_be_sent()
    {
        string outbox = Path.Combine(this.cache.Path, "board-views.json");
        File.WriteAllText(outbox, "{\"waiting\":[{\"boardId\":\"Commodore/C64/250407\",\"viewedUtc\":\"2026-12-11T12:00:00+00:00\"}]}");
        using var server = new UsageServer();
        UsageReporter usage = server.Reporter(this.settings, outbox);

        UiTest.Run(() =>
        {
            (Window window, MainView main) = this.Start(usage);

            try
            {
                Assert.True(usage.HasWaiting);
                SettingsPage page = MainViewTests.Open<SettingsPage>(main, new SettingsViewModel(main, this.settings, new FeedbackServer().Sender(), this.server.ClientCachingIn(this.cache.Path)));
                ToggleSwitch usageSwitch = page.FindControl<ToggleSwitch>("UsageSwitch")!;
                Assert.True(usageSwitch.IsChecked);

                new Touch(window).Tap(usageSwitch);

                Assert.False(this.settings.SendUsage);
                Assert.False(File.Exists(outbox));
                Assert.False(usage.HasWaiting);
            }
            finally
            {
                window.Close();
            }
        });
    }

    // A switch tapped on puts its feedback on every button and the schematic, that very tap on.
    [Fact]
    public void A_switch_tapped_on_gives_every_tap_its_click_or_vibration()
    {
        UiTest.Run(() =>
        {
            (Window window, MainView main) = this.Start();

            try
            {
                SettingsPage page = MainViewTests.Open<SettingsPage>(main, new SettingsViewModel(main, this.settings, new FeedbackServer().Sender(), this.server.ClientCachingIn(this.cache.Path)));
                ToggleSwitch vibration = page.FindControl<ToggleSwitch>("VibrationSwitch")!;
                ToggleSwitch sound = page.FindControl<ToggleSwitch>("SoundSwitch")!;

                new Touch(window).Tap(vibration);
                Assert.True(this.settings.TapVibration);
                Assert.Equal(FeedbackType.Haptic, PlatformFeedback.GetFeedbackType(sound));

                new Touch(window).Tap(sound);
                Assert.True(this.settings.TapSound);
                Assert.Equal(FeedbackType.Auto, PlatformFeedback.GetFeedbackType(MainViewTests.ThemeButton(page, "Dark")));

                new Touch(window).Tap(vibration);
                Assert.Equal(FeedbackType.Sound, PlatformFeedback.GetFeedbackType(MainViewTests.ShowPicture(main)));

                // A changelog line's link too (2026-12-11: it opened without a sound).
                AboutPage about = MainViewTests.Open<AboutPage>(main, new AboutViewModel(main));
                Assert.Equal(FeedbackType.Sound, PlatformFeedback.GetFeedbackType(about.FindControl<ItemsControl>("ChangelogList")!));
            }
            finally
            {
                window.Close();
            }
        });
    }

    // *** ON THE IPHONE A SWIPE ON THE BAR UNDER A PICTURE DID NOTHING (2026-12-11). ***
    // The swipe-back's recogniser took the finger once it had gone 5 points sideways, before the
    // bar knew it for a swipe, and nothing else heard it lift. So: a finger moving a couple of
    // points at a time, as a real one does, started on the bar, on its notes and on a button -
    // it goes to the next or the one before, the button does not click as well, and a swipe to
    // the right does not leave the page, as it does on every other page.
    [Fact]
    public void A_swipe_anywhere_on_the_image_viewers_bar_goes_to_the_next_or_previous_picture()
    {
        UiTest.Run(() =>
        {
            (Window window, MainView main) = this.Start();
            BoardFile board = Fixtures.Board();
            var viewer = new ImageViewerViewModel(this.server.ClientCachingIn(this.cache.Path), board, Fixtures.BoardTitle, "U7 | CPU | 6510", ComponentContent.ImagesOf(board, "U7", "PAL"), 1);

            try
            {
                Assert.True(main.IsGestureEnabled);
                ImageViewerPage page = MainViewTests.Open<ImageViewerPage>(main, viewer);
                Assert.False(main.IsGestureEnabled);
                Border bar = page.FindControl<Border>("InfoBar")!;
                var touch = new Touch(window);

                MainViewTests.Swipe(touch, bar, new Point(bar.Bounds.Width / 2, 20), -80);
                Assert.Equal(2, viewer.Index);

                SelectableTextBlock note = bar.GetVisualDescendants().OfType<SelectableTextBlock>().First();
                MainViewTests.Swipe(touch, note, new Point(4, note.Bounds.Height / 2), 80);
                Assert.Equal(1, viewer.Index);

                Button previous = bar.GetVisualDescendants().OfType<Button>().Single(b => Equals(b.Content, "‹ Previous"));
                MainViewTests.Swipe(touch, previous, new Point(previous.Bounds.Width / 2, previous.Bounds.Height / 2), -80);
                Assert.Equal(2, viewer.Index);

                MainViewTests.Swipe(touch, bar, new Point(bar.Bounds.Width / 2, 20), 80);
                MainViewTests.Swipe(touch, bar, new Point(bar.Bounds.Width / 2, 20), 80);
                Assert.Equal(0, viewer.Index);
                Assert.Same(page, main.CurrentPage);

                _ = main.PopAsync();
                Dispatcher.UIThread.RunJobs();
                Assert.True(main.IsGestureEnabled);
            }
            finally
            {
                window.Close();
            }
        });
    }

    // *** A SECOND FINGER ON THE BAR TOOK THE SWIPE OVER (2026-12-11). *** The first finger's lift
    // was then ignored, and the picture stayed pushed aside where it had drawn it.
    [Fact]
    public void A_second_finger_on_the_bar_does_not_take_a_swipe_over()
    {
        UiTest.Run(() =>
        {
            (Window window, MainView main) = this.Start();
            BoardFile board = Fixtures.Board();
            var viewer = new ImageViewerViewModel(this.server.ClientCachingIn(this.cache.Path), board, Fixtures.BoardTitle, "U7 | CPU | 6510", ComponentContent.ImagesOf(board, "U7", "PAL"), 1);

            try
            {
                ImageViewerPage page = MainViewTests.Open<ImageViewerPage>(main, viewer);
                ZoomImage picture = page.FindControl<ZoomImage>("Picture")!;
                Border bar = page.FindControl<Border>("InfoBar")!;
                MainViewTests.WaitFor(() => picture.Source is not null);
                double before = picture.OnScreen(default).X;

                var touch = new Touch(window);
                var from = new Point(bar.Bounds.Width / 2, 20);
                var finger = touch.Press(bar, from);

                // Past where the bar takes the finger, short of a step: the picture slides back.
                for (int step = 1; step <= 15; step++)
                    touch.Move(bar, finger, from - new Vector(2 * step, 0));

                Assert.Equal(before - 30, picture.OnScreen(default).X, precision: 3);

                var second = touch.Press(bar, from + new Vector(40, 0));
                touch.Release(bar, finger, from - new Vector(30, 0));
                touch.Release(bar, second, from + new Vector(40, 0));

                // A finger on the picture ends its slide where it was going.
                touch.Tap(picture);
                Assert.Equal(before, picture.OnScreen(default).X, precision: 3);
                Assert.Equal(1, viewer.Index);
            }
            finally
            {
                window.Close();
            }
        });
    }

    // *** A SWIPE ON THE BAR THAT THE SYSTEM CANCELLED LEFT THE PICTURE PUSHED ASIDE (2026-12-11). ***
    // Notification Center pulled down mid-swipe: the finger's lift never came, and the picture
    // stayed where the finger had drawn it - the next pictures too. It slides back.
    [Fact]
    public void A_swipe_on_the_bar_that_loses_the_finger_lets_the_picture_back()
    {
        UiTest.Run(() =>
        {
            (Window window, MainView main) = this.Start();
            BoardFile board = Fixtures.Board();
            var viewer = new ImageViewerViewModel(this.server.ClientCachingIn(this.cache.Path), board, Fixtures.BoardTitle, "U7 | CPU | 6510", ComponentContent.ImagesOf(board, "U7", "PAL"), 1);

            try
            {
                ImageViewerPage page = MainViewTests.Open<ImageViewerPage>(main, viewer);
                ZoomImage picture = page.FindControl<ZoomImage>("Picture")!;
                Border bar = page.FindControl<Border>("InfoBar")!;
                MainViewTests.WaitFor(() => picture.Source is not null);
                double before = picture.OnScreen(default).X;

                IPointer? pointer = null;
                bar.AddHandler(InputElement.PointerPressedEvent, (_, e) => pointer = e.Pointer, RoutingStrategies.Tunnel, handledEventsToo: true);
                var touch = new Touch(window);
                var from = new Point(bar.Bounds.Width / 2, 20);
                var finger = touch.Press(bar, from);

                for (int step = 1; step <= 30; step++)
                    touch.Move(bar, finger, from - new Vector(2 * step, 0));

                Assert.Equal(before - 60, picture.OnScreen(default).X, precision: 3);

                pointer!.Capture(null);
                Dispatcher.UIThread.RunJobs();

                // A finger on the picture ends its slide where it was going.
                touch.Tap(picture);
                Assert.Equal(before, picture.OnScreen(default).X, precision: 3);
                Assert.Equal(1, viewer.Index);
                touch.Release(bar, finger, from);
            }
            finally
            {
                window.Close();
            }
        });
    }

    // "I want the entire headline (not only the left-arrow) to go back" (owner request,
    // 2026-12-11): a tap on a page's title goes back to the page before; on the first page,
    // which has none, it does nothing.
    [Fact]
    public void A_tap_on_the_title_at_the_top_goes_back()
    {
        UiTest.Run(() =>
        {
            (Window window, MainView main) = this.Start();

            try
            {
                Page first = main.CurrentPage!;
                var touch = new Touch(window);
                touch.Tap(MainViewTests.Title(main, "Classic Repair Toolbox"));
                Assert.Same(first, main.CurrentPage);

                _ = main.PushAsync(new ContentPage { Header = "Top (replica)" }, transition: null);
                Dispatcher.UIThread.RunJobs();

                touch.Tap(MainViewTests.Title(main, "Top (replica)"));
                Dispatcher.UIThread.RunJobs();
                Assert.Same(first, main.CurrentPage);
            }
            finally
            {
                window.Close();
            }
        });
    }

    // The image viewer's title is the component's whole name, and the longest shipped one ran
    // past the edge of a 375-point iPhone (2026-12-11): a title shrinks until it fits, and one
    // that fits keeps its size.
    [Fact]
    public void A_long_title_shrinks_to_fit_the_bar_and_a_short_one_keeps_its_size()
    {
        UiTest.Run(() =>
        {
            (Window window, MainView main) = this.Start();
            window.Width = 375;
            main.UpdateLayout();

            // The headless platform's letters are far wider than a phone's: a short title here is
            // two letters.
            try
            {
                MainViewTests.PushTitled(main, "U7");
                Assert.Equal(1, MainViewTests.ScaleOf(MainViewTests.Title(main, "U7")), 3);

                const string longest = "RP3 | Resistor pack | 68Ω, 8pin 4 pair isolated";
                MainViewTests.PushTitled(main, longest);

                TextBlock title = MainViewTests.Title(main, longest);
                Viewbox fitted = title.FindAncestorOfType<Viewbox>()!;
                Assert.InRange(MainViewTests.ScaleOf(title), 0.01, 0.99);
                Assert.InRange(fitted.TranslatePoint(new Point(fitted.Bounds.Width, 0), main)!.Value.X, 0, 375);
            }
            finally
            {
                window.Close();
            }
        });
    }

    // "Two lines (board should be smaller text)" (owner request, 2026-12-11): a page on a board
    // says it over its title - the smaller line first, as it "comes prior to the other
    // information" - both inside the bar; a page on no board has its title alone, at the bar's
    // own size.
    [Fact]
    public void A_page_on_a_board_says_it_over_its_title_in_smaller_text()
    {
        UiTest.Run(() =>
        {
            (Window window, MainView main) = this.Start();

            try
            {
                MainViewTests.PushTitled(main, "Board layout", Fixtures.BoardTitle);
                TextBlock title = MainViewTests.Title(main, "Board layout");
                TextBlock board = MainViewTests.Title(main, Fixtures.BoardTitle);
                Assert.True(board.FontSize < title.FontSize, $"The board's line is {board.FontSize} points, the title {title.FontSize}.");
                Border bar = main.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "PART_NavigationBar");
                double boardTop = board.TranslatePoint(default, bar)!.Value.Y;
                double boardBottom = board.TranslatePoint(new Point(0, board.Bounds.Height), bar)!.Value.Y;
                double titleTop = title.TranslatePoint(default, bar)!.Value.Y;
                double titleBottom = title.TranslatePoint(new Point(0, title.Bounds.Height), bar)!.Value.Y;
                Assert.True(titleTop >= boardBottom - 1, $"The board's line is at {boardTop}-{boardBottom}, the title at {titleTop}-{titleBottom}.");
                Assert.InRange(boardTop, 0, bar.Bounds.Height);
                Assert.InRange(titleBottom, 0, bar.Bounds.Height);

                MainViewTests.PushTitled(main, "Settings");
                TextBlock alone = MainViewTests.Title(main, "Settings");
                Assert.True(alone.FontSize > title.FontSize, $"A title alone is {alone.FontSize} points, one over a board {title.FontSize}.");
                Assert.DoesNotContain(main.GetVisualDescendants().OfType<TextBlock>(), block => block.IsEffectivelyVisible && block.Classes.Contains("subtitle"));
            }
            finally
            {
                window.Close();
            }
        });
    }

    // How much smaller than its own size a page's title is drawn.
    private static double ScaleOf(TextBlock title) => title.FindAncestorOfType<Viewbox>()!.Bounds.Width / title.Bounds.Width;

    // A page with this title - and this board under it - on top.
    private static void PushTitled(MainView main, string title, string? subtitle = null)
    {
        _ = main.PushAsync(new ContentPage { Header = new Titled(title, subtitle) }, transition: null);
        Dispatcher.UIThread.RunJobs();
        main.UpdateLayout();
    }

    // The app as it starts - its first page pushed - in a phone-sized window, without the pages'
    // slide, which headless time never finishes.
    private (Window Window, MainView Main) Start(UsageReporter? usage = null)
    {
        var main = new MainView(this.server.ClientCachingIn(this.cache.Path), this.settings, new FeedbackServer().Sender(), usage ?? UsageServer.Off(this.settings)) { PageTransition = null, ModalTransition = null };
        var window = new Window { Width = 400, Height = 800, Content = main };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, main);
    }

    private static T Open<T>(MainView main, PageViewModel page)
        where T : Page
    {
        _ = main.OpenAsync(page);
        Dispatcher.UIThread.RunJobs();
        return Assert.IsType<T>(main.CurrentPage);
    }

    // Scrolled to, as a finger would before tapping a row further down a page than the window
    // shows - Settings' "Send feedback" since its data section came (2026-12-13).
    private static void ScrollTo(Control row)
    {
        row.BringIntoView();
        Dispatcher.UIThread.RunJobs();
    }

    // A schematic on a page of its own, as the schematic page shows one.
    private static ZoomImage ShowPicture(MainView main)
    {
        var picture = new ZoomImage { Source = new WriteableBitmap(new PixelSize(40, 40), new Vector(96, 96)) };
        _ = main.PushAsync(new ContentPage { Content = picture }, transition: null);
        Dispatcher.UIThread.RunJobs();
        return picture;
    }

    private static Button Gear(MainView main) =>
        main.GetVisualDescendants().OfType<Button>().Single(button => button.Classes.Contains("bar"));

    // A theme's row in Settings: the row holding the theme's name.
    private static Button ThemeButton(SettingsPage page, string theme) =>
        page.GetVisualDescendants().OfType<Button>()
            .Single(button => button.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == theme));

    // Until it holds, with the dispatcher running - a picture coming from the (fake) server.
    private static void WaitFor(Func<bool> condition)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();

        while (!condition())
        {
            Assert.True(clock.Elapsed < TimeSpan.FromSeconds(10), "Waited 10 seconds.");
            Thread.Sleep(10);
            Dispatcher.UIThread.RunJobs();
        }
    }

    // A finger from the point, `across` points sideways two at a time, and lifted.
    private static void Swipe(Touch touch, Control on, Point from, double across)
    {
        var finger = touch.Press(on, from);
        int steps = (int)Math.Abs(across / 2);

        for (int step = 1; step <= steps; step++)
            touch.Move(on, finger, from + new Vector(across * step / steps, 0));

        touch.Release(on, finger, from + new Vector(across, 0));
    }

    // The page's title, at the top.
    // A title is runs of text (DividedTitle), not a TextBlock's Text.
    private static TextBlock Title(MainView main, string text) =>
        main.GetVisualDescendants().OfType<TextBlock>().First(block => (block.Text ?? block.Inlines?.Text) == text && block.IsEffectivelyVisible);

    private sealed class Titled(string title, string? subtitle) : PageViewModel
    {
        public override string Title => title;

        public override string? Subtitle => subtitle;

        protected override Task LoadCoreAsync() => Task.CompletedTask;
    }
}
