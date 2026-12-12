using Avalonia.Controls;
using Avalonia.Input;
using CRT.Mobile.Logic;
using CRT.Mobile.ViewModels;

namespace CRT.Mobile.Views;

// ###########################################################################################
// The schematic over the component panel. The panel's handle drags it taller or shorter; the
// share of the page it ends at is remembered (SchematicViewModel.KeepSheetShare), and every
// schematic opens its panel at that size.
// ###########################################################################################
public partial class SchematicPage : ContentPage
{
    private IPointer? dragging;
    private double dragStartY;
    private double dragStartHeight;
    private double dragShare;

    public SchematicPage()
    {
        this.InitializeComponent();

        this.Layout.SizeChanged += (_, _) => this.SizeSheet();
        this.Handle.PointerPressed += this.OnHandlePressed;
        this.Handle.PointerMoved += this.OnHandleMoved;
        this.Handle.PointerReleased += this.OnHandleReleased;
        this.Handle.PointerCaptureLost += this.OnHandleCaptureLost;
    }

    private SchematicViewModel? Model => this.DataContext as SchematicViewModel;

    // "Clear" is shown in the navigation bar, outside the page, so it never inherits the page's
    // DataContext: it is handed over here, as the first page's gear is.
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        this.ClearButton.DataContext = this.DataContext;
        this.SizeSheet();
    }

    private void SizeSheet()
    {
        if (this.Model is { } model)
            this.SetSheetShare(model.SheetShare);
    }

    private void SetSheetShare(double share)
    {
        if (this.Layout.Bounds.Height > 0)
            this.Sheet.Height = share * this.Layout.Bounds.Height;
    }

    private void OnHandlePressed(object? sender, PointerPressedEventArgs e)
    {
        if (this.Model is not { } model)
            return;

        // The page's swipe-back would take a finger that strays sideways (ZoomImage has the story).
        e.PreventGestureRecognition();
        e.Pointer.Capture(this.Handle);
        e.Handled = true;

        this.dragging = e.Pointer;
        this.dragStartY = e.GetPosition(this.Layout).Y;
        this.dragShare = model.SheetShare;
        this.dragStartHeight = this.dragShare * this.Layout.Bounds.Height;
    }

    private void OnHandleMoved(object? sender, PointerEventArgs e)
    {
        if (e.Pointer != this.dragging)
            return;

        double height = this.dragStartHeight - (e.GetPosition(this.Layout).Y - this.dragStartY);
        this.dragShare = SheetSize.ShareOf(height, this.Layout.Bounds.Height);
        this.SetSheetShare(this.dragShare);
        e.Handled = true;
    }

    private void OnHandleReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (e.Pointer != this.dragging)
            return;

        this.dragging = null;
        e.Pointer.Capture(null);
        e.Handled = true;
        this.Model?.KeepSheetShare(this.dragShare);
    }

    // The finger taken away mid-drag - the system cancelled the touch (Notification Center, a
    // call): the panel stays where it was dragged, so that is the size remembered, or the next
    // schematic would open it at the old one. A finger lifting has ended its drag already.
    private void OnHandleCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (e.Pointer != this.dragging)
            return;

        this.dragging = null;
        this.Model?.KeepSheetShare(this.dragShare);
    }
}
