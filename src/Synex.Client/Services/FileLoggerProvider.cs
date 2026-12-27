using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.Extensions.Logging;
using Synex.Core.Diagnostics;

namespace Synex.Client.Services;

/// <summary>
/// Writes log lines to a date-stamped file under the user's local AppData
/// folder, so a user who hits a problem can send us a plain text file
/// without attaching a debugger. One file per calendar day, kept for
/// <see cref="RetentionDays"/> days. Personal data is redacted, and a log
/// that cannot be written is ignored rather than crashing the app.
/// </summary>
public sealed class FileLoggerProvider : ILoggerProvider
{
    private const int RetentionDays = 14;

    private readonly string _filePath;
    private readonly object _writeLock = new();

    public FileLoggerProvider()
        : this(DefaultLogDirectory())
    {
    }

    public FileLoggerProvider(string logDirectory)
    {
        _filePath = Path.Combine(logDirectory, string.Create(CultureInfo.InvariantCulture, $"synex-{DateTime.Now:yyyyMMdd}.log"));

        try
        {
            Directory.CreateDirectory(logDirectory);
            DeleteOldFiles(logDirectory);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Runs before error handling is set up; the app works without a log.
        }
    }

    /// <summary>Full path of the log file this instance writes to.</summary>
    public string FilePath => _filePath;

    private static string DefaultLogDirectory() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Synex",
        "logs");

    private static void DeleteOldFiles(string logDirectory)
    {
        var limit = DateTime.UtcNow.AddDays(-RetentionDays);

        foreach (var path in Directory.EnumerateFiles(logDirectory, "synex-*.log"))
        {
            if (File.GetLastWriteTimeUtc(path) < limit)
            {
                File.Delete(path);
            }
        }
    }

    public ILogger CreateLogger(string categoryName) => new FileLogger(categoryName, _filePath, _writeLock);

    public void Dispose()
    {
        // Each write opens and closes its own file handle; nothing to flush.
    }

    private sealed class FileLogger(string categoryName, string filePath, object writeLock) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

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

            var line = new StringBuilder()
                .Append(DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss.fff zzz", CultureInfo.InvariantCulture))
                .Append(" [").Append(logLevel).Append("] ")
                .Append(categoryName).Append(": ")
                .Append(formatter(state, exception));

            if (exception is not null)
            {
                line.Append(Environment.NewLine).Append(exception);
            }

            var text = LogRedactor.Redact(
                line.Append(Environment.NewLine).ToString(),
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));

            lock (writeLock)
            {
                try
                {
                    File.AppendAllText(filePath, text, Encoding.UTF8);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    // A failed log write must not break the caller's error handling.
                }
            }
        }
    }
}
