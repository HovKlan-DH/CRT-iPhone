using Avalonia;
using CRT.Mobile.Data;
using CRT.Mobile.KiCad;
using CRT.Mobile.Tests.Shared;

namespace CRT.Mobile.Tests.KiCad;

// Which of a board's files are its KiCad data, what views they make, and which a picture shows -
// the desktop CRT's rules (KiCadRawProjectLoader, KiCadRawFileScanner, the Schematics tab).
public sealed class KiCadProjectTests : IDisposable
{
    private readonly TempFolder folder = new();

    public void Dispose() => this.folder.Dispose();

    [Fact]
    public void Only_the_kinds_of_file_read_under_KiCad_data_are_read_in_order_of_their_names()
    {
        var board = new BoardFile();
        board.Files.AddRange(new[]
        {
            "KiCad data/Pages/child.kicad_sch",
            "KiCad data/main.kicad_sch",
            "KiCad data/board.kicad_pro",
            "KiCad data/board.kicad_pcb",
            "KiCad data/board-backups/old.kicad_sch",
            "KiCad data/.git/x.kicad_sch",
            "KiCad data/._board.kicad_pcb",
            "KiCad data/fp-info-cache/y.kicad_pcb",
            "KiCad data/KiCad-traces.json",
            "Board layout.png",
            "Other/z.kicad_pcb",
        }.Select(name => new StoredFileRow { Name = name }));

        Assert.Equal(
            ["KiCad data/board.kicad_pcb", "KiCad data/main.kicad_sch", "KiCad data/Pages/child.kicad_sch"],
            KiCadProject.FilesOf(board));
    }

    // A PCB is two views; a root sheet is named by its file, a child by its parent's name for it.
    [Fact]
    public void A_pcb_is_its_two_sides_and_a_child_sheet_takes_the_name_its_parent_gives_it()
    {
        KiCadProject project = KiCadFixtures.LoadProject(this.folder.Path);

        Assert.Equal(
            ["board - PCB Top", "board - PCB Bottom", "main", "Child sheet"],
            project.Views.Select(v => v.DisplayName));
        Assert.Equal([ViewKind.PcbTop, ViewKind.PcbBottom, ViewKind.Sheet, ViewKind.Sheet], project.Views.Select(v => v.Kind));
    }

    [Theory]
    [InlineData("Anything", "board - PCB Bottom", "board - PCB Bottom")]
    [InlineData("main", "", "main")]
    [InlineData("Top (replica)", "", "board - PCB Top")]
    [InlineData("Bottom (replica)", " ", "board - PCB Bottom")]
    [InlineData("Schematics #2 of 2", "", "Child sheet")]
    [InlineData("Child Sheet", "", "Child sheet")]
    public void A_picture_shows_the_view_its_cad_name_or_its_own_name_says(string schematicName, string cadName, string view)
    {
        KiCadProject project = KiCadFixtures.LoadProject(this.folder.Path);

        Assert.Equal(view, project.ViewFor(schematicName, cadName)?.DisplayName);
    }

    [Theory]
    [InlineData("Board layout", "")]
    [InlineData("Schematics #3 of 3", "")]
    [InlineData("Top (replica)", "Not a view")]
    public void A_picture_naming_no_view_shows_none(string schematicName, string cadName)
    {
        Assert.Null(KiCadFixtures.LoadProject(this.folder.Path).ViewFor(schematicName, cadName));
    }

    // *** A "BOARD LAYOUT" PICTURE FETCHED THE BOARD'S 45-MB PCB FILE (2026-12-11). *** Whether a
    // picture may show a view is told from the board's lists, before anything is fetched.
    [Theory]
    [InlineData("Board layout", "", false, false)]
    [InlineData("Board layout", "", true, true)]
    [InlineData("Anything", "board - PCB Bottom", false, true)]
    [InlineData("board - PCB Top", "", false, true)]
    [InlineData("main", "", false, true)]
    [InlineData("Top (replica)", "", false, true)]
    [InlineData("Schematics #2 of 2", "", false, true)]
    public void A_picture_may_show_a_view_by_its_cad_name_its_calibration_or_a_name_the_files_make(string schematicName, string cadName, bool calibrated, bool mayShow)
    {
        var board = new BoardFile();
        board.Files.AddRange(new[] { "KiCad data/board.kicad_pcb", "KiCad data/main.kicad_sch", "KiCad data/Pages/child.kicad_sch", "Board layout.png" }.Select(name => new StoredFileRow { Name = name }));

        if (calibrated)
            board.KiCadCalibrations.Add(new KiCadCalibrationRow { Schematic = $" {schematicName.ToUpperInvariant()} " });

        var schematic = new SchematicRow { Name = schematicName, CadName = cadName };

        Assert.Equal(mayShow, KiCadProject.MayShowView(board, schematic, KiCadProject.FilesOf(board)));
        Assert.False(KiCadProject.MayShowView(board, schematic, []));
    }

    [Theory]
    [InlineData("KiCad data/main.kicad_sch", "Pages/child.kicad_sch", "KiCad data/Pages/child.kicad_sch")]
    [InlineData("KiCad data/Pages/child.kicad_sch", "../main.kicad_sch", "KiCad data/main.kicad_sch")]
    [InlineData("KiCad data/main.kicad_sch", "pages\\CHILD.kicad_sch", "KiCad data/Pages/child.kicad_sch")]
    [InlineData("KiCad data/main.kicad_sch", "../../../etc/passwd", null)]
    [InlineData("KiCad data/main.kicad_sch", "//server/share/x.kicad_sch", null)]
    [InlineData("KiCad data/main.kicad_sch", "", null)]
    public void A_child_sheet_is_followed_only_to_another_of_the_boards_sheets(string parent, string sheetFile, string? child)
    {
        var roots = new Dictionary<string, SNode>(StringComparer.OrdinalIgnoreCase)
        {
            ["KiCad data/main.kicad_sch"] = new SNode(),
            ["KiCad data/Pages/child.kicad_sch"] = new SNode(),
        };

        Assert.Equal(child, KiCadProject.ChildOf(parent, sheetFile, roots));
    }

    // A label names its wire's whole run; a power symbol is a label.
    [Fact]
    public void A_label_names_every_wire_its_wire_joins_end_to_end()
    {
        KiCadProject project = KiCadFixtures.LoadProject(this.folder.Path);
        Dictionary<string, List<IReadOnlyList<Point>>> main = project.SheetNetIndex[0];

        Assert.Equal(2, main["A0"].Count);
        Assert.Equal(new Point(50, 50), main["gnd"].Single()[0]);
        Assert.False(main.ContainsKey("CNT1"));
    }

    // The child's CNT1 pin meets the parent's CNT label on one wire: on the child, CNT is CNT1.
    [Fact]
    public void A_net_renamed_at_a_sheet_boundary_answers_to_its_other_name_on_the_child()
    {
        KiCadProject project = KiCadFixtures.LoadProject(this.folder.Path);
        Dictionary<string, List<IReadOnlyList<Point>>> child = project.SheetNetIndex[1];

        Assert.Same(child["CNT1"], child["CNT"]);
        Assert.Equal(new Point(30, 30), child["CNT"].Single()[0]);
    }

    [Fact]
    public void A_components_nets_are_its_pads_nets()
    {
        KiCadProject project = KiCadFixtures.LoadProject(this.folder.Path);

        Assert.Equal(
            ["A0", "~{RESET}"],
            project.NetsOf(new HashSet<string>(["u1"], StringComparer.OrdinalIgnoreCase)).Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("Schematics #1 of 2", 1)]
    [InlineData("Page #12 of 20", 12)]
    [InlineData("Schematics 1 of 2", null)]
    [InlineData("#0 of 2", null)]
    public void A_pages_number_is_read_from_its_name(string name, int? page)
    {
        Assert.Equal(page, KiCadProject.PageOrdinalOf(name));
    }
}
