namespace ViscaCamLink.Tests.Infrastructure.Logging;

using System;
using System.IO;

using Microsoft.Extensions.Logging;

using Shouldly;

using ViscaCamLink.Infrastructure.Logging;

using Xunit;

public sealed class FileLoggerProviderTests : IDisposable
{
    private readonly string _logDirectory = Path.Combine(Path.GetTempPath(), $"viscacamlink_logs_{Guid.NewGuid():N}");
    private readonly MutableTimeProvider _timeProvider = new(new DateTimeOffset(2026, 1, 2, 12, 0, 0, TimeSpan.Zero));
    private readonly FileLoggerProvider _provider;

    public FileLoggerProviderTests()
    {
        _provider = new FileLoggerProvider(_logDirectory, _timeProvider);
    }

    public void Dispose()
    {
        _provider.Dispose();

        if (Directory.Exists(_logDirectory))
        {
            Directory.Delete(_logDirectory, recursive: true);
        }
    }

    [Fact]
    public void CreateLogger_Success()
    {
        var logger = _provider.CreateLogger("TestCategory");

        logger.Log(LogLevel.Information, new EventId(1), "Hello", null, (state, _) => state);

        _provider.Dispose();

        var logFilePath = Path.Combine(_logDirectory, "viscacamlink-2026-01-02.log");

        File.Exists(logFilePath).ShouldBeTrue();
        File.ReadAllText(logFilePath).ShouldContain("[INF] [1] TestCategory: Hello");
    }

    [Fact]
    public void MinimumLevel_WhenChanged_AppliesToExistingLoggers()
    {
        var logger = _provider.CreateLogger("TestCategory");

        _provider.MinimumLevel.ShouldBe(LogLevel.Information);
        logger.IsEnabled(LogLevel.Debug).ShouldBeFalse();

        _provider.MinimumLevel = LogLevel.Debug;

        logger.IsEnabled(LogLevel.Debug).ShouldBeTrue();
    }

    [Fact]
    public void Log_AfterDispose_DoesNotThrowOrReopenFile()
    {
        var logger = _provider.CreateLogger("TestCategory");
        _provider.Dispose();

        Should.NotThrow(() =>
            logger.Log(LogLevel.Information, new EventId(1), "After dispose", null, (state, _) => state));

        Directory.GetFiles(_logDirectory, "*.log").ShouldBeEmpty();
    }

    [Fact]
    public void Log_WhenLogDirectoryIsUnavailable_DoesNotThrow()
    {
        var logger = _provider.CreateLogger("TestCategory");
        Directory.Delete(_logDirectory);

        Should.NotThrow(() =>
            logger.Log(LogLevel.Information, new EventId(1), "Unavailable", null, (state, _) => state));
    }

    [Fact]
    public void TwoProviders_CanWriteToTheSameFile()
    {
        using var secondProvider = new FileLoggerProvider(_logDirectory, _timeProvider);
        var firstLogger = _provider.CreateLogger("FirstProvider");
        var secondLogger = secondProvider.CreateLogger("SecondProvider");

        firstLogger.Log(LogLevel.Information, new EventId(1), "First entry", null, (state, _) => state);
        secondLogger.Log(LogLevel.Information, new EventId(2), "Second entry", null, (state, _) => state);

        secondProvider.Dispose();
        _provider.Dispose();

        var logFilePath = Path.Combine(_logDirectory, "viscacamlink-2026-01-02.log");
        File.ReadAllText(logFilePath).ShouldContain("FirstProvider: First entry");
        File.ReadAllText(logFilePath).ShouldContain("SecondProvider: Second entry");
    }

    [Fact]
    public void CreateLogger_WhenDateChanges_WritesToNewFile()
    {
        var logger = _provider.CreateLogger("TestCategory");

        logger.Log(LogLevel.Information, new EventId(1), "Day one", null, (state, _) => state);

        _timeProvider.Now = _timeProvider.Now.AddDays(1);

        logger.Log(LogLevel.Information, new EventId(1), "Day two", null, (state, _) => state);

        _provider.Dispose();

        File.Exists(Path.Combine(_logDirectory, "viscacamlink-2026-01-02.log")).ShouldBeTrue();
        File.Exists(Path.Combine(_logDirectory, "viscacamlink-2026-01-03.log")).ShouldBeTrue();
    }

    [Fact]
    public void CreateLogger_WhenOldLogFilesExist_DeletesFilesOutsideRetention()
    {
        var expiredLogPath = Path.Combine(_logDirectory, "viscacamlink-2025-12-19.log");
        var retainedLogPath = Path.Combine(_logDirectory, "viscacamlink-2025-12-20.log");
        var unrelatedFilePath = Path.Combine(_logDirectory, "viscacamlink-notes.log");

        File.WriteAllText(expiredLogPath, "expired");
        File.WriteAllText(retainedLogPath, "retained");
        File.WriteAllText(unrelatedFilePath, "unrelated");

        var logger = _provider.CreateLogger("TestCategory");

        logger.Log(LogLevel.Information, new EventId(1), "Hello", null, (state, _) => state);

        File.Exists(expiredLogPath).ShouldBeFalse();
        File.Exists(retainedLogPath).ShouldBeTrue();
        File.Exists(unrelatedFilePath).ShouldBeTrue();
    }

    private sealed class MutableTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
