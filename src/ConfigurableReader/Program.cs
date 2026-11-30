using Avalonia;
using ConfigurableReader.Common;
using System;
using System.IO;
using System.Threading.Tasks;

namespace ConfigurableReader;

internal class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        string? dataDirectory = ParseDataDirectoryArgument(args);
        if (dataDirectory != null)
        {
            Environment.SetEnvironmentVariable(AppPaths.DataDirectoryEnvironmentVariable, dataDirectory);
        }

        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            AppLog.Error("Unhandled exception", e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            AppLog.Error("Unobserved task exception", e.Exception);
            e.SetObserved();
        };

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    /// <summary>
    /// <c>--data-dir &lt;folder&gt;</c> keeps all app data in that folder (portable installs, demo
    /// libraries). Equivalent to setting <see cref="AppPaths.DataDirectoryEnvironmentVariable"/>.
    /// </summary>
    /// <returns>The absolute folder given after <c>--data-dir</c>, or null when absent or empty.</returns>
    internal static string? ParseDataDirectoryArgument(string[] args)
    {
        int index = Array.FindIndex(args, a => a.Equals("--data-dir", StringComparison.OrdinalIgnoreCase));
        if (index < 0 || index + 1 >= args.Length || string.IsNullOrWhiteSpace(args[index + 1]))
        {
            return null;
        }
        return Path.GetFullPath(args[index + 1]);
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}
