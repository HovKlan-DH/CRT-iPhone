using System.Text.Json;
using CRT.Mobile.Data;

namespace CRT.Mobile.Tests.Data;

public sealed class DataFilesTests
{
    // The desktop CRT leaves a field out when it is empty; read, it is empty - never null
    // (DataFiles.cs has why the properties have setters).
    [Fact]
    public void A_field_the_file_leaves_out_reads_as_empty()
    {
        BoardFile board = JsonSerializer.Deserialize(
            """{"components":[{"boardLabel":"U1"}],"scopeBaselines":[{"pin":"2"}]}""",
            DataJson.Default.BoardFile)!;

        Assert.Empty(board.Regions);
        Assert.Empty(board.Schematics);
        Assert.Empty(board.Files);
        Assert.Equal(string.Empty, board.Components[0].Package);
        Assert.Equal(string.Empty, board.Components[0].Region);
        Assert.Equal(string.Empty, board.ScopeBaselines[0].TimeDiv);
        Assert.Equal(string.Empty, board.ScopeBaselines[0].File);

        MainFile main = JsonSerializer.Deserialize("""{"boards":[{}]}""", DataJson.Default.MainFile)!;
        Assert.Equal(string.Empty, main.Boards[0].HardwareNotes);
    }
}
