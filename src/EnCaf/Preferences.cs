using System.Text.Json;
using Microsoft.Win32;

namespace EnCaf;

internal sealed class Preferences
{
    public bool KeepDisplay { get; set; }
    public bool PauseOnBattery { get; set; } = true;
    public bool NotifyOnExpiry { get; set; } = true;
    private static readonly string PathName = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EnCaf", "settings.json");
    public static Preferences Load()
    {
        try { return JsonSerializer.Deserialize<Preferences>(File.ReadAllText(PathName)) ?? new(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { return new(); }
    }
    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathName)!);
        string temp = PathName + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temp, PathName, true);
    }
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public static bool StartsWithWindows()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue("EnCaf") is string value &&
            string.Equals(value, StartupCommand, StringComparison.OrdinalIgnoreCase);
    }
    private static string StartupCommand => "\"" + Application.ExecutablePath + "\"";
    public static void SetStartup(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (enabled) key.SetValue("EnCaf", StartupCommand);
        else key.DeleteValue("EnCaf", false);
    }
}
