using IWshRuntimeLibrary;
using System.Diagnostics;
using System.IO;
using Application = System.Windows.Forms.Application;
using File = System.IO.File;

namespace CoolBoxApp.Services
{
    public class StartupTaskService : IStartupTaskService
    {
        private string ShortcutName = "CoolBoxApp.lnk";

        public void Register(bool startMinimized, bool connectOnStartup, string? configPath)
        {
            try
            {
                var exePath = GetExePath();
                var args = BuildArgs(startMinimized, connectOnStartup, configPath);
                CreateStartupShortcut(exePath, args);
            }
            catch (Exception ex)
            {
                //MessageBox.Show($"Error: {ex.Message}");
            }
        }

        public void Remove()
        {
            DeleteStartupShortcut();
        }

        private static string GetExePath()
        {
            var path = Environment.ProcessPath;
            if (string.IsNullOrEmpty(path))
            {
                // fallback to current process module
                path = Process.GetCurrentProcess().MainModule?.FileName ?? string.Empty;
            }

            return path;
        }

        private static string BuildArgs(bool startMinimized, bool connectOnStartup, string? configPath)
        {
            var parts = "";
            if (startMinimized)
            {
                parts += "--start-minimized";
            }
            if (connectOnStartup)
            {
                if (parts.Length > 0) parts += " ";
                parts += "--connect-on-startup";
            }

            if (!string.IsNullOrWhiteSpace(configPath))
            {
                if (parts.Length > 0) parts += " ";
                // quote config path
                parts += $"--config=\"{configPath.Trim('\"')}\"";
            }

            return parts;
        }
        private void CreateStartupShortcut(string path, string arguments)
        {
            // Get the path to the current user's Startup folder
            string startupFolderPath = Environment.GetFolderPath(Environment.SpecialFolder.Startup);

            // Define the path for the new shortcut file
            // Use Application.ProductName or a specific name for the shortcut file
            ShortcutName = $"{Application.ProductName}.lnk";
            string shortcutLocation = Path.Combine(startupFolderPath, ShortcutName);

            // Check if the shortcut already exists to avoid recreation every time
            if (!File.Exists(shortcutLocation))
            {
                //MessageBox.Show($"Shortcut not found at: {shortcutLocation}");
            }

            // Create a new WshShell object
            WshShell shell = new WshShell();

            // Create the shortcut object
            IWshShortcut shortcut = (IWshShortcut)shell.CreateShortcut(shortcutLocation);

            // Set the shortcut properties
            shortcut.TargetPath = path;            // The path to application's executable
            shortcut.Arguments = arguments;        // Arguments for programmatic handling

            // Save the shortcut
            shortcut.Save();

            //MessageBox.Show("Shortcut created in Startup folder successfully!");
        }

        private void DeleteStartupShortcut()
        {
            // The name of the shortcut file to delete (e.g., "MyApplication.lnk")
            string shortcutName = ShortcutName;

            try
            {
                // Get the path to the current user's Startup folder
                string startupFolderPath = Environment.GetFolderPath(Environment.SpecialFolder.Startup);

                // Combine the folder path and the shortcut name to get the full path
                string shortcutPath = Path.Combine(startupFolderPath, shortcutName);

                // Check if the file exists before attempting to delete
                if (File.Exists(shortcutPath))
                {
                    File.Delete(shortcutPath); // Delete the shortcut file
                    //MessageBox.Show($"Successfully deleted shortcut: {shortcutPath}", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    //MessageBox.Show($"Shortcut not found at: {shortcutPath}", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                //MessageBox.Show($"Permission denied. Could not delete the shortcut. You might need administrator privileges. Details: {ex.Message}", "Permission Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                //MessageBox.Show($"An error occurred: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

    }
}