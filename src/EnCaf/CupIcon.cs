using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace EnCaf;

internal static class CupIcon
{
    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr handle);
    public static Icon Create(Color color, bool filled)
    {
        using var bitmap = new Bitmap(32, 32);
        using var g = Graphics.FromImage(bitmap);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(color, 2.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        using var brush = new SolidBrush(color);
        g.DrawArc(pen, 20, 11, 9, 10, -90, 180);
        if (filled) g.FillRectangle(brush, 6, 15, 15, 9);
        g.DrawLines(pen, new Point[] { new(5, 10), new(5, 21), new(9, 25), new(19, 25), new(23, 21), new(23, 10), new(5, 10) });
        g.DrawLine(pen, 3, 29, 26, 29);
        if (filled) { g.DrawArc(pen, 8, 1, 5, 7, -105, 160); g.DrawArc(pen, 16, 1, 5, 7, -105, 160); }
        IntPtr h = bitmap.GetHicon();
        try { using var borrowed = Icon.FromHandle(h); return (Icon)borrowed.Clone(); }
        finally { DestroyIcon(h); }
    }
}
