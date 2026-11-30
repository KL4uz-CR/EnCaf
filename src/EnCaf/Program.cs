namespace EnCaf;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(true, @"Local\EnCaf.0.1", out bool first);
        if (!first) return;
        ApplicationConfiguration.Initialize();
        Application.SetColorMode(SystemColorMode.System);
        using var app = new TrayApp();
        Application.Run(app);
    }
}
