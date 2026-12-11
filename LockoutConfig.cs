using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace SleepLockout
{
    public class LockoutConfig
    {
        public TimeSpan Bedtime { get; set; } = new TimeSpan(0, 30, 0); // Default 00:30 (12:30 AM)
        public double DurationHours { get; set; } = 6.0;
        public int WarningMinutes { get; set; } = 5;
        public List<DayOfWeek> ActiveDays { get; set; } = new()
        {
            DayOfWeek.Sunday, DayOfWeek.Monday, DayOfWeek.Tuesday,
            DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday
        };

        private static readonly string ConfigDir = @"C:\ProgramData\SleepLockout";
        private static readonly string ConfigPath = Path.Combine(ConfigDir, "config.json");

        public static LockoutConfig Load()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    var json = File.ReadAllText(ConfigPath);
                    return JsonSerializer.Deserialize<LockoutConfig>(json) ?? new LockoutConfig();
                }
            }
            catch { }

            var defaultConfig = new LockoutConfig();
            defaultConfig.Save();
            return defaultConfig;
        }

        public void Save()
        {
            Directory.CreateDirectory(ConfigDir);
            var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(ConfigPath, json);
        }

        public bool IsCurrentlyLocked(out TimeSpan remaining)
        {
            DateTime now = DateTime.Now;

            // Check today's window AND yesterday's window (e.g., started at 23:00 yesterday, now 02:00 today)
            foreach (int dayOffset in new[] { 0, -1 })
            {
                DateTime candidateDate = now.Date.AddDays(dayOffset);
                if (!ActiveDays.Contains(candidateDate.DayOfWeek)) continue;

                DateTime start = candidateDate.Add(Bedtime);
                DateTime end = start.AddHours(DurationHours);

                if (now >= start && now < end)
                {
                    remaining = end - now;
                    return true;
                }
            }

            remaining = TimeSpan.Zero;
            return false;
        }

        public bool IsInWarningWindow(out TimeSpan timeUntilLock)
        {
            DateTime now = DateTime.Now;
            DateTime nextStart = now.Date.Add(Bedtime);
            if (nextStart <= now) nextStart = nextStart.AddDays(1);

            if (ActiveDays.Contains(nextStart.DayOfWeek))
            {
                TimeSpan diff = nextStart - now;
                if (diff <= TimeSpan.FromMinutes(WarningMinutes) && diff > TimeSpan.Zero)
                {
                    timeUntilLock = diff;
                    return true;
                }
            }

            timeUntilLock = TimeSpan.Zero;
            return false;
        }

        // Locks settings 30 minutes before bedtime so late-night you can't disable it
        public bool AreSettingsLocked()
        {
            if (IsCurrentlyLocked(out _)) return true;

            DateTime now = DateTime.Now;
            DateTime nextStart = now.Date.Add(Bedtime);
            if (nextStart <= now) nextStart = nextStart.AddDays(1);

            return ActiveDays.Contains(nextStart.DayOfWeek) && (nextStart - now) <= TimeSpan.FromMinutes(30);
        }
    }
}