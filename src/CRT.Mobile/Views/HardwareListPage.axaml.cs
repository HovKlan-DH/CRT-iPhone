using Avalonia;
using Avalonia.Controls;
using CRT.Mobile.ViewModels;

namespace CRT.Mobile.Views;

public partial class HardwareListPage : ContentPage
{
    public HardwareListPage()
    {
        this.InitializeComponent();
    }

    // The list pulled down is asked for again.
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        this.Pull.Refresh = this.DataContext is HardwareListViewModel page ? page.RefreshAsync : null;
    }

    // With no navigation bar, nothing moves the title card right of an iPad's window controls but
    // the page itself (WindowControls; MainView moves the bar's row on every other page) - asked
    // again as the window changes, as the controls come and go with the iPad's window modes.
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == Page.SafeAreaPaddingProperty)
            this.ClearWindowControls();
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        this.ClearWindowControls();
    }

    private void ClearWindowControls()
    {
        double controls = WindowControls.Width?.Invoke() ?? 0;
        this.TitleCard.Margin = new Thickness(16 + controls, 8, 16, 0);
    }
}
