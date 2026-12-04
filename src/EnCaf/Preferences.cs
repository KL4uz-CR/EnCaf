using System.Text.Json;
using Microsoft.Win32;

namespace EnCaf;

internal enum AppTheme { System, Light, Dark }

internal sealed class Preferences
{
    public bool KeepDisplay { get; set; }
    public bool PauseOnBattery { get; set; } = true;
    public bool NotifyOnExpiry { get; set; } = true;
    public string? Language { get; set; }
    public AppTheme Theme { get; set; }
    public bool Use12HourClock { get; set; }
    public bool StartActiveWithWindows { get; set; }

    private static readonly string PathName = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EnCaf", "settings.json");

    public static Preferences Load()
    {
        try
        {
            var preferences = JsonSerializer.Deserialize<Preferences>(File.ReadAllText(PathName)) ?? new();
            if (!Enum.IsDefined(preferences.Theme))
                preferences.Theme = AppTheme.System;
            return preferences;
        }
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
    internal const string StartupArgument = "--startup";
    private const string StartupSuffix = " " + StartupArgument;
    public static string StartupCommand => "\"" + Application.ExecutablePath + "\"" + StartupSuffix;

    public static string? GetStartupEntry()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue("EnCaf") as string;
    }

    public static void SetStartupEntry(string? command)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (command is null) key.DeleteValue("EnCaf", false);
        else key.SetValue("EnCaf", command);
    }

    public static void RepairStartupEntry()
    {
        try
        {
            var command = GetStartupEntry();
            if (!NeedsStartupCommandUpdate(command, StartupCommand)) return;

            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            if (key?.GetValue("EnCaf") as string == command)
                key?.SetValue("EnCaf", StartupCommand);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            System.Diagnostics.Trace.TraceWarning("Could not repair the EnCaf startup entry: {0}", ex.Message);
        }
    }

    internal static bool NeedsStartupCommandUpdate(string? command, string currentCommand)
    {
        if (command is null || string.Equals(command, currentCommand, StringComparison.OrdinalIgnoreCase))
            return false;

        if (string.Equals(command + StartupSuffix, currentCommand, StringComparison.OrdinalIgnoreCase))
            return true;

        string executable = command.EndsWith(StartupSuffix, StringComparison.Ordinal)
            ? command[..^StartupSuffix.Length] : command;
        if (executable.Length < 3 || executable[0] != '"' || executable[^1] != '"')
            return false;

        string path = executable[1..^1];
        if (path.IndexOf('"') >= 0 || !Path.IsPathFullyQualified(path) ||
            !string.Equals(Path.GetExtension(path), ".exe", StringComparison.OrdinalIgnoreCase))
            return false;

        var root = Path.GetPathRoot(path);
        if (root is not { Length: 3 } || new DriveInfo(root).DriveType is not (DriveType.Fixed or DriveType.Removable))
            return false;
        try
        {
            _ = File.GetAttributes(path);
            return false;
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return true;
        }
    }
}
