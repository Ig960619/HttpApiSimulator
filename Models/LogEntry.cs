using System;

namespace HttpApiSimulator.Models
{
    public enum LogLevel
    {
        Info,
        Success,
        Warning,
        Error,
        Request
    }

    public class LogEntry
    {
        public DateTime Timestamp { get; set; }
        public string Message { get; set; } = string.Empty;
        public LogLevel Level { get; set; }

        public string Color => Level switch
        {
            LogLevel.Success => "#4CAF50",
            LogLevel.Warning => "#FF9800",
            LogLevel.Error => "#F44336",
            LogLevel.Request => "#2196F3",
            _ => "#FFFFFF"
        };
    }
}
