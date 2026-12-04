using System.Drawing.Drawing2D;

namespace EnCaf;

internal enum MetalSurface { Chassis, Recess, Glass }

internal static class BrushedMetal
{
    public static void Apply(Control control, MetalSurface surface)
    {
        if (SystemInformation.HighContrast) return;
        control.ForeColor = surface == MetalSurface.Glass ? Color.WhiteSmoke : Finish.Ink;
        Bitmap? texture = null;
        bool renderedDark = false;
        control.Paint += (_, e) =>
        {
            var size = control.ClientSize;
            if (size.Width < 10 || size.Height < 10)
                return;

            bool dark = Application.IsDarkModeEnabled;
            float dpiX = e.Graphics.DpiX;
            float dpiY = e.Graphics.DpiY;
            if (texture is null || texture.Size != size || renderedDark != dark ||
                texture.HorizontalResolution != dpiX || texture.VerticalResolution != dpiY)
            {
                texture?.Dispose();
                texture = new Bitmap(size.Width, size.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                texture.SetResolution(dpiX, dpiY);
                using var graphics = Graphics.FromImage(texture);
                Draw(graphics, new Rectangle(Point.Empty, size), surface);
                renderedDark = dark;
            }

            e.Graphics.DrawImageUnscaled(texture, 0, 0);
        };
        control.Disposed += (_, _) => texture?.Dispose();
    }

    public static GraphicsPath Outline(RectangleF bounds, float radius)
    {
        var path = new GraphicsPath();
        float diameter = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void Draw(Graphics graphics, Rectangle bounds, MetalSurface surface)
    {
        if (bounds.Width < 10 || bounds.Height < 10) return;
        bool dark = Application.IsDarkModeEnabled;
        float scale = graphics.DpiX / 96f;
        float rim = (surface == MetalSurface.Chassis ? 3f : 2f) * scale;
        float radius = (surface == MetalSurface.Chassis ? 14f : 7f) * scale;
        var outerBounds = new RectangleF(bounds.Left + 1, bounds.Top + 1, bounds.Width - 3, bounds.Height - 3);
        using var outer = Outline(outerBounds, radius);
        var interior = RectangleF.Inflate(outerBounds, -rim, -rim);
        if (interior.Width < 2 || interior.Height < 2) return;
        using var face = Outline(interior, Math.Max(2, radius - rim));
        var state = graphics.Save();
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        using var edge = new LinearGradientBrush(outerBounds, Color.White, Color.Black, 125f)
        {
            InterpolationColors = new ColorBlend
            {
                Colors = [Color.FromArgb(39, 41, 42), Color.WhiteSmoke, Color.FromArgb(99, 104, 106),
                    Color.FromArgb(29, 32, 33), Color.FromArgb(190, 193, 192), Color.FromArgb(50, 52, 54)],
                Positions = [0f, .13f, .32f, .58f, .87f, 1f]
            }
        };
        graphics.FillPath(edge, outer);

        using var shade = new LinearGradientBrush(interior, Color.White, Color.Black, 4f)
        {
            InterpolationColors = new ColorBlend
            {
                Colors = (surface, dark) switch
                {
                    (MetalSurface.Glass, _) => [Rgb(7, 12, 13), Rgb(13, 22, 24), Rgb(30, 43, 44), Rgb(41, 52, 53), Rgb(13, 21, 23), Rgb(8, 13, 14)],
                    (MetalSurface.Recess, true) => [Rgb(26, 29, 30), Rgb(42, 46, 47), Rgb(31, 34, 35), Rgb(58, 62, 63), Rgb(34, 38, 40), Rgb(27, 30, 31)],
                    (_, true) => [Rgb(31, 34, 35), Rgb(52, 57, 58), Rgb(35, 40, 41), Rgb(78, 83, 84), Rgb(41, 45, 46), Rgb(32, 36, 37)],
                    (MetalSurface.Recess, false) => [Rgb(141, 148, 150), Rgb(168, 176, 178), Rgb(151, 158, 160), Rgb(206, 213, 214), Rgb(159, 165, 167), Rgb(145, 152, 154)],
                    _ => [Rgb(164, 170, 173), Rgb(213, 220, 221), Rgb(175, 182, 184), Rgb(239, 243, 243), Rgb(185, 192, 194), Rgb(170, 179, 180)]
                },
                Positions = [0f, .20f, .44f, .70f, .91f, 1f]
            }
        };
        graphics.FillPath(shade, face);
        graphics.SetClip(face, CombineMode.Intersect);
        graphics.SmoothingMode = SmoothingMode.None;

        if (surface != MetalSurface.Glass)
        {
            using var bright = new Pen(Color.FromArgb(20, Color.White));
            using var faint = new Pen(Color.FromArgb(10, Color.White));
            using var darkGrain = new Pen(Color.FromArgb(24, Color.Black));
            using var softDark = new Pen(Color.FromArgb(11, Color.Black));
            int grain = 739391;
            for (int y = bounds.Top; y < bounds.Bottom; y++)
            {
                grain = unchecked(grain * 1664525 + 1013904223);
                var trace = (grain >> 24 & 7) switch { 0 => bright, 1 or 2 => faint, 3 => darkGrain, _ => softDark };
                graphics.DrawLine(trace, bounds.Left, y, bounds.Right, y);
                grain = unchecked(grain * 1664525 + 1013904223);
                int start = (grain >>> 18) % Math.Max(1, bounds.Width);
                graphics.DrawLine(faint, bounds.Left + start, y, bounds.Left + start + bounds.Width * .23f, y);
            }
        }

        graphics.Restore(state);
        using var seam = new Pen(Color.FromArgb(149, Color.Black));
        graphics.DrawPath(seam, face);
    }

    private static Color Rgb(int red, int green, int blue) => Color.FromArgb(red, green, blue);
}

internal sealed class MetalButton : Button
{
    private readonly bool primary;
    private bool hot;
    private bool selected;

    internal void SetSelected(bool value)
    {
        if (selected == value) return;
        selected = value;
        if (SystemInformation.HighContrast)
            Text = value ? "✓ " + Text : Text.TrimStart('✓', ' ');
        Invalidate();
    }
    public MetalButton(bool primary = false)
    {
        this.primary = primary;
        if (SystemInformation.HighContrast) return;
        FlatStyle = FlatStyle.Flat;
        SetStyle(ControlStyles.Opaque | ControlStyles.OptimizedDoubleBuffer, true);
        UpdateShape();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        UpdateShape();
    }

    private void UpdateShape()
    {
        if (SystemInformation.HighContrast || Width < 12 || Height < 12) return;

        var bounds = PillBounds(ClientRectangle);
        using var outline = BrushedMetal.Outline(bounds, bounds.Height / 2);
        var previous = Region;
        Region = new Region(outline);
        previous?.Dispose();
    }

    private static RectangleF PillBounds(Rectangle bounds) =>
        new(2, 1, bounds.Width - 4, bounds.Height - 5);
    protected override void OnPaint(PaintEventArgs e)
    {
        if (SystemInformation.HighContrast)
        {
            base.OnPaint(e);
            return;
        }

        bool pressed = Capture && (MouseButtons & MouseButtons.Left) != 0;
        bool mint = primary || selected;
        DrawPill(e.Graphics, ClientRectangle, mint, hot, pressed);
        var label = Rectangle.Inflate(ClientRectangle, -7, -3);
        if (pressed) label.Offset(0, 1);
        var ink = mint ? Color.FromArgb(5, 44, 37) : Color.FromArgb(20, 23, 24);
        const TextFormatFlags format = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
        int textWidth = TextRenderer.MeasureText(e.Graphics, Text, Font, Size.Empty, format).Width;
        using var fitted = textWidth > label.Width && label.Width > 0
            ? new Font(Font.FontFamily, Font.Size * (label.Width - 1) / textWidth, Font.Style, Font.Unit)
            : null;
        TextRenderer.DrawText(e.Graphics, Text, fitted ?? Font, label, Enabled ? ink : Color.DimGray, format);
        if (Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(ClientRectangle, -5, -5), ink, Color.Transparent);
    }

    internal static void DrawPill(Graphics graphics, Rectangle bounds, bool mint, bool hot, bool pressed)
    {
        if (bounds.Width < 12 || bounds.Height < 12) return;
        var outside = PillBounds(bounds);
        float radius = outside.Height / 2;
        var inside = RectangleF.Inflate(outside, -2, -2);
        using var outline = BrushedMetal.Outline(outside, radius);
        using var face = BrushedMetal.Outline(inside, radius - 2);
        var state = graphics.Save();
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var rim = new LinearGradientBrush(outside, Color.White, Color.FromArgb(171, 182, 181), 90f);
        graphics.SmoothingMode = SmoothingMode.None;
        graphics.FillPath(rim, outline);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Color[] colors = (mint, pressed, hot) switch
        {
            (true, true, _) => [Color.FromArgb(104, 218, 193), Color.FromArgb(153, 242, 222), Color.FromArgb(104, 219, 193)],
            (true, _, true) => [Color.FromArgb(172, 252, 232), Color.FromArgb(221, 255, 247), Color.FromArgb(139, 239, 216)],
            (true, _, _) => [Color.FromArgb(147, 238, 216), Color.FromArgb(192, 255, 240), Color.FromArgb(111, 229, 202)],
            (_, true, _) => [Color.FromArgb(192, 197, 198), Color.FromArgb(231, 234, 234), Color.FromArgb(203, 209, 210)],
            (_, _, true) => [Color.FromArgb(238, 244, 244), Color.White, Color.FromArgb(236, 246, 245)],
            _ => [Color.FromArgb(215, 221, 223), Color.FromArgb(251, 252, 252), Color.FromArgb(231, 235, 236)]
        };
        using var pearl = new LinearGradientBrush(inside, colors[0], colors[^1], 90f)
        {
            InterpolationColors = new ColorBlend { Colors = colors, Positions = [0f, .58f, 1f] }
        };
        graphics.FillPath(pearl, face);
        graphics.Restore(state);
    }
    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        hot = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hot = false;
        Invalidate();
    }
}
