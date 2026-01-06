using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace CoolBoxApp.Behaviors
{
    public static class ScrollViewerAutoScroll
    {
        public static readonly DependencyProperty AutoScrollContentProperty =
            DependencyProperty.RegisterAttached(
                "AutoScrollContent",
                typeof(string),
                typeof(ScrollViewerAutoScroll),
                new PropertyMetadata(null, OnAutoScrollContentChanged));

        public static void SetAutoScrollContent(DependencyObject element, string? value)
            => element.SetValue(AutoScrollContentProperty, value);

        public static string? GetAutoScrollContent(DependencyObject element)
            => (string?)element.GetValue(AutoScrollContentProperty);

        private static void OnAutoScrollContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not ScrollViewer sv) return;

            // Ensure scrolling happens on the UI thread and after layout update
            if (!sv.CheckAccess())
            {
                sv.Dispatcher.BeginInvoke((Action)(() => sv.ScrollToBottom()), DispatcherPriority.Background);
            }
            else
            {
                sv.Dispatcher.BeginInvoke((Action)(() => sv.ScrollToBottom()), DispatcherPriority.Background);
            }
        }
    }
}