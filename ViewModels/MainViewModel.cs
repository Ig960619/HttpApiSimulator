using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using HttpApiSimulator.Core;
using HttpApiSimulator.Helpers;
using HttpApiSimulator.Models;
using HttpApiSimulator.Repositories;
using HttpApiSimulator.Services;

namespace HttpApiSimulator.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private readonly TokenService _tokenService;
        private readonly LogService _logService;
        private readonly HttpServerService _httpServerService;
        
        private string _serverStatus = "ОСТАНОВЛЕН";
        private bool _isServerRunning;
        private string _authToken = string.Empty;
        private string _port = "5000";

        public event PropertyChangedEventHandler PropertyChanged;

        public MainViewModel()
        {
            // Initialize services
            _tokenService = new TokenService();
            _logService = new LogService();
            
            var userRepository = new UserRepository();
            var authMiddleware = new AuthMiddleware(_tokenService);
            var userController = new UserController(userRepository);
            var requestRouter = new RequestRouter(authMiddleware, userController, _logService);
            
            _httpServerService = new HttpServerService(requestRouter, _logService);

            // Initialize collections
            LogEntries = new ObservableCollection<LogEntry>();
            Endpoints = new ObservableCollection<EndpointInfo>
            {
                new EndpointInfo { Method = "GET", Path = "/api/users", Description = "Получить всех пользователей" },
                new EndpointInfo { Method = "POST", Path = "/api/users", Description = "Создать пользователя" },
                new EndpointInfo { Method = "GET", Path = "/api/users/{id}", Description = "Получить пользователя по ID" },
                new EndpointInfo { Method = "PUT", Path = "/api/users/{id}", Description = "Обновить пользователя" },
                new EndpointInfo { Method = "DELETE", Path = "/api/users/{id}", Description = "Удалить пользователя" }
            };

            // Initialize commands
            StartServerCommand = new RelayCommand(ExecuteStartServer, CanExecuteStartServer);
            StopServerCommand = new RelayCommand(ExecuteStopServer, CanExecuteStopServer);
            RestartServerCommand = new RelayCommand(ExecuteRestartServer, CanExecuteRestartServer);
            CopyTokenCommand = new RelayCommand(ExecuteCopyToken, CanExecuteCopyToken);
            ClearLogsCommand = new RelayCommand(ExecuteClearLogs);

            // Subscribe to log service events
            _logService.NewLogEntry += OnNewLogEntry;
        }

        // Properties
        public string ServerStatus
        {
            get => _serverStatus;
            set
            {
                if (_serverStatus != value)
                {
                    _serverStatus = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool IsServerRunning
        {
            get => _isServerRunning;
            set
            {
                if (_isServerRunning != value)
                {
                    _isServerRunning = value;
                    OnPropertyChanged();
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public string AuthToken
        {
            get => _authToken;
            set
            {
                if (_authToken != value)
                {
                    _authToken = value;
                    OnPropertyChanged();
                }
            }
        }

        public string Port
        {
            get => _port;
            set
            {
                if (_port != value)
                {
                    _port = value;
                    OnPropertyChanged();
                }
            }
        }

        public ObservableCollection<LogEntry> LogEntries { get; }
        public ObservableCollection<EndpointInfo> Endpoints { get; }

        // Commands
        public ICommand StartServerCommand { get; }
        public ICommand StopServerCommand { get; }
        public ICommand RestartServerCommand { get; }
        public ICommand CopyTokenCommand { get; }
        public ICommand ClearLogsCommand { get; }

        // Command implementations
        private bool CanExecuteStartServer(object parameter)
        {
            return !IsServerRunning && !string.IsNullOrWhiteSpace(Port);
        }

        private void ExecuteStartServer(object parameter)
        {
            try
            {
                // Generate and set token
                AuthToken = $"Bearer {_tokenService.CurrentToken}";

                // Start server
                var prefix = $"http://localhost:{Port}/";
                _httpServerService.Start(prefix);

                // Sync status with actual server state
                IsServerRunning = _httpServerService.IsRunning;
                ServerStatus = IsServerRunning ? "ЗАПУЩЕН" : "ОСТАНОВЛЕН";
            }
            catch (Exception ex)
            {
                IsServerRunning = _httpServerService.IsRunning;
                ServerStatus = "ОСТАНОВЛЕН";
                AuthToken = string.Empty;
                _logService.Log($"Ошибка запуска сервера: {ex.Message}", LogLevel.Error);
            }
        }

        private bool CanExecuteStopServer(object parameter)
        {
            return IsServerRunning;
        }

        private void ExecuteStopServer(object parameter)
        {
            try
            {
                _httpServerService.Stop();
                
                // Sync status with actual server state
                IsServerRunning = _httpServerService.IsRunning;
                ServerStatus = IsServerRunning ? "ЗАПУЩЕН" : "ОСТАНОВЛЕН";
                
                if (!IsServerRunning)
                {
                    AuthToken = string.Empty;
                }
            }
            catch (Exception ex)
            {
                IsServerRunning = _httpServerService.IsRunning;
                _logService.Log($"Ошибка остановки сервера: {ex.Message}", LogLevel.Error);
            }
        }

        private bool CanExecuteRestartServer(object parameter)
        {
            return IsServerRunning && !string.IsNullOrWhiteSpace(Port);
        }

        private async void ExecuteRestartServer(object parameter)
        {
            try
            {
                ServerStatus = "ПЕРЕЗАПУСК...";
                _logService.Log("Перезапуск сервера...", LogLevel.Info);

                // Stop server
                _httpServerService.Stop();
                IsServerRunning = _httpServerService.IsRunning;

                // Wait a moment
                await System.Threading.Tasks.Task.Delay(500);

                // Generate new token
                AuthToken = $"Bearer {_tokenService.CurrentToken}";

                // Start server
                var prefix = $"http://localhost:{Port}/";
                _httpServerService.Start(prefix);

                // Sync status with actual server state
                IsServerRunning = _httpServerService.IsRunning;
                ServerStatus = IsServerRunning ? "ЗАПУЩЕН" : "ОСТАНОВЛЕН";
                
                if (IsServerRunning)
                {
                    _logService.Log("Сервер успешно перезапущен", LogLevel.Success);
                }
            }
            catch (Exception ex)
            {
                IsServerRunning = _httpServerService.IsRunning;
                ServerStatus = IsServerRunning ? "ЗАПУЩЕН" : "ОСТАНОВЛЕН";
                
                if (!IsServerRunning)
                {
                    AuthToken = string.Empty;
                }
                
                _logService.Log($"Ошибка перезапуска сервера: {ex.Message}", LogLevel.Error);
            }
        }

        private bool CanExecuteCopyToken(object parameter)
        {
            return !string.IsNullOrWhiteSpace(AuthToken);
        }

        private void ExecuteCopyToken(object parameter)
        {
            try
            {
                Clipboard.SetText(AuthToken);
                _logService.Log("Токен скопирован в буфер обмена", LogLevel.Info);
            }
            catch (Exception ex)
            {
                _logService.Log($"Ошибка копирования токена: {ex.Message}", LogLevel.Error);
            }
        }

        private void ExecuteClearLogs(object parameter)
        {
            LogEntries.Clear();
        }

        // Cleanup method to stop server on application exit
        public void Cleanup()
        {
            // Check actual server state before cleanup
            if (_httpServerService.IsRunning)
            {
                try
                {
                    _httpServerService.Stop();
                    IsServerRunning = _httpServerService.IsRunning;
                    ServerStatus = "ОСТАНОВЛЕН";
                }
                catch (Exception ex)
                {
                    _logService.Log($"Ошибка при остановке сервера во время закрытия: {ex.Message}", LogLevel.Error);
                }
            }
        }

        // Event handlers
        private void OnNewLogEntry(LogEntry entry)
        {
            // Add log entry to collection on UI thread
            Application.Current.Dispatcher.Invoke(() =>
            {
                LogEntries.Add(entry);
            });
        }

        // INotifyPropertyChanged implementation
        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
