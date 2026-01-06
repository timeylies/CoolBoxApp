using CoolBoxApp.Models;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace CoolBoxApp.Services
{
    public interface IActionsStore
    {
        event PropertyChangedEventHandler? PropertyChanged;
        ObservableCollection<ActionItem> Entries { get; }
        ActionItem? SelectedAction { get; set; }
        string StatusText { get; set; }
        string ConnectButtonText { get; set; }
        void AppendStatus(string message);
        void UpdateConnectButtonText(string text);

        // Persistence API
        /// <summary>
        /// Full path to the currently loaded/saved file (null if using default path but not loaded/saved yet).
        /// </summary>
        string? CurrentFilePath { get; }

        /// <summary>
        /// Save entries to the provided filePath or to the default app file when null.
        /// </summary>
        void Save(string? filePath = null);

        /// <summary>
        /// Load entries from the provided filePath or from the default app file when null.
        /// </summary>
        void Load(string? filePath = null);

        /// <summary>
        /// Clears the stored filePath
        /// </summary>
        void ClearFilePath();
    }
}