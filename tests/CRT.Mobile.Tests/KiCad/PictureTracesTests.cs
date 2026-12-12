using Avalonia;
using Avalonia.Media;
using CRT.Mobile.Data;
using CRT.Mobile.KiCad;
using CRT.Mobile.Tests.Shared;

namespace CRT.Mobile.Tests.KiCad;

// What a picture of the fixture's board draws and what a tap on it picks. A board picture is the
// PCB's world bounds (9.2..50.5 x 9.2..20.5 mm) at 10 pixels a millimetre, so world (x, y) is
// pixel ((x - 9.2) * 10, (y - 9.2) * 10) - mirrored across on the bottom.
public sealed class PictureTracesTests : IDisposable
{
    private static readonly Size Image = new(413, 113);

    private readonly TempFolder folder = new();
    private readonly KiCadProject project;

    public PictureTracesTests() => this.project = KiCadFixtures.LoadProject(this.folder.Path);

    public void Dispose() => this.folder.Dispose();

    private static HashSet<string> Set(params string[] names) => new(names, StringComparer.OrdinalIgnoreCase);

    private PictureTraces Picture(string name, string highlightColor = "")
    {
        var board = new BoardFile();
        var row = new SchematicRow { Name = name, HighlightColor = highlightColor };
        board.Schematics.Add(row);

        if (name == "Bottom (replica)")
            board.KiCadCalibrations.Add(new KiCadCalibrationRow { Schematic = name, MirrorX = true });

        return PictureTraces.For(this.project, board, row, PictureTracesTests.Image)!;
    }

    // ---- What a component's traces reach ----

    // On the top, U1's A0 runs to R1's pad and stops there; C1's piece of A0 is not reached on
    // this side - U1 gets there underneath, through the via.
    [Fact]
    public void A_components_copper_runs_to_the_next_component_on_each_side()
    {
        NetGraph top = this.project.GraphOf(0, "3", "F.Cu");
        NetGraph bottom = this.project.GraphOf(0, "3", "B.Cu");

        Assert.Equal(["Pad R1", "Pad U1", "Segment 0", "Segment 1"], PictureTracesTests.Names(top, top.Reach(PictureTracesTests.Set("U1"))));
        Assert.Equal(["Pad U1", "Segment 3", "Segment 4", "Via 0"], PictureTracesTests.Names(bottom, bottom.Reach(PictureTracesTests.Set("U1"))));
        Assert.Equal(["Pad C1", "Segment 2", "Via 0"], PictureTracesTests.Names(top, top.Reach(PictureTracesTests.Set("C1"))));
    }

    // ---- What a tap picks ----

    [Fact]
    public void A_tap_on_a_track_or_pad_picks_its_net()
    {
        PictureTraces top = this.Picture("Top (replica)");

        Assert.Equal("A0", top.NetAt(top.ToImage(new Point(15, 10.3)), reach: 2));
        Assert.Equal("GND", top.NetAt(top.ToImage(new Point(31, 11)), reach: 2));
        Assert.Equal("~{RESET}", top.NetAt(top.ToImage(new Point(10.5, 12.8)), reach: 2));
        Assert.Null(top.NetAt(top.ToImage(new Point(15, 16)), reach: 2));
    }

    // The bottom picture is mirrored across: the same world point lies elsewhere on it.
    [Fact]
    public void A_tap_on_the_bottom_picks_the_bottoms_copper_where_the_mirrored_picture_shows_it()
    {
        PictureTraces bottom = this.Picture("Bottom (replica)");
        Point onBottomTrack = bottom.ToImage(new Point(30, 20));

        Assert.Equal(413 - ((30 - 9.2) * 10), onBottomTrack.X, precision: 6);
        Assert.Equal("A0", bottom.NetAt(onBottomTrack, reach: 2));
        Assert.Null(bottom.NetAt(bottom.ToImage(new Point(25, 10)), reach: 2));
    }

    // A ground pour lies under most of a board: a tap there is for the picture, not the net.
    [Fact]
    public void A_tap_in_a_pour_picks_nothing()
    {
        PictureTraces bottom = this.Picture("Bottom (replica)");

        Assert.Null(bottom.NetAt(bottom.ToImage(new Point(29, 13.5)), reach: 2));
    }

    [Fact]
    public void A_tap_on_a_sheets_wire_picks_its_net_and_on_a_child_its_own_name()
    {
        PictureTraces main = this.Picture("main");
        PictureTraces child = this.Picture("Child sheet");

        Assert.Equal("A0", main.NetAt(main.ToImage(new Point(20, 15)), reach: 2));
        Assert.Equal("GND", main.NetAt(main.ToImage(new Point(58, 50)), reach: 2), StringComparer.OrdinalIgnoreCase);
        Assert.Null(main.NetAt(main.ToImage(new Point(40, 40)), reach: 2));
        Assert.Equal("CNT1", child.NetAt(child.ToImage(new Point(35, 30)), reach: 2));
    }

    // ---- What is drawn ----

    [Fact]
    public void Nothing_chosen_and_nothing_traced_draws_nothing()
    {
        Assert.True(this.Picture("Top (replica)").Draw(PictureTracesTests.Set(), PictureTracesTests.Set()).IsEmpty);
        Assert.True(this.Picture("main").Draw(PictureTracesTests.Set(), PictureTracesTests.Set()).IsEmpty);
    }

    // The other side underneath in its own colour (DodgerBlue when blank), this side over it in
    // the picture's highlight colour, and the chosen component's first pin orange, framed, last.
    [Fact]
    public void A_chosen_components_traces_are_drawn_the_other_side_first_and_its_first_pin_last()
    {
        PictureTraces top = this.Picture("Top (replica)", highlightColor: "Red");

        TraceDrawing drawing = top.Draw(PictureTracesTests.Set("U1"), PictureTracesTests.Set());
        List<LinesMark> lines = drawing.Marks.OfType<LinesMark>().ToList();
        PadMark last = (PadMark)drawing.Marks[^1];

        Assert.Equal(2, lines.Count);
        Assert.Equal(Colors.DodgerBlue, ((ISolidColorBrush)lines[0].Brush).Color);
        Assert.Equal([top.ToImage(new Point(45, 20)), top.ToImage(new Point(12, 20))], lines[0].Lines[0]);
        Assert.Equal(Colors.Red, ((ISolidColorBrush)lines[1].Brush).Color);
        Assert.Equal(0.45, lines[1].Brush.Opacity, precision: 6);
        Assert.True(last.Framed);
        Assert.Equal(Colors.Orange, ((ISolidColorBrush)last.Brush).Color);
        Assert.Equal(top.ToImage(new Point(10, 10)), last.Center);
        Assert.Single(drawing.Marks.OfType<PadMark>(), pad => pad.Framed);
    }

    // C1's piece of A0 shows only once the net is traced whole.
    [Fact]
    public void A_traced_net_is_drawn_whole()
    {
        PictureTraces top = this.Picture("Top (replica)");
        Point c1 = top.ToImage(new Point(50, 20));

        TraceDrawing chosen = top.Draw(PictureTracesTests.Set("U1"), PictureTracesTests.Set());
        TraceDrawing traced = top.Draw(PictureTracesTests.Set(), PictureTracesTests.Set("A0"));

        Assert.DoesNotContain(chosen.Marks.OfType<PadMark>(), pad => pad.Center == c1);
        Assert.Contains(traced.Marks.OfType<PadMark>(), pad => pad.Center == c1);
        Assert.DoesNotContain(traced.Marks.OfType<PadMark>(), pad => pad.Framed);
    }

    // The bottom's ground pour shows on the top picture too, underneath.
    [Fact]
    public void A_traced_pour_is_drawn_on_the_other_sides_picture_too()
    {
        PictureTraces top = this.Picture("Top (replica)");

        TraceDrawing traced = top.Draw(PictureTracesTests.Set(), PictureTracesTests.Set("GND"));

        AreaMark pour = Assert.IsType<AreaMark>(traced.Marks[0]);
        Assert.Equal(top.ToImage(new Point(28, 11)), pour.Polygons.Single()[0]);
    }

    [Fact]
    public void A_traced_net_on_a_sheet_is_its_wires_and_on_a_child_its_other_name_too()
    {
        TraceDrawing main = this.Picture("main").Draw(PictureTracesTests.Set(), PictureTracesTests.Set("A0"));
        TraceDrawing child = this.Picture("Child sheet").Draw(PictureTracesTests.Set(), PictureTracesTests.Set("CNT"));

        LinesMark mainWires = Assert.IsType<LinesMark>(main.Marks.Single());
        Assert.Equal(2, mainWires.Lines.Count);
        Assert.Equal(Colors.Orange, ((ISolidColorBrush)mainWires.Brush).Color);
        Assert.Single(Assert.IsType<LinesMark>(child.Marks.Single()).Lines);
    }

    [Theory]
    [InlineData("U1", "1", true)]
    [InlineData("U1", "2", false)]
    public void The_first_pin_is_pin_1(string reference, string number, bool first)
    {
        KiCadFootprint footprint = this.project.Pcbs[0].Footprints.Single(f => f.Reference == reference);

        Assert.Equal(first, PictureTraces.IsFirstPin(footprint, footprint.Pads.Single(p => p.Number == number), "F.Cu"));
    }

    private static List<string> Names(NetGraph graph, HashSet<int> nodes) =>
        nodes.Select(i => graph.Nodes[i].Kind == NodeKind.Pad ? $"Pad {graph.ReferenceOf(graph.Nodes[i])}" : $"{graph.Nodes[i].Kind} {graph.Nodes[i].Index}")
            .Order(StringComparer.Ordinal)
            .ToList();
}
