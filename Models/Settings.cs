namespace CoolBoxApp.Models
{
    public class Settings
    {
        public bool StartAtLogin { get; set; } = false;
        public bool ConnectOnStartup { get; set; } = false;
        public bool StartMinimized { get; set; } = false;
        public bool StartupConfigEnabled { get; set; } = false;
        public string? StartupConfigPath { get; set; } = string.Empty;
        public bool VuMeterEnabled { get; set; } = true;
    }
}