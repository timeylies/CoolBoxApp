namespace CoolBoxApp.Services
{
    public interface IStartupTaskService
    {
        void Register(bool startMinimized, bool connectOnStartup, string? configPath);
        void Remove();
    }
}