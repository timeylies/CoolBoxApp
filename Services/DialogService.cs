using CoolBoxApp.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Application = System.Windows.Application;

namespace CoolBoxApp.Services
{
    public class DialogService : IDialogService
    {
        public void ShowActionEdit(int index)
        {
            var app = Application.Current as App;
            if (app == null) return;

            var vm = app.Services.GetRequiredService<ActionEditViewModel>();
            vm.Initialize(index);

            var w = new ActionEditWindow();
            w.Owner = Application.Current?.MainWindow;
            w.DataContext = vm;

            void OnRequestClose(object? s, bool saved)
            {
                vm.RequestClose -= OnRequestClose;
                try
                {
                    if (saved)
                    {
                        var arduino = app.Services.GetService<ArduinoHandler>();
                        arduino?.update();
                    }
                }
                catch { }

                try { w.Close(); } catch { }
            }

            vm.RequestClose += OnRequestClose;

            w.ShowDialog();
        }

        public void ShowButtonEdit()
        {
            var w = new ButtonEditWindow();
            w.Owner = System.Windows.Application.Current?.MainWindow;
            w.ShowDialog();
        }

        public void ShowSettings()
        {
            var app = Application.Current as App;
            if (app == null) return;

            SettingsViewModel vm;
            try
            {
                vm = app.Services.GetRequiredService<SettingsViewModel>();
            }
            catch
            {
                var svc = app.Services.GetService<ISettingsService>() ?? new SettingsService();
                vm = new SettingsViewModel(svc, app.Services.GetService<IDialogService>());
            }

            var w = new SettingsWindow();
            w.Owner = Application.Current?.MainWindow;
            w.DataContext = vm;

            void OnRequestClose(object? s, bool saved)
            {
                vm.RequestClose -= OnRequestClose;
                try
                {
                    var arduino = app.Services.GetService<ArduinoHandler>();
                    if (saved) arduino?.update();
                }
                catch { }

                try { w.Close(); } catch { }
            }

            vm.RequestClose += OnRequestClose;

            _ = vm.InitializeAsync();

            w.ShowDialog();
        }

        public string? ShowOpenFile(string title, string filter, string? initialDirectory = null)
        {
            using var dlg = new OpenFileDialog
            {
                Title = title,
                Filter = filter,
                InitialDirectory = string.IsNullOrEmpty(initialDirectory) ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) : initialDirectory,
                AddExtension = true,
                CheckFileExists = true
            };

            return dlg.ShowDialog() == DialogResult.OK ? dlg.FileName : null;
        }
    }
}