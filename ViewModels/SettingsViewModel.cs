using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CoolBoxApp.Models;
using CoolBoxApp.Services;
using Microsoft.Extensions.Logging;
using System.Windows.Input;

namespace CoolBoxApp.ViewModels
{
    public class SettingsViewModel : ObservableObject
    {
        private readonly ISettingsService _settingsService;
        private readonly IDialogService? _dialogService;
        private readonly IStartupTaskService? _startupTaskService;
        private readonly ILogger<SettingsViewModel>? _logger;
        private Settings _settings = new Settings();

        public event Action<object?, bool>? RequestClose;

        public SettingsViewModel(ISettingsService settingsService, IDialogService? dialogService = null, IStartupTaskService? startupTaskService = null, ILogger<SettingsViewModel>? logger = null)
        {
            _settingsService = settingsService;
            _dialogService = dialogService;
            _startupTaskService = startupTaskService;
            _logger = logger;

            SaveCommand = new RelayCommand(async () => await SaveAsync());
            CancelCommand = new RelayCommand(Cancel);
            BrowseCommand = new RelayCommand(OnBrowse);
        }

        public bool StartAtLogin
        {
            get => _settings.StartAtLogin;
            set
            {
                if (_settings.StartAtLogin == value) return;
                _settings.StartAtLogin = value;
                OnPropertyChanged();
            }
        }
        public bool ConnectOnStartup
        {
            get => _settings.ConnectOnStartup;
            set
            {
                if (_settings.ConnectOnStartup == value) return;
                _settings.ConnectOnStartup = value;
                OnPropertyChanged();
            }
        }

        public bool StartMinimized
        {
            get => _settings.StartMinimized;
            set
            {
                if (_settings.StartMinimized == value) return;
                _settings.StartMinimized = value;
                OnPropertyChanged();
            }
        }

        public bool StartupConfigEnabled
        {
            get => _settings.StartupConfigEnabled;
            set
            {
                if (_settings.StartupConfigEnabled == value) return;
                _settings.StartupConfigEnabled = value;
                OnPropertyChanged();
            }
        }

        public string? StartupConfigPath
        {
            get => _settings.StartupConfigPath;
            set
            {
                if (_settings.StartupConfigPath == value) return;
                _settings.StartupConfigPath = value;
                OnPropertyChanged();
            }
        }

        public bool VuMeterEnabled
        {
            get => _settings.VuMeterEnabled;
            set
            {
                if (_settings.VuMeterEnabled == value) return;
                _settings.VuMeterEnabled = value;
                OnPropertyChanged();
            }
        }

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }
        public ICommand BrowseCommand { get; }

        public async Task InitializeAsync()
        {
            _settings = await _settingsService.LoadAsync();
            // push values to properties
            OnPropertyChanged(nameof(StartAtLogin));
            OnPropertyChanged(nameof(ConnectOnStartup));
            OnPropertyChanged(nameof(StartMinimized));
            OnPropertyChanged(nameof(StartupConfigEnabled));
            OnPropertyChanged(nameof(StartupConfigPath));
            OnPropertyChanged(nameof(VuMeterEnabled));
        }

        private async Task SaveAsync()
        {
            try
            {
                await _settingsService.SaveAsync(_settings);

                // Manage Task Scheduler entry if service is available
                if (_startupTaskService != null)
                {
                    if (StartAtLogin)
                    {
                        try
                        {
                            _startupTaskService.Register(StartMinimized, ConnectOnStartup, StartupConfigEnabled ? StartupConfigPath : null);
                        }
                        catch (Exception ex)
                        {
                            _logger?.LogError(ex, "Failed to register startup task.");
                        }
                    }
                    else
                    {
                        try
                        {
                            _startupTaskService.Remove();
                        }
                        catch (Exception ex)
                        {
                            _logger?.LogError(ex, "Failed to remove startup task.");
                        }
                    }
                }

                RequestClose?.Invoke(this, true);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Failed to save settings");
                RequestClose?.Invoke(this, false);
            }
        }

        private void Cancel()
        {
            RequestClose?.Invoke(this, false);
        }

        private void OnBrowse()
        {
            try
            {
                var initial = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                var folder = System.IO.Path.Combine(initial, "CoolBoxApp");
                var path = _dialogService?.ShowOpenFile("Select startup configuration", "JSON Files (*.json)|*.json|All files (*.*)|*.*", folder);
                if (!string.IsNullOrEmpty(path))
                {
                    StartupConfigPath = path;
                    StartupConfigEnabled = true;
                }
            }
            catch { }
        }
    }
}