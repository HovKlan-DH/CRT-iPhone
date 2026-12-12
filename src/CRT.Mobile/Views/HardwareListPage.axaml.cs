using Avalonia.Controls;

namespace CRT.Mobile.Views;

public partial class HardwareListPage : ContentPage
{
    public HardwareListPage()
    {
        this.InitializeComponent();
    }

    // The gear is shown in the navigation bar, outside the page, so it never inherits the page's
    // DataContext - without it given here, its command was never found and a tap did nothing.
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        this.Gear.DataContext = this.DataContext;
    }
}
