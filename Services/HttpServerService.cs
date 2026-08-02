using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using HttpApiSimulator.Core;
using HttpApiSimulator.Models;

namespace HttpApiSimulator.Services
{
    public class HttpServerService
    {
        private readonly RequestRouter _requestRouter;
        private readonly LogService _logService;
        private HttpListener _listener;
        private CancellationTokenSource _cts;
        private Task _listenerTask;

        public event Action<LogEntry> OnLogEntry;
        public bool IsRunning { get; private set; }

        public HttpServerService(RequestRouter requestRouter, LogService logService)
        {
            _requestRouter = requestRouter;
            _logService = logService;

            // Subscribe to log service events and forward them
            _logService.NewLogEntry += (entry) => OnLogEntry?.Invoke(entry);
        }

        public void Start(string prefix)
        {
            if (IsRunning)
            {
                throw new InvalidOperationException("Server is already running");
            }

            _listener = new HttpListener();
            _listener.Prefixes.Add(prefix);

            try
            {
                _listener.Start();
                IsRunning = true;

                _logService.Log($"Server started on {prefix}", LogLevel.Success);

                _cts = new CancellationTokenSource();
                _listenerTask = Task.Run(() => AcceptConnectionsAsync(_cts.Token));
            }
            catch (HttpListenerException ex)
            {
                // Handle port already in use error
                if (ex.ErrorCode == 32 || ex.ErrorCode == 183) // ERROR_SHARING_VIOLATION or ERROR_ALREADY_EXISTS
                {
                    IsRunning = false;
                    _logService.Log($"Port is already in use: {ex.Message}", LogLevel.Error);
                    throw new InvalidOperationException($"Port is already in use. Please choose a different port.", ex);
                }

                IsRunning = false;
                _logService.Log($"Failed to start server: {ex.Message}", LogLevel.Error);
                throw;
            }
            catch (Exception ex)
            {
                IsRunning = false;
                _logService.Log($"Failed to start server: {ex.Message}", LogLevel.Error);
                throw;
            }
        }

        private async Task AcceptConnectionsAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested && _listener != null && _listener.IsListening)
            {
                try
                {
                    var context = await _listener.GetContextAsync();

                    // Process request in background to continue accepting new connections
                    _ = Task.Run(async () =>
                    {
                        try
                        {
                            await _requestRouter.RouteAsync(context);
                        }
                        catch (Exception ex)
                        {
                            _logService.Log($"Error processing request: {ex.Message}", LogLevel.Error);
                        }
                    }, cancellationToken);
                }
                catch (HttpListenerException)
                {
                    // Listener was stopped, exit gracefully
                    break;
                }
                catch (ObjectDisposedException)
                {
                    // Listener was disposed, exit gracefully
                    break;
                }
                catch (Exception ex)
                {
                    if (!cancellationToken.IsCancellationRequested)
                    {
                        _logService.Log($"Error accepting connection: {ex.Message}", LogLevel.Error);
                    }
                }
            }
        }

        public void Stop()
        {
            if (!IsRunning)
            {
                return;
            }

            try
            {
                _cts?.Cancel();
                _listener?.Stop();
                _listener?.Close();

                _listenerTask?.Wait(TimeSpan.FromSeconds(5));

                IsRunning = false;
                _logService.Log("Server stopped", LogLevel.Info);
            }
            catch (Exception ex)
            {
                _logService.Log($"Error stopping server: {ex.Message}", LogLevel.Error);
                throw;
            }
            finally
            {
                _cts?.Dispose();
                _cts = null;
                _listener = null;
                _listenerTask = null;
            }
        }
    }
}
