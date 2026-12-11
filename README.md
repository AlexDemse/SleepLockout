# SleepLockout

A lightweight Windows desktop utility that enforces a scheduled bedtime by covering all monitors with a blackout screen and providing a one-click shutdown button.

## Features
- **Multi-Monitor Blackout:** Covers all connected displays at your scheduled bedtime.
- **Anti-Bypass Guard:** Blocks `Alt+F4` and `Win+D` while active, and locks schedule edits 30 minutes before bedtime.
- **5-Minute Pre-Bedtime Warning:** Sends a system tray notification 5 minutes before lockout begins.
- **System Tray Integration:** Runs quietly in the background with quick access to settings.

## Installation & Usage
1. Go to the **Releases** section on the right side of this repository and download `SleepLockout.exe`.
2. Place `SleepLockout.exe` in a permanent folder (e.g., `C:\SleepLockout\`).
3. Double-click `SleepLockout.exe` to open **Settings**, set your bedtime, duration (in hours), and active days, then click **Save Schedule**.
4. *(Optional)* To run automatically when Windows starts, press `Win + R`, type `shell:startup`, and place a shortcut to `SleepLockout.exe` inside that folder.