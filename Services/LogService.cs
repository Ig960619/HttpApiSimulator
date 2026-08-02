using System;
using HttpApiSimulator.Models;

namespace HttpApiSimulator.Services
{
    public class LogService
    {
        private readonly object _lock = new object();

        public event Action<LogEntry> NewLogEntry;

        public void Log(string message, LogLevel level)
        {
            var entry = new LogEntry
            {
                Timestamp = DateTime.Now,
                Message = message,
                Level = level
            };

            lock (_lock)
            {
                NewLogEntry?.Invoke(entry);
            }
        }

        public void LogRequest(string method, string path)
        {
            Log($"→ {method} {path}", LogLevel.Request);
        }

        public void LogResponse(int statusCode, string body)
        {
            LogLevel level;
            if (statusCode >= 200 && statusCode < 300)
            {
                level = LogLevel.Success;
            }
            else if (statusCode >= 400 && statusCode < 500)
            {
                level = LogLevel.Warning;
            }
            else if (statusCode >= 500)
            {
                level = LogLevel.Error;
            }
            else
            {
                level = LogLevel.Info;
            }

            Log($"← {statusCode} {body}", level);
        }
    }
}
