using System.Runtime.InteropServices;

namespace EnCaf;

internal static class WindowChrome
{
    private const int NonClientLeftButtonDown = 0x00A1;
    private const int Caption = 2;

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

    public static void Apply(Form window, params Control[] dragSurfaces)
    {
        window.Resize += (_, _) => UpdateShape();
        window.DpiChanged += (_, _) => UpdateShape();
        foreach (var surface in dragSurfaces)
            surface.MouseDown += (_, e) =>
            {
                if (e.Button != MouseButtons.Left) return;
                ReleaseCapture();
                SendMessage(window.Handle, NonClientLeftButtonDown, (IntPtr)Caption, IntPtr.Zero);
            };

        UpdateShape();

        void UpdateShape()
        {
            if (window.Width < 30 || window.Height < 30) return;
            using var outline = BrushedMetal.Outline(new RectangleF(0, 0, window.Width, window.Height),
                14 * window.DeviceDpi / 96f);
            var previous = window.Region;
            window.Region = new Region(outline);
            previous?.Dispose();
        }
    }
}
