using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;

namespace SleepLockout
{
    public partial class OverlayWindow : Window
    {
        private readonly DispatcherTimer _guardTimer;
        public static bool AllowClose { get; set; } = false;

        public OverlayWindow(bool isPrimaryMonitor)
        {
            InitializeComponent();
            CenterPanel.Visibility = isPrimaryMonitor ? Visibility.Visible : Visibility.Collapsed;

            _guardTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
            _guardTimer.Tick += GuardTimer_Tick;
            _guardTimer.Start();
        }

        private void GuardTimer_Tick(object? sender, EventArgs e)
        {
            var config = LockoutConfig.Load();
            if (!config.IsCurrentlyLocked(out TimeSpan remaining))
            {
                _guardTimer.Stop();
                AllowClose = true;
                Close();
                return;
            }

            CountdownText.Text = remaining.ToString(@"hh\:mm\:ss");

            // Keep stealing focus so Win+D or Alt+Tab cannot hide the overlay
            if (!IsActive) Activate();
            Topmost = false;
            Topmost = true;
        }

        private void Window_Closing(object? sender, CancelEventArgs e)
        {
            if (!AllowClose)
            {
                e.Cancel = true; // Blocks Alt+F4
            }
        }

        private void ShutdownButton_Click(object sender, RoutedEventArgs e)
        {
            AllowClose = true;
            Process.Start(new ProcessStartInfo("shutdown", "/s /f /t 3")
            {
                CreateNoWindow = true,
                UseShellExecute = false
            });
        }
    }
}