using System.Drawing.Drawing2D;

namespace EnCaf;

internal sealed class SessionBrand : Control
{
    private bool active;

    public SessionBrand()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer, true);
        BackColor = Color.Transparent;
        AccessibleRole = AccessibleRole.StaticText;
        Text = "DeCaf";
    }

    public void SetActive(bool value)
    {
        if (active == value) return;
        active = value;
        Text = active ? "EnCaf" : "DeCaf";
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Width < 2 || Height < 2) return;

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.ScaleTransform(Width / 288f, Height / 66f);
        DrawCup(e.Graphics);
        DrawTitle(e.Graphics);
    }

    private void DrawCup(Graphics graphics)
    {
        using var ink = new LinearGradientBrush(new Rectangle(4, 5, 63, 57),
            active ? Color.FromArgb(153, 246, 225) : Color.FromArgb(218, 222, 223),
            active ? Color.FromArgb(40, 170, 147) : Color.FromArgb(142, 150, 153), 90);
        using var stroke = new Pen(ink, 3.3f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        using var bowl = new GraphicsPath();
        bowl.AddLine(11, 31, 54, 31);
        bowl.AddBezier(54, 31, 52, 44, 46, 54, 33, 55);
        bowl.AddBezier(33, 55, 20, 54, 14, 47, 11, 31);
        bowl.CloseFigure();

        if (active)
        {
            var clip = graphics.Save();
            graphics.SetClip(bowl, CombineMode.Intersect);
            using var coffee = new LinearGradientBrush(new Rectangle(11, 37, 43, 18),
                Color.FromArgb(156, 91, 49), Color.FromArgb(63, 34, 24), 90);
            graphics.FillRectangle(coffee, 11, 37, 43, 18);
            using var meniscus = new Pen(Color.FromArgb(230, 180, 124), 1.2f);
            graphics.DrawLine(meniscus, 14, 37, 52, 37);
            graphics.Restore(clip);
        }

        graphics.DrawBezier(stroke, 54, 34, 72, 31, 66, 48, 50, 47);
        graphics.DrawPath(stroke, bowl);
        using var saucer = new GraphicsPath();
        saucer.AddLine(6, 57, 60, 57);
        saucer.AddBezier(60, 57, 56, 63, 46, 64, 36, 64);
        saucer.AddLine(36, 64, 30, 64);
        saucer.AddBezier(30, 64, 19, 64, 12, 63, 6, 57);
        graphics.DrawPath(stroke, saucer);

        if (active)
        {
            using var steam = new Pen(ink, 2.1f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            graphics.DrawBezier(steam, 29, 25, 25, 15, 51, 18, 37, 6);
            graphics.DrawBezier(steam, 39, 25, 37, 18, 57, 20, 46, 11);
        }
    }

    private void DrawTitle(Graphics graphics)
    {
        using var letters = new GraphicsPath();
        letters.AddString(Text, Font.FontFamily, (int)(FontStyle.Bold | FontStyle.Italic), 47,
            new PointF(73, 4), StringFormat.GenericTypographic);
        var bounds = letters.GetBounds();
        if (SystemInformation.HighContrast)
        {
            using var ink = new SolidBrush(SystemColors.WindowText);
            graphics.FillPath(ink, letters);
            return;
        }

        if (active)
        {
            using var edge = new Pen(Color.FromArgb(26, 99, 88), 2.1f) { LineJoin = LineJoin.Round };
            using var satin = new LinearGradientBrush(bounds, Color.FromArgb(130, 237, 215),
                Color.FromArgb(67, 191, 168), 90);
            graphics.DrawPath(edge, letters);
            graphics.FillPath(satin, letters);
            using var lip = new Pen(Color.FromArgb(150, 180, 251, 231), .75f) { LineJoin = LineJoin.Round };
            graphics.DrawPath(lip, letters);
        }
        else
        {
            bool dark = Application.IsDarkModeEnabled;
            using var lip = new Pen(dark ? Color.FromArgb(126, 143, 145) : Color.FromArgb(220, 231, 232), 1.8f)
                { LineJoin = LineJoin.Round };
            using var recess = new LinearGradientBrush(bounds, dark ? Color.FromArgb(13, 16, 17) : Color.FromArgb(45, 52, 54),
                dark ? Color.FromArgb(60, 66, 67) : Color.FromArgb(98, 108, 110), 90);
            graphics.DrawPath(lip, letters);
            graphics.FillPath(recess, letters);
        }
    }
}
