using CRT.Mobile.Logic;
using CRT.Mobile.Tests.Data;
using CRT.Mobile.ViewModels;

namespace CRT.Mobile.Tests.Logic;

public sealed class ChangelogTests
{
    // The changelog's newest version is the version the app says it is - on About, and in the
    // feedback mail's subject - so neither is bumped without the other.
    [Fact]
    public void The_changelogs_newest_version_is_the_apps_version()
    {
        string changelog = Changelog.ReadEmbedded();

        Assert.NotEmpty(changelog);
        Assert.Equal(AboutViewModel.VersionOf(typeof(Changelog).Assembly), Changelog.TopVersion(changelog));
    }

    [Fact]
    public void The_first_version_is_1_0_0_alpha_1()
    {
        IReadOnlyList<ChangelogLine> lines = Changelog.Read(Changelog.ReadEmbedded());

        Assert.Equal("1.0.0-alpha.1", lines.Last(line => line.Kind == ChangelogLineKind.Version).Version);
        Assert.DoesNotContain(lines, line => line.Text.Contains("How to write a version", StringComparison.Ordinal));
    }

    // As the desktop's About tab shows a version: "Version " before it, only the number bold; the
    // line of dashes under it is the heading's own line, not a line of the changelog.
    [Fact]
    public void A_version_heading_reads_Version_with_the_number_bold()
    {
        ChangelogLine heading = Assert.Single(Changelog.Read("# 1.0.0-alpha.1, 2026-December-11\n---------------------------------\n"));

        Assert.Equal(ChangelogLineKind.Version, heading.Kind);
        Assert.Equal("1.0.0-alpha.1", heading.Version);
        Assert.Equal(
            [new ChangelogSpan("Version "), new ChangelogSpan("1.0.0-alpha.1", Bold: true), new ChangelogSpan(", 2026-December-11")],
            heading.Spans);
    }

    [Fact]
    public void Lists_nest_two_spaces_a_level()
    {
        IReadOnlyList<ChangelogLine> lines = Changelog.Read("- **Application**\n  - Fixed a thing\n    - In detail\n  - Added another\n");

        Assert.Equal([0, 1, 2, 1], lines.Select(line => line.Level));
        Assert.All(lines, line => Assert.Equal(ChangelogLineKind.Item, line.Kind));
        Assert.Equal([new ChangelogSpan("Application", Bold: true)], lines[0].Spans);
    }

    [Fact]
    public void Bold_code_and_links_are_read_in_a_line_and_a_lone_mark_is_only_text()
    {
        Assert.Equal(
            [
                new ChangelogSpan("Added "), new ChangelogSpan("PAL", Code: true), new ChangelogSpan(" for "),
                new ChangelogSpan("4.0.0", Bold: true), new ChangelogSpan(" - read "),
                new ChangelogSpan("the guide", Url: "https://example.com/guide"),
            ],
            Changelog.Spans("Added `PAL` for **4.0.0** - read [the guide](https://example.com/guide)"));

        Assert.Equal([new ChangelogSpan("2 ** 3 and a ` alone")], Changelog.Spans("2 ** 3 and a ` alone"));
    }

    // GitHub's alert, as the desktop's changelog warns of a breaking version: its kind, and its
    // lines as one text.
    [Fact]
    public void An_alert_is_one_note_of_its_kind()
    {
        ChangelogLine note = Assert.Single(Changelog.Read("> [!CAUTION]\n> Due to breaking changes,\n> update **now**.\n"));

        Assert.Equal(ChangelogLineKind.Note, note.Kind);
        Assert.Equal("Caution", note.Alert);
        Assert.Equal("Due to breaking changes, update now.", note.Text);
    }

    [Fact]
    public void The_desktops_changelog_reads_whole_when_it_is_beside_this_repository()
    {
        // Read only: the desktop's changelog is its owner's.
        string path = Path.Combine(ShippedDataTests.RequireData(), "..", "..", "CHANGELOG.md");

        IReadOnlyList<ChangelogLine> lines = Changelog.Read(File.ReadAllText(path));

        Assert.Contains(lines, line => line.Version == "0.1.0");
        Assert.Contains(lines, line => line.Alert == "Caution");
        Assert.Contains(lines, line => line.Url is not null);
        Assert.DoesNotContain(lines, line => line.Text.Contains("**", StringComparison.Ordinal) || line.Text.StartsWith("---", StringComparison.Ordinal));
    }
}
