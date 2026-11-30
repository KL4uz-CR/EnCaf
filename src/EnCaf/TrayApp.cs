namespace EnCaf;

internal sealed class TrayApp : ApplicationContext
{
    readonly Session session = new();
    readonly Power power = new();
    readonly Preferences prefs = Preferences.Load();
    readonly NotifyIcon tray = new();
    readonly ContextMenuStrip menu = new();
    readonly System.Windows.Forms.Timer timer = new() { Interval = 1000 };
    readonly Icon active = CupIcon.Create(Color.FromArgb(0, 184, 150), true);
    readonly Icon inactive = CupIcon.Create(Color.FromArgb(150, 150, 150), false);
    readonly Icon paused = CupIcon.Create(Color.FromArgb(225, 158, 45), true);
    readonly ToolStripMenuItem heading = new() { Enabled = false };
    readonly ToolStripMenuItem toggle = new();
    PanelWindow? panel;
    bool powerError;
    bool disposed;

    public TrayApp()
    {
        toggle.Click += (_, _) => Toggle();
        menu.Items.AddRange([heading, new ToolStripSeparator(), toggle,
            Item("Open EnCaf", OpenPanel), new ToolStripSeparator()]);
        foreach (int minutes in new[] { 15, 30, 60, 120, 240 })
            menu.Items.Add(Item(minutes < 60 ? $"{minutes} minutes" : $"{minutes / 60} hour(s)", () => Start(minutes)));
        menu.Items.Add(Item("Indefinitely", () => Start(null)));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(Item("Exit", ExitThread));
        tray.ContextMenuStrip = menu;
        tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) OpenPanel(); };
        tray.Visible = true;
        timer.Tick += (_, _) => Refresh();
        timer.Start();
        Refresh();
    }
    static ToolStripMenuItem Item(string title, Action action)
    {
        var item = new ToolStripMenuItem(title);
        item.Click += (_, _) => action();
        return item;
    }
    public Preferences Settings => prefs;
    public bool Enabled => session.Enabled;
    private bool OnBattery => SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline;
    public string Status
    {
        get
        {
            if (powerError) return "Power request failed";
            if (!session.Enabled) return "Decaf · Normal power";
            if (!session.Effective(prefs.PauseOnBattery, OnBattery)) return "Paused · On battery";
            if (session.EndsAt is not { } end) return "EnCaf · Indefinite";
            var left = end - DateTimeOffset.UtcNow;
            return $"EnCaf · {Math.Max(0, (int)left.TotalHours):00}:{Math.Max(0, left.Minutes):00}:{Math.Max(0, left.Seconds):00} remaining";
        }
    }
    public void Start(int? minutes) => StartUntil(minutes.HasValue ? DateTimeOffset.UtcNow.AddMinutes(minutes.Value) : null);
    public void StartUntil(DateTimeOffset? end)
    {
        if (end.HasValue && end.Value <= DateTimeOffset.UtcNow) return;
        session.Start(end); Refresh();
    }
    public void Stop() { session.Stop(); Refresh(); }
    public void Toggle() { if (Enabled) Stop(); else Start(null); }
    public void SaveSettings() { prefs.Save(); Refresh(); }
    void Refresh()
    {
        bool expired = session.Expire(DateTimeOffset.UtcNow);
        bool effective = session.Effective(prefs.PauseOnBattery, OnBattery);
        powerError = !power.Apply(effective, prefs.KeepDisplay);
        tray.Icon = powerError ? paused : effective ? active : session.Enabled ? paused : inactive;
        tray.Text = "EnCaf | " + Status;
        heading.Text = Status;
        toggle.Text = Enabled ? "Deactivate (Decaf)" : "Activate (EnCaf)";
        panel?.UpdateState();
        if (expired && prefs.NotifyOnExpiry)
            tray.ShowBalloonTip(3000, "EnCaf", powerError ? "Session ended; power request could not be cleared. Exit EnCaf to release it." : "Session ended. Normal Windows power settings restored.", ToolTipIcon.Info);
    }
    void OpenPanel()
    {
        if (panel is null || panel.IsDisposed)
        {
            panel = new PanelWindow(this);
            panel.FormClosed += (_, _) => panel = null;
        }
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        panel.Location = new Point(Math.Max(area.Left, Math.Min(Cursor.Position.X - panel.Width / 2, area.Right - panel.Width)), Math.Max(area.Top, area.Bottom - panel.Height - 12));
        panel.Show();
        panel.Activate();
    }
    protected override void ExitThreadCore()
    {
        timer.Stop(); session.Stop(); power.Dispose();
        tray.Visible = false; panel?.Close();
        base.ExitThreadCore();
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing && !disposed)
        {
            disposed = true;
            timer.Dispose(); power.Dispose(); tray.Dispose(); menu.Dispose();
            active.Dispose(); inactive.Dispose(); paused.Dispose(); panel?.Dispose();
        }
        base.Dispose(disposing);
    }
}
