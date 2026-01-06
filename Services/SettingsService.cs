using CoolBoxApp.Models;
using System.IO;
using System.Text.Json;

namespace CoolBoxApp.Services
{
    public class SettingsService : ISettingsService
    {
        private readonly string _filePath;

        public string SettingsFilePath => _filePath;

        public SettingsService()
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CoolBoxApp");
            Directory.CreateDirectory(folder);
            _filePath = Path.Combine(folder, "settings.json");
        }

        public async Task<Settings> LoadAsync()
        {
            try
            {
                if (!File.Exists(_filePath))
                    return new Settings();

                using var stream = File.OpenRead(_filePath);
                var s = await JsonSerializer.DeserializeAsync<Settings>(stream);
                return s ?? new Settings();
            }
            catch
            {
                return new Settings();
            }
        }

        public async Task SaveAsync(Settings settings)
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            using var stream = File.Create(_filePath);
            await JsonSerializer.SerializeAsync(stream, settings, options);
            await stream.FlushAsync();
        }
    }
}