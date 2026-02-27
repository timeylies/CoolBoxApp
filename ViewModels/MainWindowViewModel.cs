using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CoolBoxApp.Models;
using CoolBoxApp.Services;
using Microsoft.Extensions.Logging;
using System.ComponentModel;
using System.IO;
using System.Windows.Input;

namespace CoolBoxApp.ViewModels
{
    public class MainWindowViewModel : ObservableObject
    {
        private readonly IActionsStore _store;
        private readonly ArduinoHandler _arduino;
        private readonly VoicemeeterHandler _voicemeeter;
        private readonly IDialogService _dialogService;
        private readonly ILogger<MainWindowViewModel> _logger;

        public System.Collections.ObjectModel.ObservableCollection<ActionItem> Entries => _store.Entries;

        public string StatusText
        {
            get => _store.StatusText;
            set => _store.StatusText = value;
        }
        public string ConnectButtonText
        {
            get => _store.ConnectButtonText;
            set => _store.ConnectButtonText = value;
        }

        public ActionItem? SelectedAction
        {
            get => _store.SelectedAction;
            set => _store.SelectedAction = value;
        }

        public ICommand ConnectCommand { get; }
        public ICommand AddActionCommand { get; }
        public ICommand EditCommand { get; }
        public ICommand DeleteCommand { get; }

        public ICommand NewCommand { get; }
        public ICommand OpenCommand { get; }
        public ICommand SaveCommand { get; }
        public ICommand SaveAsCommand { get; }

        public ICommand SettingsCommand { get; }


        public MainWindowViewModel(IActionsStore store, ArduinoHandler arduino, VoicemeeterHandler voicemeeter, IDialogService dialogService, ILogger<MainWindowViewModel> logger)
        {
            _store = store;
            _arduino = arduino;
            _voicemeeter = voicemeeter;
            _dialogService = dialogService;
            _logger = logger;

            // Forward store changes so ViewModel bindings update
            _store.PropertyChanged += Store_PropertyChanged;

            ConnectCommand = new RelayCommand(OnConnect);
            AddActionCommand = new RelayCommand(OnAddAction);
            EditCommand = new RelayCommand(OnEditAction);
            DeleteCommand = new RelayCommand(OnDeleteAction);

            NewCommand = new RelayCommand(OnNewConfig);
            OpenCommand = new RelayCommand(OnOpenConfig);
            SaveCommand = new RelayCommand(OnSaveConfig);
            SaveAsCommand = new RelayCommand(OnSaveAsConfig);

            SettingsCommand = new RelayCommand(OnSettings);

            //check connection
        }

        private void Store_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            // Propagate the exact property name from the store to the ViewModel bindings
            // ObservableObject exposes protected OnPropertyChanged which we can call here
            if (!string.IsNullOrEmpty(e.PropertyName))
            {
                OnPropertyChanged(e.PropertyName);
            }
            else
            {
                // fallback: notify all visible properties
                OnPropertyChanged(nameof(StatusText));
                OnPropertyChanged(nameof(ConnectButtonText));
                OnPropertyChanged(nameof(SelectedAction));
                OnPropertyChanged(nameof(Entries));
            }
        }

        public void Log(string message)
        {
            _store.AppendStatus(message);
            _logger.LogInformation("{Message}", message);
        }

        public async Task InitializeAsync()
        {
            try
            {
                await _voicemeeter.InitializeAsync();
            }
            catch
            {
                // already logged by VoicemeeterHandler/UiLogger
            }
        }

        public async Task ShutdownAsync()
        {
            try
            {
                await _voicemeeter.ShutdownAsync();
            }
            catch { }

            try
            {
                _arduino?.disconnect();
            }
            catch { }
        }

        public void OnConnect()
        {
            bool connected = _arduino.toggleConnection();
            _store.UpdateConnectButtonText(connected ? "Disconnect" : "Connect");
        }
        int maxPageNumber = 9;
        private void OnAddAction()
        {
            if (Entries.Count < maxPageNumber * 3)
            {
                _dialogService.ShowActionEdit(-1);
                _arduino.update();
            }
        }

        private void OnEditAction()
        {
            if (SelectedAction == null) return;
            int idx = Entries.IndexOf(SelectedAction);
            if (idx >= 0)
            {
                _dialogService.ShowActionEdit(idx);
                _arduino.update();
            }
        }

        private void OnDeleteAction()
        {
            if (SelectedAction == null) return;
            Entries.Remove(SelectedAction);
            _arduino.update();
        }
        private void OnNewConfig()
        {
            Entries.Clear();
            _store.ClearFilePath();
            _arduino.update();
            Log("Clearing Entries...");
        }
        private void OnOpenConfig()
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CoolBoxApp");
            try
            {
                Directory.CreateDirectory(folder);
            }
            catch
            {
                // ignore - if we can't create, OpenFileDialog will still allow selection elsewhere
            }

            using var dlg = new OpenFileDialog()
            {
                Title = "Open Actions Configuration",
                Filter = "JSON Files (*.json)|*.json|All files (*.*)|*.*",
                DefaultExt = "json",
                AddExtension = true,
                FileName = "actions.json",
                InitialDirectory = folder
            };

            if (dlg.ShowDialog() == DialogResult.OK)
            {
                _store.Load(dlg.FileName);
                _arduino.update();
            }
            else
            {
                Log("Open canceled by user.");
            }
        }
        private void OnSaveConfig()
        {
            _store.Save();
        }
        private void OnSaveAsConfig()
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CoolBoxApp");
            try
            {
                Directory.CreateDirectory(folder);
            }
            catch
            {
                // ignore - if we can't create, SaveFileDialog will still allow selection elsewhere
            }

            using var dlg = new SaveFileDialog
            {
                Title = "Save Actions As",
                Filter = "JSON Files (*.json)|*.json|All files (*.*)|*.*",
                DefaultExt = "json",
                AddExtension = true,
                FileName = "actions.json",
                InitialDirectory = folder
            };

            if (dlg.ShowDialog() == DialogResult.OK)
            {
                _store.Save(dlg.FileName);
            }
            else
            {
                Log("Save As canceled by user.");
            }
        }

        private void OnSettings()
        {
            //open settings window
            _dialogService.ShowSettings();
        }
    }
}