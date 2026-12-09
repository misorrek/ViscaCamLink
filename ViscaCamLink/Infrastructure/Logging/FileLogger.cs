namespace ViscaCamLink.Infrastructure.Logging;

using System;
using System.Globalization;

using Microsoft.Extensions.Logging;

public class FileLogger(
    string categoryName,
    Action<string> writeEntry,
    TimeProvider timeProvider,
    Func<LogLevel> minimumLevel) : ILogger
{
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None && logLevel >= minimumLevel();

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (!IsEnabled(logLevel))
        {
            return;
        }

        var timestamp = timeProvider.GetLocalNow().ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);
        var level = logLevel switch
        {
            LogLevel.Trace => "TRC",
            LogLevel.Debug => "DBG",
            LogLevel.Information => "INF",
            LogLevel.Warning => "WRN",
            LogLevel.Error => "ERR",
            LogLevel.Critical => "CRT",
            _ => "???"
        };

        var message = formatter(state, exception);
        // Event IDs are the fixed numbers from the [LoggerMessage] attributes (for example 4020). Unlogged events have ID 0.
        var eventPart = eventId.Id != 0 ? $"[{eventId.Id}] " : string.Empty;
        var entry = $"{timestamp} [{level}] {eventPart}{categoryName}: {message}";

        if (exception is not null)
        {
            entry += Environment.NewLine + exception;
        }

        writeEntry(entry);
    }
}
