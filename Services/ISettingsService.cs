using CoolBoxApp.Models;

namespace CoolBoxApp.Services
{
    public interface ISettingsService
    {
        Task<Settings> LoadAsync();
        Task SaveAsync(Settings settings);
        string SettingsFilePath { get; }
    }
}