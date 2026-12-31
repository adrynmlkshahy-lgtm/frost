using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace FrostClient.UI;

public static class Motion
{
    private static readonly IEasingFunction Ease = new CubicEase { EasingMode = EasingMode.EaseOut };

    public static DoubleAnimation To(double to, int ms, double? from = null) =>
        new() { From = from, To = to, Duration = TimeSpan.FromMilliseconds(ms), EasingFunction = Ease };

    // Fade and rise, used for pages and windows.
    public static void Enter(FrameworkElement element, int ms = 280)
    {
        var move = new TranslateTransform();
        element.RenderTransform = move;
        element.BeginAnimation(UIElement.OpacityProperty, To(1, ms, 0));
        move.BeginAnimation(TranslateTransform.YProperty, To(0, ms, 14));
    }

    public static void Exit(FrameworkElement element, Action done)
    {
        var fade = To(0, 160);
        fade.Completed += (_, _) => done();
        element.BeginAnimation(UIElement.OpacityProperty, fade);
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    // Windows 11 rounds the window corners; older Windows ignores the request.
    public static void RoundCorners(Window window)
    {
        var round = 2;
        DwmSetWindowAttribute(new WindowInteropHelper(window).Handle, 33, ref round, sizeof(int));
    }
}
