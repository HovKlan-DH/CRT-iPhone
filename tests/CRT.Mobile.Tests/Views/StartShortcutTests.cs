#if DEBUG
using Avalonia;
using CRT.Mobile.Views;

namespace CRT.Mobile.Tests.Views;

public sealed class StartShortcutTests
{
    // CRT_START's "zoom:" part: the times, and the point as fractions of the picture - read the same
    // whatever the phone's or the Mac's language writes a decimal point as.
    [Fact]
    public void A_zoom_part_reads_its_times_and_point()
    {
        Assert.Equal((3, null), StartShortcut.ZoomOf("zoom:3"));
        Assert.Equal((2.5, new Point(0.73, 0.4)), StartShortcut.ZoomOf("zoom:2.5@0.73,0.4"));
    }

    [Theory]
    [InlineData("U7")]
    [InlineData("zoom:")]
    [InlineData("zoom:0")]
    [InlineData("zoom:-2")]
    [InlineData("zoom:three")]
    [InlineData("zoom:2@0.5")]
    [InlineData("zoom:2@0.5,0.5@1")]
    [InlineData("zoom:NaN")]
    [InlineData("zoom:Infinity")]
    [InlineData("zoom:2@NaN,0.5")]
    [InlineData("zoom:2@0.5,-Infinity")]
    public void Anything_else_is_no_zoom(string part) => Assert.Null(StartShortcut.ZoomOf(part));
}
#endif
