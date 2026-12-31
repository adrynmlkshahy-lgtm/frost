using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;

namespace FrostClient.UI;

public interface IBackdropHost { BackdropView Backdrop { get; } }

// The full-window picture, plus one pre-blurred copy that all glass panels share.
public sealed class BackdropView : FrameworkElement
{
    private const double Overscan = 18; // room for parallax
    private BitmapSource? _sharp;
    public BitmapSource? Blurred { get; private set; }
    public Rect ImageRect { get; private set; }


    public void Load(string customPath)
    {
        try { _sharp = Read(customPath.Length > 0 ? new Uri(customPath, UriKind.Absolute) : BuiltIn); }
        catch (Exception ex) when (ex is IOException or UriFormatException or NotSupportedException
                                       or UnauthorizedAccessException or ArgumentException)
        {
            Core.Log.Write($"Background not loaded: {ex.Message}");
            _sharp = Read(BuiltIn);
        }
        Blurred = Blur(_sharp);
        Fit();
        InvalidateVisual();
    }

    private void Fit()
    {
        if (_sharp == null || ActualWidth <= 0 || ActualHeight <= 0) return;
        var scale = Math.Max((ActualWidth + Overscan * 2) / _sharp.PixelWidth,
                             (ActualHeight + Overscan * 2) / _sharp.PixelHeight);
        double w = _sharp.PixelWidth * scale, h = _sharp.PixelHeight * scale;
        ImageRect = new Rect((ActualWidth - w) / 2, (ActualHeight - h) / 2, w, h);
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo info)
    {
        base.OnRenderSizeChanged(info);
        Fit();
        InvalidateVisual();
    }

    private static Uri BuiltIn => new("pack://application:,,,/Assets/background.jpg");

    private static BitmapSource Read(Uri uri)
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.UriSource = uri;
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.EndInit();
        image.Freeze();
        return image;
    }

    // Rendered once, so the frosted effect costs nothing while idle.
    private static BitmapSource Blur(BitmapSource source)
    {
        const int width = 640, pad = 40;
        var height = Math.Max(1, (int)(width * (double)source.PixelHeight / source.PixelWidth));
        var image = new Image
        {
            Source = source, Stretch = Stretch.Fill, Width = width + pad * 2, Height = height + pad * 2,
            Effect = new BlurEffect { Radius = 24, RenderingBias = RenderingBias.Quality },
        };
        var canvas = new Canvas { Width = width, Height = height, ClipToBounds = true };
        Canvas.SetLeft(image, -pad);
        Canvas.SetTop(image, -pad);
        canvas.Children.Add(image);
        canvas.Measure(new Size(width, height));
        canvas.Arrange(new Rect(0, 0, width, height));
        var target = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        target.Render(canvas);
        target.Freeze();
        return target;
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (_sharp == null || ImageRect.Width <= 0) return;
        dc.DrawImage(_sharp, ImageRect);
    }
}

// Frosted panel: the blurred picture, aligned to what is behind it, then a cold tint and a thin edge.
public sealed class GlassPanel : Decorator
{
    private static readonly Brush Tint = Frozen(Color.FromArgb(0x80, 0x14, 0x26, 0x40));
    private static readonly Brush Shadow = Frozen(Color.FromArgb(0x12, 0x00, 0x06, 0x10));
    private static readonly Pen Edge = FrozenPen(Color.FromArgb(0x42, 0xFF, 0xFF, 0xFF));
    private Rect _last;

    public GlassPanel()
    {
        Loaded += (_, _) => { LayoutUpdated += Track; InvalidateVisual(); };
        Unloaded += (_, _) => LayoutUpdated -= Track;
    }

    private static Brush Frozen(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }
    private static Pen FrozenPen(Color c) { var p = new Pen(Frozen(c), 1); p.Freeze(); return p; }

    private Rect Behind()
    {
        if (Window.GetWindow(this) is not IBackdropHost host || !IsVisible || host.Backdrop.ImageRect.Width <= 0) return default;
        if (PresentationSource.FromVisual(this) == null) return default;
        return host.Backdrop.TransformToVisual(this).TransformBounds(host.Backdrop.ImageRect);
    }

    private void Track(object? sender, EventArgs e)
    {
        var now = Behind();
        if (now != _last) InvalidateVisual();
    }

    public void Refresh() => InvalidateVisual();

    protected override void OnRender(DrawingContext dc)
    {
        var rect = new Rect(RenderSize);
        _last = Behind();
        for (var i = 1; i <= 4; i++)
            dc.DrawRoundedRectangle(Shadow, null, new Rect(-i, -i + 5, rect.Width + i * 2, rect.Height + i * 2), 18 + i, 18 + i);
        dc.PushClip(new RectangleGeometry(rect, 18, 18));
        if (Window.GetWindow(this) is IBackdropHost { Backdrop.Blurred: { } blurred } && _last.Width > 0)
            dc.DrawImage(blurred, _last);
        dc.DrawRectangle(Tint, null, rect);
        dc.Pop();
        dc.DrawRoundedRectangle(null, Edge, new Rect(0.5, 0.5, Math.Max(0, rect.Width - 1), Math.Max(0, rect.Height - 1)), 18, 18);
    }
}
