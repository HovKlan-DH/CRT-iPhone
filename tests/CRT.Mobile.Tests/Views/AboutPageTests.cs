using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CRT.Mobile.Logic;
using CRT.Mobile.Tests.Shared;
using CRT.Mobile.ViewModels;
using CRT.Mobile.Views;

namespace CRT.Mobile.Tests.Views;

public sealed class AboutPageTests
{
    // The name beside the icon, not under it (owner request, 2026-12-11: "it has the icon shown
    // first and the "Classic Repair Toolbox" shown on next line - does not look good").
    [Fact]
    public void The_apps_name_is_beside_its_icon()
    {
        UiTest.Run(() =>
        {
            var page = new AboutPage { DataContext = new AboutViewModel(new RecordingNavigator()) };
            Window window = UiTest.ShowInPages(page);

            try
            {
                Rect icon = AboutPageTests.BoundsIn(page.FindControl<Image>("AppIcon")!, page);
                Rect name = AboutPageTests.BoundsIn(page.FindControl<TextBlock>("AppName")!, page);

                Assert.True(name.Left >= icon.Right, $"The name starts at {name.Left}, the icon ends at {icon.Right}.");
                Assert.True(name.Top < icon.Bottom && name.Bottom > icon.Top, $"The name is at {name.Top}-{name.Bottom}, the icon at {icon.Top}-{icon.Bottom}.");
            }
            finally
            {
                window.Close();
            }
        });
    }

    // Folded away until its row is tapped, and folded again by another tap (owner request,
    // 2026-12-11: "collapse the "Privacy" panel per default").
    [Fact]
    public void Privacy_opens_and_folds_when_its_row_is_tapped()
    {
        UiTest.Run(() =>
        {
            var page = new AboutPage { DataContext = new AboutViewModel(new RecordingNavigator()) };
            Window window = UiTest.ShowInPages(page);

            try
            {
                var touch = new Touch(window);
                Button row = page.FindControl<Button>("PrivacyRow")!;
                TextBlock text = page.FindControl<TextBlock>("PrivacyText")!;
                Button policy = page.FindControl<Button>("PrivacyPolicyRow")!;
                Assert.True(row.IsEffectivelyVisible);
                Assert.False(text.IsEffectivelyVisible);
                Assert.False(policy.IsEffectivelyVisible);

                touch.Tap(row);
                Assert.True(text.IsEffectivelyVisible);
                Assert.True(policy.IsEffectivelyVisible);

                // Not a second tap of a double tap.
                Dispatcher.UIThread.RunJobs();
                touch.Tap(row);
                Assert.False(text.IsEffectivelyVisible);
                Assert.False(policy.IsEffectivelyVisible);
            }
            finally
            {
                window.Close();
            }
        });
    }

    // The changelog under the page, as the desktop's About tab shows its own: "Version " and the
    // number bold, and the items under it.
    [Fact]
    public void The_changelog_is_shown_with_its_versions_and_items()
    {
        UiTest.Run(() =>
        {
            var page = new AboutPage { DataContext = new AboutViewModel(new RecordingNavigator()) };
            Window window = UiTest.ShowInPages(page);

            try
            {
                List<TextBlock> texts = page.FindControl<ItemsControl>("ChangelogList")!
                    .GetVisualDescendants().OfType<TextBlock>().Where(text => text.Inlines?.Count > 0).ToList();

                TextBlock heading = texts.First();
                Assert.Equal("Version 1.0.0, 2026-December-12", string.Concat(heading.Inlines!.OfType<Run>().Select(run => run.Text)));
                Assert.Equal(FontWeight.Bold, heading.Inlines!.OfType<Run>().Single(run => run.Text == "1.0.0").FontWeight);
                Assert.Contains(texts, text => text.Inlines!.OfType<Run>().Any(run => run.Text == "First public version"));
            }
            finally
            {
                window.Close();
            }
        });
    }

    // Folded away as Privacy is, and a licence's row, tapped, opens its text (owner request,
    // 2026-12-11).
    [Fact]
    public void Licences_open_when_their_row_is_tapped_and_a_licence_opens_its_text()
    {
        UiTest.Run(() =>
        {
            var navigator = new RecordingNavigator();
            var page = new AboutPage { DataContext = new AboutViewModel(navigator) };
            Window window = UiTest.ShowInPages(page);

            try
            {
                var touch = new Touch(window);
                StackPanel panel = page.FindControl<StackPanel>("LicencesPanel")!;
                Assert.False(panel.IsEffectivelyVisible);

                touch.Tap(page.FindControl<Button>("LicencesRow")!);
                Assert.True(panel.IsEffectivelyVisible);

                Dispatcher.UIThread.RunJobs();
                Button own = page.FindControl<ItemsControl>("LicenceList")!.GetVisualDescendants().OfType<Button>().First();
                own.BringIntoView();
                Dispatcher.UIThread.RunJobs();
                touch.Tap(own);

                LicenceViewModel opened = Assert.IsType<LicenceViewModel>(Assert.Single(navigator.Pages));
                Assert.Equal("Classic Repair Toolbox for iPhone", opened.Title);
            }
            finally
            {
                window.Close();
            }
        });
    }

    // SkiaSharp's notices are hundreds of paragraphs: only those on screen are drawn.
    [Fact]
    public void A_licences_text_draws_only_the_paragraphs_on_screen()
    {
        UiTest.Run(() =>
        {
            var licence = new LicenceViewModel(Licences.All.Single(l => l.Name == "SkiaSharp and HarfBuzzSharp"));
            var page = new LicencePage { DataContext = licence };
            Window window = UiTest.ShowInPages(page);

            try
            {
                List<TextBlock> drawn = page.FindControl<ItemsControl>("ParagraphList")!.GetVisualDescendants().OfType<TextBlock>().ToList();

                Assert.True(licence.Paragraphs.Count > 300, $"{licence.Paragraphs.Count} paragraphs.");
                Assert.InRange(drawn.Count, 1, 60);
                Assert.Equal(licence.Paragraphs[0], drawn[0].Text);
            }
            finally
            {
                window.Close();
            }
        });
    }

    private static Rect BoundsIn(Control control, Visual page) =>
        new(control.TranslatePoint(default, page)!.Value, control.Bounds.Size);
}
