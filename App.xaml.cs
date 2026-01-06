using CoolBoxApp.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using System.IO;
using System.Windows;
using Application = System.Windows.Application;

namespace CoolBoxApp
{
    public partial class App : Application
    {
        private IHost? _host;

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Subscribe to the system event when the application starts
            SystemEvents.SessionEnding += SystemEvents_SessionEnding;

            _host = Host.CreateDefaultBuilder()
                .ConfigureLogging((context, logging) =>
                {
                    logging.ClearProviders();
                    logging.AddConsole();
                    logging.SetMinimumLevel(LogLevel.Debug);
                })
                .ConfigureServices((context, services) =>
                {
                    // Infrastructure services
                    services.AddSingleton<IUiLogger, UiLogger>();
                    services.AddSingleton<IDialogService, DialogService>();

                    // Actions store (shared state)
                    services.AddSingleton<IActionsStore, ActionsStore>();

                    // Domain services / handlers
                    services.AddSingleton<VoicemeeterHandler>();
                    services.AddSingleton<ArduinoHandler>();

                    // Settings service and VM
                    services.AddSingleton<ISettingsService, SettingsService>();
                    services.AddTransient<ViewModels.SettingsViewModel>();

                    //Startup Task Service
                    services.AddSingleton<IStartupTaskService, StartupTaskService>();

                    // ViewModels
                    services.AddSingleton<ViewModels.MainWindowViewModel>();
                    services.AddTransient<ViewModels.ActionEditViewModel>();

                    // UI
                    services.AddSingleton<MainWindow>();
                })
                .Build();

            await _host.StartAsync();

            // --- parse command line arguments ---
            bool startMinimizedArg = false;
            bool connectOnStartupArg = false;
            string? configArg = null;

            try
            {
                // iterate with index to support "--config value" and "--config=path"
                var args = e.Args ?? Array.Empty<string>();
                for (int i = 0; i < args.Length; i++)
                {
                    var a = args[i]?.Trim();
                    if (string.IsNullOrEmpty(a)) continue;

                    if (a.Equals("--start-minimized", StringComparison.OrdinalIgnoreCase) ||
                        a.Equals("-min", StringComparison.OrdinalIgnoreCase))
                    {
                        startMinimizedArg = true;
                        continue;
                    }

                    if (a.Equals("--connect-on-startup", StringComparison.OrdinalIgnoreCase))
                    {
                        connectOnStartupArg = true;
                        continue;
                    }

                    if (a.StartsWith("--config=", StringComparison.OrdinalIgnoreCase))
                    {
                        configArg = a.Substring(a.IndexOf('=') + 1).Trim('\"');
                        continue;
                    }

                    if (a.Equals("--config", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    {
                        configArg = args[++i].Trim('\"');
                        continue;
                    }

                    // If the arg is a path to an existing file, treat it as the config path
                    if (File.Exists(a))
                    {
                        configArg = a;
                        continue;
                    }
                }
            }
            catch (Exception ex)
            {
                var logger = _host.Services.GetService<ILogger<App>>();
                logger?.LogWarning(ex, "Failed to parse command line arguments.");
            }

            // If a config path was supplied via args or settings, try to load it
            if (!string.IsNullOrWhiteSpace(configArg))
            {
                try
                {
                    var store = _host.Services.GetService<IActionsStore>();
                    if (store != null)
                    {
                        store.Load(configArg);
                    }
                }
                catch (Exception ex)
                {
                    var logger = _host.Services.GetService<ILogger<App>>();
                    logger?.LogWarning(ex, "Failed to load startup config '{Path}'", configArg);
                }
            }

            // Show main window and apply start-minimized arg (setting WindowState after Show triggers the existing minimize/Hide handling)
            try
            {
                var mainWindow = _host.Services.GetRequiredService<MainWindow>();
                if (startMinimizedArg)
                {
                    mainWindow.WindowState = WindowState.Minimized;
                    mainWindow.Hide();
                    _ = _host.Services.GetService<VoicemeeterHandler>()?.InitializeAsync();
                }
                else
                {
                    mainWindow.Show();
                }

                var mainWindowViewModel = _host.Services.GetService<ViewModels.MainWindowViewModel>();
                if (mainWindowViewModel != null && connectOnStartupArg)
                {
                    mainWindowViewModel.OnConnect();
                }
            }
            catch (Exception ex)
            {
                var logger = _host.Services.GetService<ILogger<App>>();
                logger?.LogError(ex, "Failed to create or show MainWindow.");
            }
        }

        private void SystemEvents_SessionEnding(object sender, SessionEndingEventArgs e)
        {
            try
            {
                if (_host != null)
                {
                    var store = _host.Services.GetService<IActionsStore>();
                    store?.Save(); // save to CurrentFilePath or default path
                    var vm = _host.Services.GetService<VoicemeeterHandler>();
                    var arduino = _host.Services.GetService<ArduinoHandler>();
                    if (vm != null)
                        _ = vm.ShutdownAsync();
                    if (arduino != null)
                        arduino.disconnect();
                }
            }
            catch
            { //do nothing, windows prolly shut down already
            }
        }

        protected override async void OnExit(ExitEventArgs e)
        {
            if (_host != null)
            {
                await _host.StopAsync();
                _host.Dispose();
            }
            SystemEvents.SessionEnding -= SystemEvents_SessionEnding;
            base.OnExit(e);
        }

        public IServiceProvider Services => _host!.Services;
    }
}