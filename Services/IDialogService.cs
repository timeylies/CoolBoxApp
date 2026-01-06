namespace CoolBoxApp.Services
{
    public interface IDialogService
    {
        /// <summary>
        /// Show the Action edit dialog for the given index (-1 for new). Blocks until dialog closed.
        /// </summary>
        void ShowActionEdit(int index);

        /// <summary>
        /// Show the Button edit dialog. Implement if needed.
        /// </summary>
        void ShowButtonEdit();

        /// <summary>
        /// Show the settings dialog.
        /// </summary>
        void ShowSettings();

        /// <summary>
        /// Show an Open File dialog and return the selected file path or null if cancelled.
        /// </summary>
        string? ShowOpenFile(string title, string filter, string? initialDirectory = null);
    }
}