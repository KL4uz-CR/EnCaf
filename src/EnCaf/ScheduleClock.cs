using System.Globalization;

namespace EnCaf;

internal sealed class ScheduleClock : FlowLayoutPanel
{
    private readonly TrayApp app;
    private readonly TextBox clock;
    private readonly MetalButton period = new() { Width = 46, Height = 42 };
    private readonly Panel clockFace = new() { Height = 42 };
    private bool use12Hours;

    public ScheduleClock(TrayApp app)
    {
        this.app = app;
        use12Hours = app.Settings.Use12HourClock;
        var text = app.Text;
        AutoSize = true;
        WrapContents = false;
        FlowDirection = FlowDirection.TopDown;
        BackColor = Color.Transparent;
        Margin = Padding.Empty;

        clock = new TextBox
        {
            AccessibleName = text[TextKey.Until],
            TextAlign = HorizontalAlignment.Center,
            Width = 126,
            Font = new Font("Consolas", 13, FontStyle.Bold),
            MaxLength = 8
        };
        if (!SystemInformation.HighContrast)
        {
            BrushedMetal.Apply(clockFace, MetalSurface.Glass);
            clock.BorderStyle = BorderStyle.None;
            clock.BackColor = Color.FromArgb(13, 22, 24);
            clock.ForeColor = Color.FromArgb(119, 253, 218);
        }
        clockFace.Controls.Add(clock);
        clockFace.Layout += (_, _) => clock.Location = new Point(
            (clockFace.ClientSize.Width - clock.Width) / 2,
            (clockFace.ClientSize.Height - clock.Height) / 2);

        var until = new MetalButton { Text = text[TextKey.Until], Width = 148, Height = 42 };
        until.Click += (_, _) =>
        {
            if (!ReadTime(out var time)) return;
            var now = DateTime.Now;
            var local = now.Date + time.TimeOfDay;
            if (local <= now) local = local.AddDays(1);
            app.StartUntil(new DateTimeOffset(local));
        };
        clock.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
                until.PerformClick();
            else if (e.KeyCode is Keys.Up or Keys.Down)
                AdjustMinutes(e.KeyCode == Keys.Up ? 1 : -1);
            else
                return;

            e.SuppressKeyPress = true;
        };
        var display = Row();
        display.Controls.AddRange([until, clockFace, period]);
        Controls.Add(display);

        period.AccessibleName = text[TextKey.TogglePeriod];
        period.Click += (_, _) =>
        {
            if (ReadTime(out var time)) ShowTime(time.AddHours(12));
        };
        var buttons = Row();
        foreach (var (label, minutes, key) in new[]
        {
            ("−1 h", -60, TextKey.PreviousHour), ("+1 h", 60, TextKey.NextHour),
            ("−10 min", -10, TextKey.PreviousTenMinutes), ("+10 min", 10, TextKey.NextTenMinutes)
        })
        {
            var adjustment = new MetalButton { Text = label, Width = 77, Height = 35, AccessibleName = text[key] };
            adjustment.Click += (_, _) => AdjustMinutes(minutes);
            buttons.Controls.Add(adjustment);
        }
        Controls.Add(buttons);
        clock.TextChanged += (_, _) =>
        {
            if (use12Hours && TryReadTime(out var parsed))
                period.Text = parsed.ToString("tt", CultureInfo.InvariantCulture);
        };
        ShowTime(DateTime.Now.AddHours(1));
    }

    private static FlowLayoutPanel Row() => new()
    {
        BackColor = Color.Transparent,
        AutoSize = true,
        WrapContents = false,
        Margin = Padding.Empty
    };

    public void UpdateFormat(bool desired)
    {
        if (desired == use12Hours) return;
        var time = TryReadTime(out var value) ? value : DateTime.Now.AddHours(1);
        use12Hours = desired;
        ShowTime(time);
    }
    private void ShowTime(DateTime time)
    {
        period.Visible = use12Hours;
        float scale = clockFace.Height / 42f;
        clockFace.Width = (int)Math.Round((use12Hours ? 124 : 176) * scale);
        clock.Width = (int)Math.Round((use12Hours ? 116 : 144) * scale);
        clockFace.PerformLayout();
        period.Text = time.ToString("tt", CultureInfo.InvariantCulture);
        clock.Text = time.ToString(use12Hours ? "hh:mm tt" : "HH:mm", CultureInfo.InvariantCulture);
    }

    private void AdjustMinutes(int minutes)
    {
        if (ReadTime(out var time)) ShowTime(time.AddMinutes(minutes));
    }

    private bool TryReadTime(out DateTime time) =>
        DateTime.TryParseExact(clock.Text.Trim(), use12Hours ? ["h:mm tt", "hh:mm tt"] : ["H:mm", "HH:mm"],
            CultureInfo.InvariantCulture, DateTimeStyles.None, out time);

    private bool ReadTime(out DateTime time)
    {
        if (TryReadTime(out time)) return true;

        MessageBox.Show(this, app.Text[use12Hours ? TextKey.InvalidTime12 : TextKey.InvalidTime],
            "EnCaf", MessageBoxButtons.OK, MessageBoxIcon.Information);
        clock.Focus();
        clock.SelectAll();
        return false;
    }
}
