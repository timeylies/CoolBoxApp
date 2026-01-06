using CoolBoxApp.Services;
using CoolBoxApp.ViewModels;
using Microsoft.Extensions.Logging;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Application = System.Windows.Application;
using Icon = System.Drawing.Icon;
using Window = System.Windows.Window;

namespace CoolBoxApp
{
    public partial class MainWindow : Window
    {
        private readonly MainWindowViewModel _vm;
        private readonly ArduinoHandler _arduino;
        private readonly ILogger<MainWindow> _logger;
        private readonly NotifyIcon _notifyIcon;
        private readonly IActionsStore _store;

        public MainWindow(MainWindowViewModel vm, ArduinoHandler arduino, ILogger<MainWindow> logger, IActionsStore store)
        {
            _vm = vm;
            _arduino = arduino;
            _logger = logger;
            _store = store;

            InitializeComponent();

            DataContext = _vm;

            _notifyIcon = new NotifyIcon
            {
                Text = "Cool Box App",
                Visible = true
            };

            // Try to load an ICO included in the application; fallback to exe icon or default
            try
            {
                // If you have an embedded/Content icon at project root, the pack URI below will work.
                var resource = Application.GetResourceStream(new Uri("pack://application:,,,/CoolBoxApp.ico"));
                if (resource?.Stream != null)
                {
                    _notifyIcon.Icon = new Icon(resource.Stream);
                }
                else
                {
                    // Fallback to the executable's associated icon
                    _notifyIcon.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Process.GetCurrentProcess().MainModule!.FileName);
                }
            }
            catch
            {
                _notifyIcon.Icon = SystemIcons.Application;
            }

            // Context menu for tray icon
            var ctx = new ContextMenuStrip();
            ctx.Items.Add("Open", null, (s, e) => ShowFromTray());
            ctx.Items.Add("Exit", null, (s, e) => ExitFromTray());
            _notifyIcon.ContextMenuStrip = ctx;

            _notifyIcon.DoubleClick += (object? sender, EventArgs args) => ShowFromTray();

            this.Loaded += MainWindow_Loaded;

            // Update title initially and when the store's CurrentFilePath changes
            UpdateWindowTitle(_store.CurrentFilePath);
            _store.PropertyChanged += Store_PropertyChanged;
        }

        private void Store_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (string.IsNullOrEmpty(e?.PropertyName) || e.PropertyName == nameof(IActionsStore.CurrentFilePath))
            {
                Application.Current.Dispatcher.Invoke(() => UpdateWindowTitle(_store.CurrentFilePath));
            }
        }

        private void UpdateWindowTitle(string? path)
        {
            // Show filename only, or a friendly fallback when null/empty
            string fileName;
            if (string.IsNullOrEmpty(path))
            {
                fileName = "Untitled";
            }
            else
            {
                try
                {
                    fileName = Path.GetFileName(path) ?? "Untitled";
                }
                catch
                {
                    fileName = "Untitled";
                }
            }

            this.Title = $"Cool Box App - {fileName}";
        }

        private async void MainWindow_Loaded(object? sender, RoutedEventArgs e)
        {
            try
            {
                await _vm.InitializeAsync();
            }
            catch
            {
                // already logged by services
            }
        }

        protected override void OnStateChanged(EventArgs e)
        {
            if (WindowState == System.Windows.WindowState.Minimized)
                this.Hide();

            base.OnStateChanged(e);
        }

        // Exposed so UiLogger can append directly if needed
        public void log(string message)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                // Keep compatibility (UiLogger no longer depends on MainWindow, but keep helper)
                // Append to UI via bound ViewModel/store
            });
        }

        private void ListViewItem_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {

            _vm.EditCommand.Execute(null);
            return;
        }
        private void ListViewItemEdit_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem)
            {
                _vm.EditCommand.Execute(null);
                return;
            }
        }

        private void ListViewItemDelete_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem)
            {
                _vm.DeleteCommand.Execute(null);
                return;
            }
        }

        // Show window from tray
        private void ShowFromTray()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                Show();
                WindowState = WindowState.Normal;
                Activate();
            });
        }

        // Exit requested from tray menu
        private async void ExitFromTray()
        {
            await Application.Current.Dispatcher.Invoke(async () =>
            {
                try
                {
                    _notifyIcon.Visible = false;
                    _notifyIcon.Dispose();
                    await _vm.ShutdownAsync();
                    _arduino?.disconnect();
                }
                finally
                {
                    // Ensure application closes
                    Application.Current.Shutdown();
                }
            });
        }

        public void OnClosing(object sender, CancelEventArgs e)
        {
            e.Cancel = true;
            try
            {
                _notifyIcon.Dispose();
                _ = _vm.ShutdownAsync();
                _arduino?.disconnect();
            }
            finally
            {
                e.Cancel = false;
            }
        }
    }
}