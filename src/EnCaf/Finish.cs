using System.Drawing.Drawing2D;

namespace EnCaf;

internal static class Finish
{
    private static bool Dark => Application.IsDarkModeEnabled;
    public static Color Surface => Dark ? Color.FromArgb(29, 34, 36) : Color.FromArgb(246, 249, 248);
    public static Color Inset => Dark ? Color.FromArgb(20, 27, 29) : Color.FromArgb(230, 240, 237);
    public static Color Ink => Dark ? Color.FromArgb(241, 245, 243) : Color.FromArgb(23, 39, 36);
    public static Color Muted => Dark ? Color.FromArgb(170, 190, 186) : Color.FromArgb(61, 84, 79);
    public static Color Accent => Dark ? Color.FromArgb(120, 233, 206) : Color.FromArgb(0, 107, 89);
    public static Color Warning => Dark ? Color.FromArgb(255, 198, 116) : Color.FromArgb(130, 75, 16);
    private static Color Edge => Dark ? Color.FromArgb(74, 94, 93) : Color.FromArgb(155, 181, 175);
    private static Color Hover => Dark ? Color.FromArgb(46, 73, 69) : Color.FromArgb(201, 231, 222);

    public static Button Style(Button button, bool primary = false)
    {
        if (SystemInformation.HighContrast)
            return button;
        button.FlatStyle = FlatStyle.Flat;
        button.UseVisualStyleBackColor = false;
        button.BackColor = primary ? Hover : Inset;
        button.ForeColor = primary ? Accent : Ink;
        button.FlatAppearance.BorderColor = primary ? Accent : Edge;
        button.FlatAppearance.MouseOverBackColor = primary
            ? (Dark ? Color.FromArgb(48, 91, 79) : Color.FromArgb(181, 225, 214))
            : Hover;
        button.FlatAppearance.MouseDownBackColor = Hover;
        return button;
    }

    public static void DrawMetal(Graphics graphics, Rectangle bounds)
    {
        if (bounds.Width < 2 || bounds.Height < 2) return;
        using var metal = new LinearGradientBrush(bounds, Color.White, Color.Gray, 74f)
        {
            InterpolationColors = new ColorBlend
            {
                Colors = Dark
                    ? [Color.FromArgb(160, 165, 163), Color.FromArgb(92, 104, 104), Color.FromArgb(51, 63, 65), Color.FromArgb(106, 116, 114)]
                    : [Color.FromArgb(224, 231, 229), Color.FromArgb(171, 185, 182), Color.FromArgb(133, 151, 148), Color.FromArgb(206, 218, 215)],
                Positions = [0f, .34f, .76f, 1f]
            }
        };
        graphics.FillRectangle(metal, bounds);
        using var grain = new Pen(Color.FromArgb(32, Color.White));
        for (int y = bounds.Top + 2; y < bounds.Bottom; y += 3)
            graphics.DrawLine(grain, bounds.Left, y, bounds.Right, y);
    }

    public static void AddFrame(Form window, Control content, bool showOuterFrame = true, bool animate = true)
    {
        if (!SystemInformation.HighContrast)
        {
            if (showOuterFrame)
            {
                window.Padding = new Padding(7);
                window.Paint += (_, e) => DrawMetal(e.Graphics, window.ClientRectangle);
            }
            if (animate && SystemInformation.IsMenuAnimationEnabled)
            {
                window.Shown += (_, _) =>
                {
                    var elapsed = System.Diagnostics.Stopwatch.StartNew();
                    var animation = new System.Windows.Forms.Timer { Interval = 15 };
                    window.Opacity = .86;
                    window.FormClosed += (_, _) => animation.Dispose();
                    animation.Tick += (_, _) =>
                    {
                        var progress = Math.Min(1, elapsed.Elapsed.TotalMilliseconds / 150);
                        window.Opacity = .86 + .14 * progress;
                        if (progress == 1)
                            animation.Stop();
                    };
                    animation.Start();
                };
            }
            content.BackColor = Surface;
            content.ForeColor = Ink;
        }
        window.Controls.Add(content);
    }

    public static ContextMenuStrip CreateMenu()
    {
        var menu = new ContextMenuStrip();
        if (!SystemInformation.HighContrast)
        {
            menu.Renderer = new MetalMenuRenderer();
            menu.ShowImageMargin = false;
            menu.Padding = new Padding(7);
        }
        return menu;
    }

    private sealed class MetalMenuRenderer : ToolStripProfessionalRenderer
    {
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            var bounds = new Rectangle(Point.Empty, e.ToolStrip.Size);
            DrawMetal(e.Graphics, bounds);
            bounds.Inflate(-4, -4);
            BrushedMetal.Draw(e.Graphics, bounds, MetalSurface.Chassis);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected || !e.Item.Enabled)
                return;
            var bounds = new Rectangle(Point.Empty, e.Item.Size);
            bounds.Inflate(-3, -1);
            if (bounds.Width < 2 || bounds.Height < 2) return;
            using var fill = new LinearGradientBrush(bounds, Hover, Inset, LinearGradientMode.Vertical);
            using var outline = new Pen(Edge);
            e.Graphics.FillRectangle(fill, bounds);
            e.Graphics.DrawRectangle(outline, bounds);
            using var mark = new Pen(Accent, 2);
            e.Graphics.DrawLine(mark, bounds.Left + 2, bounds.Top + 3, bounds.Left + 2, bounds.Bottom - 3);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Ink : Muted;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using var edge = new Pen(Edge);
            e.Graphics.DrawRectangle(edge, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        }
    }
}
