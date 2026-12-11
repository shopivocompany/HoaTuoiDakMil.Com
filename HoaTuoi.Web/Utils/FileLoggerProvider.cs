using System.Collections.Concurrent;
using System.Text;

namespace HoaTuoi.Web.Utils
{
    /// <summary>
    /// Ghi log ra file theo ngày: logs/yyyy-MM-dd.log (cạnh API). Mặc định chỉ ghi từ mức Warning trở lên
    /// (lỗi hệ thống, gửi email lỗi, không giải mã được cấu hình...), tự xóa file cũ hơn RetainDays ngày.
    /// Cấu hình trong appsettings.json, mục "FileLogging". Không dùng thư viện ngoài.
    /// </summary>
    public sealed class FileLoggerProvider : ILoggerProvider
    {
        private readonly string _folder;
        private readonly LogLevel _minLevel;
        private readonly int _retainDays;
        private readonly object _lock = new();
        private readonly ConcurrentDictionary<string, FileLogger> _loggers = new();
        private DateTime _lastCleanup = DateTime.MinValue;

        public FileLoggerProvider(string folder, LogLevel minLevel, int retainDays)
        {
            _folder = folder;
            _minLevel = minLevel;
            _retainDays = Math.Max(1, retainDays);
            Directory.CreateDirectory(_folder);
        }

        public ILogger CreateLogger(string categoryName) =>
            _loggers.GetOrAdd(categoryName, name => new FileLogger(name, this));

        public void Dispose() => _loggers.Clear();

        internal bool IsEnabled(LogLevel level) => level != LogLevel.None && level >= _minLevel;

        internal void Write(string category, LogLevel level, string message, Exception? exception)
        {
            var now = DateTime.UtcNow;
            // Giờ theo múi giờ SAD chọn (Cấu hình > Chung > Hiển thị ngày giờ), kèm độ lệch để đối chiếu (04/12/2026)
            var zone = TimeZoneInfo.CreateCustomTimeZone("VN+7", TimeSpan.FromHours(7), "UTC+07", "UTC+07");   // giờ Việt Nam
            var local = TimeZoneInfo.ConvertTimeFromUtc(now, zone);
            var off = zone.GetUtcOffset(now);
            string offText = (off < TimeSpan.Zero ? "-" : "+") + off.Duration().ToString(@"hh\:mm");
            var sb = new StringBuilder();
            sb.Append(local.ToString("yyyy-MM-dd HH:mm:ss.fff")).Append(" (").Append(offText).Append(") [").Append(LevelText(level)).Append("] ")
              .Append(category).Append(": ").Append(message);
            if (exception != null) sb.AppendLine().Append(exception);
            sb.AppendLine();

            string path = Path.Combine(_folder, local.ToString("yyyy-MM-dd") + ".log");   // tên file theo ngày địa phương
            lock (_lock)
            {
                try
                {
                    File.AppendAllText(path, sb.ToString(), Encoding.UTF8);
                    if ((now - _lastCleanup).TotalHours >= 12) Cleanup(now);
                }
                catch
                {
                    // Không ghi được log (ổ đầy, khóa file...) thì bỏ qua, tuyệt đối không làm hỏng request
                }
            }
        }

        private void Cleanup(DateTime now)
        {
            _lastCleanup = now;
            foreach (var file in Directory.GetFiles(_folder, "*.log"))
            {
                if (File.GetLastWriteTimeUtc(file) < now.AddDays(-_retainDays))
                    File.Delete(file);
            }
        }

        private static string LevelText(LogLevel level) => level switch
        {
            LogLevel.Trace => "TRACE",
            LogLevel.Debug => "DEBUG",
            LogLevel.Information => "INFO",
            LogLevel.Warning => "WARN",
            LogLevel.Error => "ERROR",
            LogLevel.Critical => "FATAL",
            _ => level.ToString().ToUpperInvariant()
        };

        private sealed class FileLogger : ILogger
        {
            private readonly string _category;
            private readonly FileLoggerProvider _provider;

            public FileLogger(string category, FileLoggerProvider provider)
            {
                _category = category;
                _provider = provider;
            }

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => _provider.IsEnabled(logLevel);

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                                    Func<TState, Exception?, string> formatter)
            {
                if (!IsEnabled(logLevel)) return;
                _provider.Write(_category, logLevel, formatter(state, exception), exception);
            }
        }
    }
}
