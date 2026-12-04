namespace EnCaf;

internal sealed class TrayApp : ApplicationContext
{
    readonly Session session = new();
    readonly Power power;
    readonly Func<bool> onBattery;
    readonly TimeProvider clock;
    Preferences prefs;
    readonly NotifyIcon tray = new();
    ContextMenuStrip menu = null!;
    readonly System.Windows.Forms.Timer timer = new() { Interval = 1000 };
    readonly Icon active = CupIcon.Create(Color.FromArgb(0, 184, 150), true);
    readonly Icon inactive = CupIcon.Create(Color.FromArgb(150, 150, 150), false);
    readonly Icon paused = CupIcon.Create(Color.FromArgb(225, 158, 45), true);
    ToolStripMenuItem heading = null!;
    ToolStripMenuItem toggle = null!;
    PanelWindow? panel;
    bool powerError;
    bool pausedOnBattery;
    bool disposed;

    public UiText Text { get; private set; }

    public TrayApp(Preferences preferences) : this(preferences, new Power(),
        () => SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline) { }

    internal TrayApp(Preferences preferences, Power power, Func<bool> onBattery, TimeProvider? clock = null)
    {
        prefs = preferences;
        this.power = power;
        this.onBattery = onBattery;
        this.clock = clock ?? TimeProvider.System;
        Text = new UiText(prefs.Language);
        BuildMenu();
        tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) OpenPanel(); };
        tray.Visible = true;
        timer.Tick += (_, _) => Refresh();
        timer.Start();
        Refresh();
    }

    void BuildMenu()
    {
        var previousMenu = menu;
        menu = Finish.CreateMenu();
        heading = new ToolStripMenuItem { Enabled = false };
        toggle = Item(Text[TextKey.Activate], Toggle);
        menu.Items.AddRange([heading, new ToolStripSeparator(), toggle,
            Item(Text[TextKey.Open], OpenPanel), new ToolStripSeparator()]);
        foreach (int minutes in new[] { 15, 30, 60, 120, 240 })
            menu.Items.Add(Item(Text.Duration(minutes), () => Start(minutes)));
        menu.Items.Add(Item(Text[TextKey.Unlimited], () => Start(null)));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(Item(Text[TextKey.Settings], OpenSettings));
        menu.Items.Add(Item(Text[TextKey.Diagnostics], OpenDiagnostics));
        menu.Items.Add(Item(Text[TextKey.About], OpenAbout));
        menu.Items.Add(Item(Text[TextKey.Exit], ExitThread));
        tray.ContextMenuStrip = menu;
        previousMenu?.Dispose();
    }
    static ToolStripMenuItem Item(string title, Action action)
    {
        var item = new ToolStripMenuItem(title);
        item.Click += (_, _) => action();
        return item;
    }
    public Preferences Settings => prefs;
    public bool Enabled => session.Enabled;
    public bool IsKeepingAwake => session.Effective(prefs.PauseOnBattery, OnBattery) && !powerError;
    private bool OnBattery => onBattery();
    public string Status
    {
        get
        {
            if (powerError) return Text[TextKey.PowerError];
            if (!session.Enabled) return Text[TextKey.Inactive];
            if (!session.Effective(prefs.PauseOnBattery, OnBattery)) return Text[TextKey.Paused];
            if (session.EndsAt is not { } end) return Text[TextKey.Indefinite];
            var left = end - clock.GetUtcNow();
            return Text.Format(TextKey.Remaining, $"{Math.Max(0, (int)left.TotalHours):00}:{Math.Max(0, left.Minutes):00}:{Math.Max(0, left.Seconds):00}");
        }
    }
    internal void StartForLaunch(string[] args)
    {
        if (prefs.StartActiveWithWindows && args is [Preferences.StartupArgument])
            Start(null);
    }
    public void Start(int? minutes) => StartUntil(minutes.HasValue ? clock.GetUtcNow().AddMinutes(minutes.Value) : null);
    public void StartUntil(DateTimeOffset? end)
    {
        if (end.HasValue && end.Value <= clock.GetUtcNow()) return;
        session.Start(end); Refresh();
    }
    public void Stop() { session.Stop(); Refresh(); }
    public void Toggle() { if (Enabled) Stop(); else Start(null); }
    public void SaveSettings(Preferences updated, bool startWithWindows)
    {
        var oldStartup = Preferences.GetStartupEntry();
        var newStartup = startWithWindows ? Preferences.StartupCommand : null;
        bool startupChanged = !string.Equals(oldStartup, newStartup, StringComparison.OrdinalIgnoreCase);
        if (startupChanged)
            Preferences.SetStartupEntry(newStartup);

        try
        {
            updated.Save();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            if (startupChanged)
                Preferences.SetStartupEntry(oldStartup);
            throw;
        }

        prefs = updated;
        Refresh();
    }

    public void OpenDiagnostics()
    {
        Refresh();
        var report = GetPowerDiagnostics();
        if (panel is { Visible: true })
            MessageBox.Show(panel, report, Text[TextKey.Diagnostics], MessageBoxButtons.OK, MessageBoxIcon.Information);
        else
            MessageBox.Show(report, Text[TextKey.Diagnostics], MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    internal string GetPowerDiagnostics()
    {
        var result = powerError ? TextKey.DiagnosticFailure
            : power.SystemRequested ? TextKey.DiagnosticSuccess : TextKey.DiagnosticNone;

        string YesNo(bool value) => Text[value ? TextKey.DiagnosticYes : TextKey.DiagnosticNo];
        return string.Join(Environment.NewLine,
            $"{Text[TextKey.DiagnosticSession]}: {Status}",
            $"{Text[TextKey.DiagnosticApi]}: {Text[result]}",
            $"{Text[TextKey.DiagnosticSystem]}: {YesNo(power.SystemRequested)}",
            $"{Text[TextKey.DiagnosticDisplay]}: {YesNo(power.DisplayRequested)}",
            $"{Text[TextKey.DiagnosticBattery]}: {YesNo(pausedOnBattery)}",
            "", Text[TextKey.DiagnosticNote]);
    }

    public void OpenAbout()
    {
        using var about = new AboutWindow(Text);
        if (panel is { Visible: true })
            about.ShowDialog(panel);
        else
        {
            about.StartPosition = FormStartPosition.CenterScreen;
            about.ShowDialog();
        }
    }

    public void OpenSettings()
    {
        var previousTheme = prefs.Theme;
        DialogResult result;
        try
        {
            using var settings = new SettingsWindow(this, Preferences.GetStartupEntry() is not null);
            if (panel is { Visible: true })
                result = settings.ShowDialog(panel);
            else
            {
                settings.StartPosition = FormStartPosition.CenterScreen;
                result = settings.ShowDialog();
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            MessageBox.Show(Text[TextKey.OpenError], "EnCaf", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (result != DialogResult.OK)
            return;

        var updatedText = new UiText(prefs.Language);
        bool themeChanged = previousTheme != prefs.Theme;
        if (!themeChanged && updatedText.LanguageIndex == Text.LanguageIndex)
        {
            panel?.UpdateClockFormat();
            return;
        }

        bool reopenPanel = panel is { Visible: true };
        panel?.Dispose();
        Text = updatedText;
        if (themeChanged)
            Program.ApplyTheme(prefs.Theme);
        BuildMenu();
        Refresh();
        if (reopenPanel)
            OpenPanel();
    }

    void Refresh()
    {
        bool expired = session.Expire(clock.GetUtcNow());
        pausedOnBattery = session.Enabled && !session.Effective(prefs.PauseOnBattery, OnBattery);
        bool effective = session.Enabled && !pausedOnBattery;
        powerError = !power.Apply(effective, prefs.KeepDisplay);
        tray.Icon = powerError ? paused : effective ? active : session.Enabled ? paused : inactive;
        tray.Text = "EnCaf | " + Status;
        heading.Text = Status;
        toggle.Text = Text[Enabled ? TextKey.Deactivate : TextKey.Activate];
        if (panel is { Visible: true })
            panel.UpdateState();
        if (expired && prefs.NotifyOnExpiry)
            tray.ShowBalloonTip(3000, "EnCaf", Text[powerError ? TextKey.ExpiryError : TextKey.Expired], ToolTipIcon.Info);
    }
    internal void OpenPanel()
    {
        if (panel is null || panel.IsDisposed)
        {
            panel = new PanelWindow(this);
            panel.Disposed += (_, _) => panel = null;
        }
        var cursor = Cursor.Position;
        var screen = Screen.FromPoint(cursor);
        var area = screen.WorkingArea;
        if (!panel.IsHandleCreated || Screen.FromControl(panel).DeviceName != screen.DeviceName)
            panel.Location = area.Location;

        // Create the handle on the target monitor so layout uses its DPI.
        _ = panel.Handle;
        int gap = (int)Math.Round(12 * panel.DeviceDpi / 96.0);
        panel.FitHeight(area.Height - gap);
        panel.Location = new Point(
            Math.Max(area.Left, Math.Min(cursor.X - panel.Width / 2, area.Right - panel.Width)),
            Math.Max(area.Top, area.Bottom - panel.Height - gap));
        panel.UpdateState();
        panel.Show();
        panel.Activate();
    }
    protected override void ExitThreadCore()
    {
        timer.Stop(); session.Stop(); power.Dispose();
        tray.Visible = false; panel?.Dispose();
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
