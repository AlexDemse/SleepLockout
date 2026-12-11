using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace SleepLockout
{
    public partial class App : System.Windows.Application
    {
        private static Mutex? _singleInstanceMutex;
        private Forms.NotifyIcon? _trayIcon;
        private MainWindow? _settingsWindow;
        private readonly List<OverlayWindow> _overlays = new();
        private DispatcherTimer? _masterTimer;
        private bool _warningShownTonight = false;

        protected override void OnStartup(StartupEventArgs e)
        {
            // Prevent multiple copies from running at once
            _singleInstanceMutex = new Mutex(true, "Global\\SleepLockoutSingleInstance", out bool isNew);
            if (!isNew)
            {
                Shutdown();
                return;
            }

            base.OnStartup(e);
            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            // Allow Windows shutdowns cleanly
            SessionEnding += (_, _) =>
            {
                OverlayWindow.AllowClose = true;
                SleepLockout.MainWindow.ForceQuit = true;
            };

            SetupSystemTray();

            // Show Settings window unless launched with --silent
            if (e.Args.Length == 0 || e.Args[0] != "--silent")
            {
                OpenSettings();
            }

            _masterTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _masterTimer.Tick += (_, _) => TickLogic();
            _masterTimer.Start();
            TickLogic();
        }

        private void SetupSystemTray()
        {
            _trayIcon = new Forms.NotifyIcon
            {
                Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!) ?? SystemIcons.Shield,
                Text = "SleepLockout Active",
                Visible = true
            };

            var menu = new Forms.ContextMenuStrip();
            menu.Items.Add("Open Settings", null, (_, _) => OpenSettings());
            menu.Items.Add("Quit SleepLockout", null, (_, _) => QuitApp());
            _trayIcon.ContextMenuStrip = menu;
            _trayIcon.DoubleClick += (_, _) => OpenSettings();
        }

        private void QuitApp()
        {
            var config = LockoutConfig.Load();
            if (config.AreSettingsLocked())
            {
                System.Windows.MessageBox.Show(
                    "SleepLockout cannot be closed within 30 minutes of bedtime.",
                    "Locked",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            SleepLockout.MainWindow.ForceQuit = true;
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }
            Shutdown();
        }

        private void OpenSettings()
        {
            if (_settingsWindow == null)
            {
                _settingsWindow = new MainWindow();
            }
            _settingsWindow.LoadSettingsIntoUI();
            _settingsWindow.Show();
            _settingsWindow.Activate();
        }

        private void TickLogic()
        {
            var config = LockoutConfig.Load();

            // 1. Check 5-minute warning
            if (config.IsInWarningWindow(out _))
            {
                if (!_warningShownTonight)
                {
                    _warningShownTonight = true;
                    _trayIcon?.ShowBalloonTip(10000, "Bedtime in 5 Minutes",
                        "Save your work! The blackout overlay will lock your screen soon.",
                        Forms.ToolTipIcon.Warning);
                }
            }
            else
            {
                _warningShownTonight = false;
            }

            // 2. Check Lockout Overlay
            bool shouldLock = config.IsCurrentlyLocked(out _);

            if (shouldLock && _overlays.Count == 0)
            {
                _settingsWindow?.Hide();
                OverlayWindow.AllowClose = false;

                foreach (var screen in Forms.Screen.AllScreens)
                {
                    var overlay = new OverlayWindow(screen.Primary)
                    {
                        WindowStartupLocation = WindowStartupLocation.Manual,
                        Left = screen.Bounds.Left,
                        Top = screen.Bounds.Top,
                        Width = screen.Bounds.Width,
                        Height = screen.Bounds.Height
                    };
                    overlay.Show();
                    _overlays.Add(overlay);
                }
            }
            else if (!shouldLock && _overlays.Count > 0)
            {
                _overlays.Clear();
            }
        }
    }
}