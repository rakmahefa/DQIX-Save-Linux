using System;
using Avalonia;
using Avalonia.Logging;
using DQ9.Avalonia.Infrastructure;

namespace DQ9.Avalonia;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        var smokeMode = Environment.GetEnvironmentVariable("DQ9_SMOKE");
        if (smokeMode != null)
        {
            // Automated pipeline: headless engine run (open -> edit -> save as
            // -> reopen), no display required. Exit code 0 = smoke passed.
            Environment.Exit(SmokeRunner.Run(BuildAvaloniaApp(), smokeMode));
            return;
        }

        if (Environment.GetEnvironmentVariable("DQ9_SMOKE_UI") == "1")
        {
            // Display smoke test: start the real platform, show the window
            // for three seconds, then quit. Used under xvfb in CI.
            Environment.Exit(SmokeRunner.RunUiSmoke(BuildAvaloniaApp()));
            return;
        }

        var shotsDir = Environment.GetEnvironmentVariable("DQ9_SMOKE_SHOTS");
        if (shotsDir != null)
        {
            // Screenshot harness: renders every tab + modal pickers to PNG.
            Environment.Exit(SmokeRunner.RunShots(BuildAvaloniaApp(), shotsDir));
            return;
        }

        // Normal interactive startup. Log fatal errors to stderr so a user
        // running the app from a terminal sees why no window appeared.
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            Console.Error.WriteLine("[dq9] FATAL " + e.ExceptionObject);

        try
        {
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("[dq9] the UI could not start: " + ex);
            Console.Error.WriteLine(
                "[dq9] hint: this build renders through X11/XWayland; make sure DISPLAY is set (XWayland is enabled by default on GNOME/KDE).");
            Environment.ExitCode = 1;
        }
    }

    public static AppBuilder BuildAvaloniaApp()
    {
        var builder = AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont();

        // DQ9_DEBUG=1 sends Avalonia logs to the terminal (LogToTrace goes to
        // System.Diagnostics.Trace, which is invisible from a shell).
        if (Environment.GetEnvironmentVariable("DQ9_DEBUG") == "1")
            Logger.Sink = new ConsoleLogSink();
        else
            builder = builder.LogToTrace();

        return builder;
    }

    /// <summary>Minimal stderr sink for terminal diagnostics.</summary>
    private sealed class ConsoleLogSink : ILogSink
    {
        public bool IsEnabled(LogEventLevel level, string area) => true;

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate) =>
            Write(area, source, messageTemplate, Array.Empty<object?>());

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate,
            params object?[] propertyValues) =>
            Write(area, source, messageTemplate, propertyValues);

        private static void Write(string area, object? source, string template, object?[] values)
        {
            string formatted;
            try { formatted = string.Format(template, values); }
            catch (FormatException) { formatted = template; }
            Console.Error.WriteLine($"[dq9:{area}] {formatted}");
        }
    }
}
