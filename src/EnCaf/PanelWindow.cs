namespace EnCaf;

internal sealed class PanelWindow : Form
{
    readonly TrayApp app;
    readonly Label status = new() { AutoSize = true, Font = new Font("Segoe UI", 11) };
    readonly Button toggle = new() { Width = 320, Height = 40 };

    public PanelWindow(TrayApp app)
    {
        this.app = app;
        Text = "EnCaf";
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.FixedToolWindow;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        ClientSize = new Size(368, 530);
        MaximizeBox = false; MinimizeBox = false;
        var body = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(18) };
        Controls.Add(body);
        body.Controls.Add(new Label { Text = "EnCaf", AutoSize = true, Font = new Font("Segoe UI Semibold", 24) });
        body.Controls.Add(new Label { Text = "A little boost for your PC.", AutoSize = true });
        body.Controls.Add(status);
        toggle.Click += (_, _) => app.Toggle();
        body.Controls.Add(toggle);
        body.Controls.Add(new Label { Text = "Session duration", AutoSize = true, Margin = new Padding(3, 14, 3, 4) });
        var choices = new FlowLayoutPanel { Width = 320, Height = 84, WrapContents = true };
        foreach (var (label, minutes) in new (string, int?)[] { ("15 min", 15), ("30 min", 30), ("1 hour", 60), ("2 hours", 120), ("4 hours", 240), ("Unlimited", null) })
        {
            var button = new Button { Text = label, Width = 98, Height = 34 };
            button.Click += (_, _) => app.Start(minutes);
            choices.Controls.Add(button);
        }
        body.Controls.Add(choices);
        var until = new DateTimePicker { Format = DateTimePickerFormat.Time, ShowUpDown = true, Width = 150, Value = DateTime.Now.AddHours(1) };
        var untilRow = new FlowLayoutPanel { Width = 320, Height = 38 };
        var setUntil = new Button { Text = "Keep awake until", Width = 155, Height = 30 };
        setUntil.Click += (_, _) =>
        {
            var local = DateTime.Today + until.Value.TimeOfDay;
            if (local <= DateTime.Now) local = local.AddDays(1);
            app.StartUntil(new DateTimeOffset(local));
        };
        untilRow.Controls.AddRange([until, setUntil]);
        body.Controls.Add(untilRow);
        body.Controls.Add(new Label { Text = "Preferences", AutoSize = true, Margin = new Padding(3, 12, 3, 3) });
        AddCheck("Keep display on", app.Settings.KeepDisplay, v => app.Settings.KeepDisplay = v);
        AddCheck("Pause on battery", app.Settings.PauseOnBattery, v => app.Settings.PauseOnBattery = v);
        AddCheck("Notify when session ends", app.Settings.NotifyOnExpiry, v => app.Settings.NotifyOnExpiry = v);
        bool startup = false;
        try { startup = Preferences.StartsWithWindows(); } catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException) { }
        AddCheck("Start with Windows (inactive)", startup, Preferences.SetStartup);
        body.Controls.Add(new Label { Text = "0.1.0 • Windows power controls", AutoSize = true, Margin = new Padding(3, 12, 3, 3) });
        UpdateState();
        void AddCheck(string label, bool value, Action<bool> apply)
        {
            var check = new CheckBox { Text = label, AutoSize = true, Checked = value };
            bool reverting = false;
            check.CheckedChanged += (_, _) =>
            {
                if (reverting) return;
                try { apply(check.Checked); app.SaveSettings(); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
                {
                    reverting = true;
                    check.Checked = !check.Checked;
                    try { apply(check.Checked); } catch { /* Report original failure below. */ }
                    reverting = false;
                    MessageBox.Show(this, "Could not save this preference.", "EnCaf", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
            body.Controls.Add(check);
        }
    }
    public void UpdateState()
    {
        status.Text = app.Status;
        toggle.Text = app.Enabled ? "Switch to Decaf" : "Activate EnCaf";
    }
}
