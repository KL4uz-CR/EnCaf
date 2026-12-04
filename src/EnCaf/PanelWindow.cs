using System.Drawing.Drawing2D;
namespace EnCaf;

internal sealed class PanelWindow : Form
{
    private readonly TrayApp app;
    private readonly Label status = new() { AutoSize = true, MaximumSize = new Size(307, 0), BackColor = Color.Transparent, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
    private readonly Button toggle = new MetalButton(primary: true) { Width = 352, Height = 62 };
    private readonly FlowLayoutPanel body = Stack();
    private readonly ScheduleClock clock;
    private readonly SessionBrand brand = new() { Size = new Size(288, 66), Margin = Padding.Empty };

    public PanelWindow(TrayApp app)
    {
        this.app = app;
        var text = app.Text;
        Text = "EnCaf";
        Font = new Font("Segoe UI", 10, FontStyle.Bold);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = SystemInformation.HighContrast ? FormBorderStyle.FixedToolWindow : FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        ClientSize = new Size(SystemInformation.HighContrast ? 416 : 402, 520);
        MaximizeBox = false;
        MinimizeBox = false;

        var viewport = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        body.Dock = DockStyle.Top;
        body.Padding = new Padding(17, 14, 17, 12);
        BrushedMetal.Apply(body, MetalSurface.Chassis);
        viewport.Controls.Add(body);
        Finish.AddFrame(this, viewport, showOuterFrame: false, animate: false);

        var header = Stack();
        header.Margin = new Padding(0, 0, 0, 10);
        header.BackColor = Color.Transparent;

        var title = new TableLayoutPanel
        {
            Width = 358, Height = 68, ColumnCount = 2, BackColor = Color.Transparent,
            Margin = new Padding(0, 0, 0, 5)
        };
        title.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        title.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        title.Controls.Add(brand, 0, 0);
        if (!SystemInformation.HighContrast)
        {
            var close = new MetalButton
            {
                Text = "×", AccessibleName = text[TextKey.Close], Width = 41, Height = 33,
                Anchor = AnchorStyles.Right | AnchorStyles.Top, Margin = new Padding(3, 4, 3, 3)
            };
            close.Click += (_, _) => Close();
            title.Controls.Add(close, 1, 0);
            WindowChrome.Apply(this, title, brand);
        }
        header.Controls.Add(title);
        var readout = Stack();
        readout.MinimumSize = new Size(352, 0);
        readout.Padding = new Padding(SystemInformation.HighContrast ? 12 : 33, 9, 10, 9);
        BrushedMetal.Apply(readout, MetalSurface.Glass);
        if (!SystemInformation.HighContrast)
        {
            readout.Paint += (_, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                int size = Math.Max(7, DeviceDpi / 11);
                var lamp = new Rectangle(size + 3, (readout.Height - size) / 2, size, size);
                using var halo = new SolidBrush(Color.FromArgb(47, status.ForeColor));
                e.Graphics.FillEllipse(halo, Rectangle.Inflate(lamp, 3, 3));
                using var center = new SolidBrush(status.ForeColor);
                e.Graphics.FillEllipse(center, lamp);
            };
            status.ForeColorChanged += (_, _) => readout.Invalidate();
        }
        readout.Controls.Add(status);
        header.Controls.Add(readout);
        toggle.Font = new Font("Segoe UI", 13, FontStyle.Bold);
        toggle.Click += (_, _) => app.Toggle();
        header.Controls.Add(toggle);
        body.Controls.Add(header);

        var presets = Section();
        presets.Controls.Add(new Label
        {
            Text = text[TextKey.Duration], BackColor = Color.Transparent, AutoSize = true, Margin = new Padding(3, 2, 3, 5)
        });
        var choices = new FlowLayoutPanel { BackColor = Color.Transparent, Width = 336, Height = 85, WrapContents = true };
        foreach (int? minutes in new int?[] { 15, 30, 60, 120, 240, null })
        {
            var button = new MetalButton
            {
                Text = minutes.HasValue ? text.Duration(minutes.Value) : text[TextKey.Unlimited],
                Width = 105, Height = 36
            };
            button.Click += (_, _) => app.Start(minutes);
            choices.Controls.Add(button);
        }
        presets.Controls.Add(choices);
        body.Controls.Add(presets);

        var schedule = Section();
        clock = new ScheduleClock(app);
        schedule.Controls.Add(clock);
        body.Controls.Add(schedule);

        var navigation = new FlowLayoutPanel { BackColor = Color.Transparent, AutoSize = true, WrapContents = false, Margin = new Padding(0, 8, 0, 0) };
        var settings = new MetalButton { Text = text[TextKey.Settings], Width = 113, Height = 34 };
        var about = new MetalButton { Text = text[TextKey.About], Width = 113, Height = 34 };
        var diagnostics = new MetalButton { Text = text[TextKey.Diagnostics], Width = 113, Height = 34 };
        settings.Click += (_, _) => app.OpenSettings();
        diagnostics.Click += (_, _) => app.OpenDiagnostics();
        about.Click += (_, _) => app.OpenAbout();
        navigation.Controls.AddRange([settings, diagnostics, about]);
        body.Controls.Add(navigation);

        UpdateState();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (e.Cancel || e.CloseReason != CloseReason.UserClosing) return;

        e.Cancel = true;
        Hide();
    }
    private static FlowLayoutPanel Stack() => new()
    {
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        FlowDirection = FlowDirection.TopDown,
        WrapContents = false
    };

    private static FlowLayoutPanel Section()
    {
        var section = Stack();
        section.MinimumSize = new Size(352, 0);
        section.Margin = new Padding(0, 0, 0, 8);
        section.Padding = new Padding(8, 6, 8, 6);
        BrushedMetal.Apply(section, MetalSurface.Recess);
        return section;
    }

    public void FitHeight(int maximumWindowHeight)
    {
        PerformLayout();
        int frameHeight = Height - ClientSize.Height;
        ClientSize = new Size(ClientSize.Width,
            Math.Max(1, Math.Min(body.Height + Padding.Vertical, maximumWindowHeight - frameHeight)));
    }

    public void UpdateClockFormat()
    {
        clock.UpdateFormat(app.Settings.Use12HourClock);
        FitHeight(Screen.FromControl(this).WorkingArea.Height);
    }

    public void UpdateState()
    {
        bool awake = app.IsKeepingAwake;
        brand.SetActive(awake);
        status.Text = app.Status;
        if (!SystemInformation.HighContrast)
            status.ForeColor = awake ? Finish.Accent : app.Enabled ? Finish.Warning : Color.WhiteSmoke;
        toggle.Text = app.Text[app.Enabled ? TextKey.Deactivate : TextKey.Activate];
    }
}
