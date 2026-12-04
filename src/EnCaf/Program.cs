namespace EnCaf;

internal static class Program
{
    // Keep the original name so older EnCaf releases share the same single-instance lock.
    private const string InstanceMutexName = @"Local\EnCaf.0.1";

    [STAThread]
    static void Main(string[] args)
    {
        using var mutex = new Mutex(true, InstanceMutexName, out bool first);
        if (!first) return;
        ApplicationConfiguration.Initialize();
        var preferences = Preferences.Load();
        Preferences.RepairStartupEntry();
        ApplyTheme(preferences.Theme);
        using var app = new TrayApp(preferences);
        app.StartForLaunch(args);
        Application.Run(app);
    }

    internal static void ApplyTheme(AppTheme theme) =>
        Application.SetColorMode(theme switch
        {
            AppTheme.Light => SystemColorMode.Classic,
            AppTheme.Dark => SystemColorMode.Dark,
            _ => SystemColorMode.System
        });
}
