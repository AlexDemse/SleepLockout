using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;

namespace SleepLockout
{
    public partial class MainWindow : Window
    {
        public static bool ForceQuit { get; set; } = false;

        public MainWindow()
        {
            InitializeComponent();
            LoadSettingsIntoUI();
        }

        public void LoadSettingsIntoUI()
        {
            var config = LockoutConfig.Load();
            BedtimeBox.Text = config.Bedtime.ToString(@"hh\:mm");
            DurationBox.Text = config.DurationHours.ToString();

            ChkMon.IsChecked = config.ActiveDays.Contains(DayOfWeek.Monday);
            ChkTue.IsChecked = config.ActiveDays.Contains(DayOfWeek.Tuesday);
            ChkWed.IsChecked = config.ActiveDays.Contains(DayOfWeek.Wednesday);
            ChkThu.IsChecked = config.ActiveDays.Contains(DayOfWeek.Thursday);
            ChkFri.IsChecked = config.ActiveDays.Contains(DayOfWeek.Friday);
            ChkSat.IsChecked = config.ActiveDays.Contains(DayOfWeek.Saturday);
            ChkSun.IsChecked = config.ActiveDays.Contains(DayOfWeek.Sunday);

            bool locked = config.AreSettingsLocked();
            BedtimeBox.IsEnabled = !locked;
            DurationBox.IsEnabled = !locked;
            DaysPanel.IsEnabled = !locked;
            SaveButton.IsEnabled = !locked;

            StatusBanner.Text = locked
                ? "Settings locked (within 30 mins of bedtime)."
                : "Settings unlocked — edits allowed.";
            StatusBanner.Foreground = locked
                ? System.Windows.Media.Brushes.OrangeRed
                : System.Windows.Media.Brushes.LightGreen;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            var config = LockoutConfig.Load();
            if (config.AreSettingsLocked())
            {
                System.Windows.MessageBox.Show("Settings are locked right now!", "Locked", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!TimeSpan.TryParse(BedtimeBox.Text, out TimeSpan parsedTime) || parsedTime.TotalHours >= 24)
            {
                System.Windows.MessageBox.Show("Enter a valid 24-hour time like 00:30 or 23:00.", "Invalid Time");
                return;
            }

            if (!double.TryParse(DurationBox.Text, out double parsedHours) || parsedHours <= 0 || parsedHours > 24)
            {
                System.Windows.MessageBox.Show("Enter a valid duration between 0.01 and 24 hours.", "Invalid Duration");
                return;
            }

            var days = new List<DayOfWeek>();
            if (ChkMon.IsChecked == true) days.Add(DayOfWeek.Monday);
            if (ChkTue.IsChecked == true) days.Add(DayOfWeek.Tuesday);
            if (ChkWed.IsChecked == true) days.Add(DayOfWeek.Wednesday);
            if (ChkThu.IsChecked == true) days.Add(DayOfWeek.Thursday);
            if (ChkFri.IsChecked == true) days.Add(DayOfWeek.Friday);
            if (ChkSat.IsChecked == true) days.Add(DayOfWeek.Saturday);
            if (ChkSun.IsChecked == true) days.Add(DayOfWeek.Sunday);

            config.Bedtime = parsedTime;
            config.DurationHours = parsedHours;
            config.ActiveDays = days;
            config.Save();

            System.Windows.MessageBox.Show("Schedule saved!", "SleepLockout", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void Window_Closing(object? sender, CancelEventArgs e)
        {
            if (ForceQuit) return;

            var config = LockoutConfig.Load();
            if (config.AreSettingsLocked())
            {
                e.Cancel = true;
                Hide();
                return;
            }

            var result = System.Windows.MessageBox.Show(
                "Minimize SleepLockout to the system tray?\n\n" +
                "• Yes — Minimize to system tray (keeps schedule active)\n" +
                "• No — Fully close SleepLockout\n" +
                "• Cancel — Stay on settings",
                "Close SleepLockout",
                MessageBoxButton.YesNoCancel,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                e.Cancel = true;
                Hide();
            }
            else if (result == MessageBoxResult.No)
            {
                ForceQuit = true;
                System.Windows.Application.Current.Shutdown();
            }
            else
            {
                e.Cancel = true;
            }
        }
    }
}