using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.Extensions.Logging;

namespace Synex.Client.Services;

/// <summary>
/// Writes log lines to a date-stamped file under the user's local AppData
/// folder, so a user who hits a problem can send us a plain text file
/// without attaching a debugger. One file per calendar day; old files are
/// left for the user to delete (no built-in retention yet).
/// </summary>
public sealed class FileLoggerProvider : ILoggerProvider
{
    private readonly string _filePath;
    private readonly object _writeLock = new();

    public FileLoggerProvider()
        : this(DefaultLogDirectory())
    {
    }

    public FileLoggerProvider(string logDirectory)
    {
        Directory.CreateDirectory(logDirectory);
        _filePath = Path.Combine(logDirectory, string.Create(CultureInfo.InvariantCulture, $"synex-{DateTime.Now:yyyyMMdd}.log"));
    }

    /// <summary>Full path of the log file this instance writes to.</summary>
    public string FilePath => _filePath;

    private static string DefaultLogDirectory() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Synex",
        "logs");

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

            lock (writeLock)
            {
                File.AppendAllText(filePath, line.Append(Environment.NewLine).ToString(), Encoding.UTF8);
            }
        }
    }
}
