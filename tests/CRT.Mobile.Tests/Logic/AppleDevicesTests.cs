using CRT.Mobile.Data;
using CRT.Mobile.Logic;

namespace CRT.Mobile.Tests.Logic;

// The feedback mail's "Hardware:" line: a model's name from the code iOS gives, as Xcode names it.
public sealed class AppleDevicesTests
{
    [Theory]
    [InlineData("iPhone14,4", "iPhone 13 mini")]          // the owner's own iPhone
    [InlineData("iPhone11,8", "iPhone XR")]               // the oldest iPhones on iOS 17, as Apple writes them
    [InlineData("iPhone11,2", "iPhone XS")]
    [InlineData("iPhone18,2", "iPhone 17 Pro Max")]
    [InlineData("iPhone19,4", "iPhone Duo")]
    [InlineData("iPad7,6", "iPad (6th generation)")]      // the oldest iPad on iPadOS 17
    [InlineData("iPad17,4", "iPad Pro 13-inch (M5)")]     // Xcode's "(16GB)" variant's code, named without it
    [InlineData("iPad14,4", "iPad Pro (11-inch) (4th generation)")]
    public void A_known_model_is_named(string code, string name)
    {
        Assert.Equal(name, AppleDevices.NameOf(code));
    }

    // A model's other codes, models newer than the list, and models too old for the app are
    // shown as their code, which the developer can look up.
    [Theory]
    [InlineData("iPad13,1")]
    [InlineData("iPhone99,1")]
    [InlineData("iPhone10,6")]
    public void An_unknown_code_is_shown_as_it_is(string code)
    {
        Assert.Equal(code, AppleDevices.NameOf(code));
    }

    // The tests run on a desktop, as the Mac preview does: nothing set, so it says what it is.
    [Fact]
    public void Off_an_iPhone_the_device_is_the_preview_on_the_computers_own_version()
    {
        Assert.Null(ThisDevice.ModelCode);
        Assert.Equal("phone preview", ThisDevice.Hardware);
        Assert.Equal(Environment.OSVersion.Version.ToString(), ThisDevice.Os);
    }
}
