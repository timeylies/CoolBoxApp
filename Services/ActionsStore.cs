using CoolBoxApp.Models;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Path = System.IO.Path;

namespace CoolBoxApp.Services
{
    public class ActionsStore : IActionsStore, INotifyPropertyChanged
    {

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? caller = null)
        {
            if (PropertyChanged != null)
                PropertyChanged(this, new PropertyChangedEventArgs(caller));
        }

        // Initialize correctly
        public ObservableCollection<ActionItem> Entries { get; } = new ObservableCollection<ActionItem>();

        private readonly ILogger<ActionsStore> _logger;

        public ActionsStore(ILogger<ActionsStore> logger)
        {
            _logger = logger;
            _logger.LogDebug("ActionsStore ctor called");

            // Keep action numbers consistent whenever the collection changes
            Entries.CollectionChanged += Entries_CollectionChanged;
        }

        private void Entries_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            try
            {
                _logger.LogDebug("Entries.CollectionChanged: Action={Action}, NewCount={Count}", e.Action, Entries.Count);
                ReindexActionNumbers();
                OnPropertyChanged(nameof(Entries));
            }
            catch (System.Exception ex)
            {
                // Log but do not throw to keep UI responsive
                _logger.LogError(ex, "Error handling collection change");
            }
        }

        private void ReindexActionNumbers()
        {
            _logger.LogDebug("Reindexing {Count} action numbers", Entries.Count);
            for (int i = 0; i < Entries.Count; i++)
            {
                var expected = i + 1;
                if (Entries[i].ActionNumber != expected)
                {
                    _logger.LogTrace("Updating ActionNumber for entry at index {Index} from {Old} to {New}", i, Entries[i].ActionNumber, expected);
                    Entries[i].ActionNumber = expected;
                }
            }
        }

        private ActionItem? _selectedAction;
        public ActionItem? SelectedAction
        {
            get => _selectedAction;
            set
            {
                if (_selectedAction != value)
                {
                    _selectedAction = value;
                    OnPropertyChanged();
                }
            }
        }

        private string _statusText = string.Empty;
        public string StatusText
        {
            get => _statusText;
            set
            {
                if (_statusText != value)
                {
                    _statusText = value;
                    OnPropertyChanged();
                }
            }
        }

        private string _connectButtonText = "Connect";
        public string ConnectButtonText
        {
            get => _connectButtonText;
            set
            {
                if (_connectButtonText != value)
                {
                    _connectButtonText = value;
                    OnPropertyChanged();

                }
            }
        }

        public void AppendStatus(string message)
        {
            // use property setter so notifications are consistent
            try
            {
                StatusText += (string.IsNullOrEmpty(StatusText) ? "" : "\n") + message;
            }
            catch (System.Exception ex)
            {
                // Shouldn't happen, but log if it does
                _logger.LogError(ex, "Failed to append status text");
            }

            // Also log to application logs
            _logger.LogInformation("Status: {Message}", message);
        }

        public void UpdateConnectButtonText(string text)
        {
            ConnectButtonText = text;
            _logger.LogDebug("Connect button text updated to {Text}", text);
        }
        // Persistence implementation

        public string? CurrentFilePath { get; private set; }

        private static string GetDefaultFilePath()
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CoolBoxApp");
            Directory.CreateDirectory(folder);
            return Path.Combine(folder, "actions.json");
        }

        public void Save(string? filePath = null)
        {
            try
            {
                var path = filePath ?? CurrentFilePath ?? GetDefaultFilePath();
                _logger.LogInformation("Saving actions to {Path}", path);

                var options = new JsonSerializerOptions
                {
                    WriteIndented = true,
                    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
                };

                // Create a simple list to serialize (avoid serializing ObservableCollection internal state)
                var list = new System.Collections.Generic.List<ActionItem>(Entries);

                var json = JsonSerializer.Serialize(list, options);
                File.WriteAllText(path, json);
                CurrentFilePath = path;
                OnPropertyChanged(nameof(CurrentFilePath));
                AppendStatus($"Actions saved to: {path}");
                _logger.LogInformation("Actions successfully saved to {Path}", path);
            }
            catch (System.Exception ex)
            {
                _logger.LogError(ex, "Failed to save actions");
                AppendStatus($"Failed to save actions: {ex.Message}");
            }
        }

        public void Load(string? filePath = null)
        {
            try
            {
                var path = filePath ?? GetDefaultFilePath();
                _logger.LogInformation("Loading actions from {Path}", path);

                if (!File.Exists(path))
                {
                    AppendStatus($"No actions file found at {path}. Starting with empty list.");
                    CurrentFilePath = path;
                    OnPropertyChanged(nameof(CurrentFilePath));
                    _logger.LogWarning("No actions file found at {Path}", path);
                    return;
                }

                var json = File.ReadAllText(path);
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };

                var list = JsonSerializer.Deserialize<System.Collections.Generic.List<ActionItem>>(json, options);
                Entries.Clear();
                if (list != null)
                {
                    foreach (var item in list)
                    {
                        Entries.Add(item);
                    }
                }

                CurrentFilePath = path;
                OnPropertyChanged(nameof(CurrentFilePath));
                OnPropertyChanged(nameof(Entries));
                AppendStatus($"Actions loaded from: {path}");
                _logger.LogInformation("Actions loaded from {Path} with {Count} entries", path, Entries.Count);
            }
            catch (System.Exception ex)
            {
                _logger.LogError(ex, "Failed to load actions");
                AppendStatus($"Failed to load actions: {ex.Message}");
            }
        }
        public void ClearFilePath()
        {
            CurrentFilePath = null;
            OnPropertyChanged(nameof(CurrentFilePath));
            _logger.LogInformation("Cleared File Path");
        }
    }
}