using System.Runtime.CompilerServices;
using ConfigurableReader.Common;

namespace ConfigurableReader.Tests;

/// <summary>
/// Redirects all app data (settings, library, covers, logs) to a throwaway folder before any
/// test runs, so the suite never reads or writes the developer's real library.
/// </summary>
internal static class TestEnvironment
{
    public static string DataDirectory { get; } =
        Path.Combine(Path.GetTempPath(), "ConfigurableReader.Tests", Guid.NewGuid().ToString("N"));

    [ModuleInitializer]
    internal static void Initialize()
    {
        Directory.CreateDirectory(DataDirectory);
        Environment.SetEnvironmentVariable(AppPaths.DataDirectoryEnvironmentVariable, DataDirectory);
    }
}
