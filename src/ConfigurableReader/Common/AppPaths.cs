using System;
using System.IO;

namespace ConfigurableReader.Common;

/// <summary>
/// Single source of truth for where the app keeps its data (settings, library, covers, logs).
/// Defaults to %APPDATA%\ConfigurableReader (~/.config/ConfigurableReader on Linux/macOS).
/// Setting the <see cref="DataDirectoryEnvironmentVariable"/> environment variable redirects
/// everything, which enables a portable install and keeps tests away from the real library.
/// </summary>
public static class AppPaths
{
    public const string DataDirectoryEnvironmentVariable = "CONFIGURABLEREADER_DATA_DIR";

    public static string DataDirectory
    {
        get
        {
            string? overridePath = Environment.GetEnvironmentVariable(DataDirectoryEnvironmentVariable);
            return !string.IsNullOrWhiteSpace(overridePath)
                ? overridePath
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ConfigurableReader");
        }
    }

    public static string SettingsFile => Path.Combine(DataDirectory, "settings.json");
    public static string BookRecordsFile => Path.Combine(DataDirectory, "bookrecords.json");
    public static string CoversDirectory => Path.Combine(DataDirectory, "Covers");
    public static string LogDirectory => Path.Combine(DataDirectory, "logs");
}
