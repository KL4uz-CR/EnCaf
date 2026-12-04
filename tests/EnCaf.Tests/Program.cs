using System.Diagnostics;
using EnCaf;

internal static class Tests
{
    private const uint Continuous = 0x80000000;
    private const uint SystemRequired = 0x1;
    private const uint DisplayRequired = 0x2;

    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        TestSession();
        TestPower();
        TestStartupPath();
        TestStartupMode();
        TestTray();
        TestPowerDiagnostics();
        TestPanelReuse();
    }

    private static void TestSession()
    {
        var s = new Session();
        var now = DateTimeOffset.UtcNow;
        Check(!s.Enabled, "Initially inactive");
        s.Start(now.AddMinutes(15));
        Check(s.Enabled && s.Effective(true, false), "Timed session activates");
        Check(!s.Effective(true, true), "Battery pause");
        Check(s.Effective(false, true), "Battery pause disabled");
        Check(!s.Expire(now.AddMinutes(14)), "No early expiration");
        Check(s.Expire(now.AddMinutes(15)) && !s.Enabled && s.EndsAt == null, "Expires at deadline");
        s.Start(null);
        Check(!s.Expire(now.AddDays(1)) && s.Enabled, "Indefinite session");
        s.Stop();
        Check(!s.Effective(false, false), "Manual stop");
    }

    private static void TestPower()
    {
        var calls = new List<uint>();
        bool accept = true;
        using var power = new Power(flags =>
        {
            calls.Add(flags);
            return accept ? Continuous : 0;
        });
        Check(power.Apply(false, true) && calls.Count == 0, "Inactive skips native call");
        Check(power.Apply(true, false) && calls[^1] == (Continuous | SystemRequired), "System request flags");
        Check(power.Apply(true, false) && calls.Count == 1, "Identical flags are not sent twice");
        accept = false;
        Check(!power.Apply(true, true), "Native failure is reported");
        accept = true;
        Check(power.Apply(true, true) && calls.Count == 3 && calls[^1] == (Continuous | SystemRequired | DisplayRequired),
            "Failed change is retried with display flags");
        accept = false;
        Check(!power.Apply(false, false) && calls[^1] == Continuous, "Failed clear is reported");
        accept = true;
        Check(power.Apply(false, false) && calls.Count == 5, "Failed clear is retried");
        accept = false;
        power.Dispose();
        Check(calls.Count == 6 && calls[^1] == Continuous, "Dispose attempts to clear the native request");
        accept = true;
        power.Dispose();
        Check(calls.Count == 7 && calls[^1] == Continuous, "A failed disposal clear can be retried");
        power.Dispose();
        Check(calls.Count == 7, "Successful disposal skips duplicate native calls");
        Check(!power.Apply(true, true) && calls.Count == 7, "Late apply after disposal skips the native call");
    }

    private static void TestStartupPath()
    {
        var current = Preferences.StartupCommand;
        var missing = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString(), "EnCaf.exe");
        var existing = Path.Combine(Environment.SystemDirectory, "cmd.exe");
        Check(!Preferences.NeedsStartupCommandUpdate(null, current), "Autostart stays disabled when no entry exists");
        var legacy = current[..^(" " + Preferences.StartupArgument).Length];
        Check(Preferences.NeedsStartupCommandUpdate(legacy, current), "Legacy registration for this executable is upgraded");
        Check(Preferences.NeedsStartupCommandUpdate($"\"{missing}\" {Preferences.StartupArgument}", current),
            "Moved sign-in registration is eligible for repair");
        Check(!Preferences.NeedsStartupCommandUpdate(current, current), "Current startup path is preserved");
        Check(!Preferences.NeedsStartupCommandUpdate($"\"{existing}\"", current), "Existing alternate startup path is preserved");
        Check(!Preferences.NeedsStartupCommandUpdate($"\"{missing}\" --example", current), "Custom commands are preserved");
        Check(!Preferences.NeedsStartupCommandUpdate(@"""\\server\share\EnCaf.exe""", current), "Network paths are preserved");
        Check(Preferences.NeedsStartupCommandUpdate($"\"{missing}\"", current), "Missing executable path is eligible for repair");
    }

    private static void TestStartupMode()
    {
        var launch = new[] { Preferences.StartupArgument };
        var settings = System.Text.Json.JsonSerializer.Deserialize<Preferences>("{}")!;
        Check(!settings.StartActiveWithWindows, "Existing settings default to inactive sign-in");
        using var tray = new TrayApp(settings, new Power(_ => Continuous), () => false);
        tray.StartForLaunch(launch);
        Check(!tray.Enabled, "Windows startup defaults to Decaf");
        settings.StartActiveWithWindows = true;
        tray.StartForLaunch([]);
        Check(!tray.Enabled, "Manual launch remains in Decaf when active sign-in is enabled");
        tray.StartForLaunch(launch);
        Check(tray.Enabled && tray.IsKeepingAwake && tray.Status == tray.Text[TextKey.Indefinite], "Windows startup can activate EnCaf indefinitely");

        using var batteryTray = new TrayApp(settings, new Power(_ => Continuous), () => true);
        batteryTray.StartForLaunch(launch);
        Check(batteryTray.Enabled && !batteryTray.IsKeepingAwake, "Active sign-in respects pause on battery");

        using var dialog = new SettingsWindow(tray, startsWithWindows: false);
        var controls = AllControls(dialog).OfType<CheckBox>().ToArray();
        var startup = controls.Single(check => check.Text == tray.Text[TextKey.Startup]);
        var startActive = controls.Single(check => check.Text == tray.Text[TextKey.StartActive]);
        startup.Checked = false;
        Check(!startActive.Enabled, "Active sign-in is disabled when Windows startup is off");
        startup.Checked = true;
        Check(startActive.Enabled, "Active sign-in can be selected when Windows startup is on");
    }

    private static IEnumerable<Control> AllControls(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            yield return child;
            foreach (var descendant in AllControls(child))
                yield return descendant;
        }
    }
    private static void TestTray()
    {
        var calls = new List<uint>();
        bool onBattery = true;
        var clock = new TestClock(DateTimeOffset.UtcNow);
        var power = new Power(flags => { calls.Add(flags); return Continuous; });
        using var tray = new TrayApp(new Preferences { Language = "en", KeepDisplay = true, NotifyOnExpiry = false },
            power, () => onBattery, clock);
        Check(!tray.Enabled && calls.Count == 0, "Tray starts inactive");
        tray.Toggle();
        Check(tray.Enabled && !tray.IsKeepingAwake && calls.Count == 0, "Tray pauses while on battery");
        onBattery = false;
        Check(WaitFor(() => tray.IsKeepingAwake && calls.Count != 0) &&
            calls[^1] == (Continuous | SystemRequired | DisplayRequired), "Tray timer resumes on AC");
        tray.Stop();
        Check(!tray.Enabled && calls[^1] == Continuous, "Tray stop clears power");
        var deadline = clock.GetUtcNow().AddMinutes(15);
        tray.StartUntil(deadline);
        Check(tray.Enabled, "Tray accepts a future deadline");
        clock.UtcNow = deadline;
        Check(tray.Enabled && WaitFor(() => !tray.Enabled) && calls[^1] == Continuous, "Tray timer expires and clears power");
        tray.Start(null);
        tray.ExitThread();
        Check(!tray.Enabled && calls[^1] == Continuous, "Tray exit clears power");
    }

    private static void TestPowerDiagnostics()
    {
        bool onBattery = true;
        bool accept = true;
        using var tray = new TrayApp(
            new Preferences { Language = "en", KeepDisplay = true, NotifyOnExpiry = false },
            new Power(_ => accept ? Continuous : 0), () => onBattery);

        Check(tray.GetPowerDiagnostics().Contains("Windows API result: No active request"), "Diagnostics show no request initially");
        tray.Start(null);
        Check(tray.GetPowerDiagnostics().Contains("Paused on battery: Yes") &&
            tray.GetPowerDiagnostics().Contains("Screen-on request recorded: No"),
            "Diagnostics distinguish display preference from a battery-paused request");
        onBattery = false;
        accept = false;
        tray.Start(null);
        Check(tray.GetPowerDiagnostics().Contains("Windows API result: Last change failed"), "Diagnostics show rejected requests");
        accept = true;
        tray.Start(null);
        var report = tray.GetPowerDiagnostics();
        Check(report.Contains("Windows API result: Accepted by API") && report.Contains("Keep-awake request recorded: Yes") &&
            report.Contains("Screen-on request recorded: Yes") && report.Contains("Paused on battery: No"),
            "Diagnostics show accepted system and display requests on AC");
        accept = false;
        tray.Stop();
        report = tray.GetPowerDiagnostics();
        Check(report.Contains("Windows API result: Last change failed") && report.Contains("Keep-awake request recorded: Yes"),
            "Diagnostics retain the last accepted request after a failed clear");
        accept = true;
        tray.Stop();
        Check(tray.GetPowerDiagnostics().Contains("Keep-awake request recorded: No"), "Diagnostics show cleared requests");
    }
    private static void TestPanelReuse()
    {
        using var tray = new TrayApp(new Preferences { Language = "en", PauseOnBattery = false },
            new Power(_ => Continuous), () => false);
        tray.OpenPanel();
        var panel = Application.OpenForms.OfType<PanelWindow>().Single();
        var handle = panel.Handle;
        tray.Start(null);
        panel.Close();
        Check(!panel.Visible && !panel.IsDisposed && tray.Enabled, "Closing the panel hides it without stopping the session");
        tray.OpenPanel();
        Check(panel.Visible && panel.Handle == handle && panel.Opacity == 1,
            "Reopening reuses the window handle without a fade");
        tray.ExitThread();
        Check(panel.IsDisposed && !tray.Enabled, "Exiting from the tray disposes the cached panel and stops the session");
    }
    private static bool WaitFor(Func<bool> condition)
    {
        var timeout = Stopwatch.StartNew();
        while (!condition() && timeout.Elapsed < TimeSpan.FromSeconds(15))
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
        return condition();
    }

    private sealed class TestClock(DateTimeOffset utcNow) : TimeProvider
    {
        public DateTimeOffset UtcNow { get; set; } = utcNow;
        public override DateTimeOffset GetUtcNow() => UtcNow;
    }
    private static void Check(bool condition, string label)
    {
        if (!condition) throw new InvalidOperationException(label);
        Console.WriteLine("PASS: " + label);
    }
}
