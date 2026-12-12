using Avalonia;

namespace CRT.Mobile.Logic;

// ###########################################################################################
// THE ZOOM ARITHMETIC OF A PICTURE IN A VIEWPORT - ZoomImage's, kept apart so it can be tested.
//
// Scale is screen points per picture pixel, and Offset is where the picture's top-left corner
// is in the viewport. The picture can be zoomed out until it fits whole, and in to MostZoom;
// it never leaves a gap at an edge it could cover, and a side narrower than the viewport is
// centred.
// ###########################################################################################
internal sealed class ZoomView
{
    // The closest a picture is zoomed: 1.5 screen points per picture pixel.
    public const double MostZoom = 1.5;

    public Size Image { get; private set; }

    public Size Viewport { get; private set; }

    public double Scale { get; private set; } = 1;

    public Vector Offset { get; private set; }

    public double FitScale =>
        this.Image.Width <= 0 || this.Image.Height <= 0 || this.Viewport.Width <= 0 || this.Viewport.Height <= 0
            ? 1
            : Math.Min(this.Viewport.Width / this.Image.Width, this.Viewport.Height / this.Image.Height);

    public double MaxScale => Math.Max(this.FitScale, ZoomView.MostZoom);

    public bool IsFitted => this.Scale <= this.FitScale * 1.0001;

    public Matrix Transform => Matrix.CreateScale(this.Scale, this.Scale) * Matrix.CreateTranslation(this.Offset);

    // A new picture is shown whole.
    public void SetImage(Size image)
    {
        this.Image = image;
        this.Fit();
    }

    // A new viewport (the phone turned): a fitted picture stays fitted; otherwise the zoom stays
    // and so does the picture point in the middle of the screen.
    public void SetViewport(Size viewport)
    {
        if (this.IsFitted)
        {
            this.Viewport = viewport;
            this.Fit();
            return;
        }

        Point middle = this.ToImage(new Point(this.Viewport.Width / 2, this.Viewport.Height / 2));

        this.Viewport = viewport;
        this.Scale = Math.Clamp(this.Scale, this.FitScale, this.MaxScale);
        this.Offset = new Vector((viewport.Width / 2) - (middle.X * this.Scale), (viewport.Height / 2) - (middle.Y * this.Scale));
        this.KeepInView();
    }

    public void Fit()
    {
        this.Scale = this.FitScale;
        this.KeepInView();
    }

    // Zooms by `factor`, keeping the picture point under `viewPoint` where it is - the point
    // between two pinching fingers, or under the mouse.
    public void ZoomAt(Point viewPoint, double factor)
    {
        Point imagePoint = this.ToImage(viewPoint);

        this.Scale = Math.Clamp(this.Scale * factor, this.FitScale, this.MaxScale);
        this.Offset = new Vector(viewPoint.X - (imagePoint.X * this.Scale), viewPoint.Y - (imagePoint.Y * this.Scale));
        this.KeepInView();
    }

    public void PanBy(Vector delta)
    {
        this.Offset += delta;
        this.KeepInView();
    }

    public void PanTo(Vector offset)
    {
        this.Offset = offset;
        this.KeepInView();
    }

    // Where the picture goes to put `imagePoint` in the middle of the screen, at the same zoom -
    // as near the middle as the picture's edges let it come.
    public Vector OffsetCentring(Point imagePoint) => this.Kept(new Vector(
        (this.Viewport.Width / 2) - (imagePoint.X * this.Scale),
        (this.Viewport.Height / 2) - (imagePoint.Y * this.Scale)));

    public Point ToImage(Point viewPoint) =>
        new((viewPoint.X - this.Offset.X) / this.Scale, (viewPoint.Y - this.Offset.Y) / this.Scale);

    private void KeepInView() => this.Offset = this.Kept(this.Offset);

    private Vector Kept(Vector offset) => new(
        ZoomView.KeepInView(offset.X, this.Image.Width * this.Scale, this.Viewport.Width),
        ZoomView.KeepInView(offset.Y, this.Image.Height * this.Scale, this.Viewport.Height));

    private static double KeepInView(double offset, double content, double viewport) =>
        content <= viewport ? (viewport - content) / 2 : Math.Clamp(offset, viewport - content, 0);
}
