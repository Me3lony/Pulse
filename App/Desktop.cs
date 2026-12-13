using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Shell;
using System.Windows.Media.Imaging;
using System.IO;

namespace Pulse;

public partial class Widget
{
    [DllImport("dwmapi")]
    static extern int DwmSetWindowAttribute(nint handle, int attribute, ref int value, int size);

    // DWM system backdrops require a non-layered HWND on Windows 11 22H2+.
    void ConfigureGlass()
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621) || SystemParameters.HighContrast) return;
        AllowsTransparency = false;
        Surface.Margin = new Thickness(0);
        Surface.CornerRadius = new CornerRadius(8);
        Surface.Effect = null;
        WindowChrome.SetWindowChrome(this, new WindowChrome
        {
            CaptionHeight = 0,
            ResizeBorderThickness = new Thickness(0),
            GlassFrameThickness = new Thickness(-1),
            UseAeroCaptionButtons = false
        });
        SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            int transientWindow = 3;
            if (DwmSetWindowAttribute(hwnd, 38, ref transientWindow, 4) != 0)
                Background = SystemColors.WindowBrush;
            UpdateGlass();
        };
    }

    void UpdateGlass()
    {
        if (AllowsTransparency || new WindowInteropHelper(this).Handle == 0) return;
        int dark = Light ? 0 : 1;
        DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, 20, ref dark, 4);
    }

    // Isolated UI test. Never enumerates hardware, reads preferences or saves state.
    async Task Smoke()
    {
        try
        {
            State.Russian = false;
            State.Theme = 2;
            State.Apply([
                new Reading("test-a","Studio Mouse",Source.Gatt,84),
                new Reading("test-b","Keyboard",Source.Bluetooth,62,true),
                new Reading("test-c","Headset",Source.Hid,18)
            ], DateTimeOffset.UtcNow);
            Directory.CreateDirectory("ui-tests");
            foreach (var mode in Enum.GetValues<Mode>())
            {
                State.Mode = mode;
                Render();
                UpdateLayout();
                await Task.Delay(500);
                var tile = FindTile(Surface);
                if (tile is null || tile.ActualWidth < 30) throw new InvalidOperationException("Empty layout");
                var image = new RenderTargetBitmap((int)Math.Ceiling(Surface.ActualWidth * 2),
                    (int)Math.Ceiling(Surface.ActualHeight * 2), 192, 192, PixelFormats.Pbgra32);
                image.Render(Surface);
                var png = new PngBitmapEncoder();
                png.Frames.Add(BitmapFrame.Create(image));
                using var output = File.Create($"ui-tests/demo-{mode}.png");
                png.Save(output);
            }
            Application.Current.Shutdown(0);
        }
        catch { Application.Current.Shutdown(1); }
    }
    static Tile? FindTile(DependencyObject parent)
    {
        if (parent is Tile t) return t;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            if (FindTile(VisualTreeHelper.GetChild(parent, i)) is Tile child) return child;
        return null;
    }
}
