# Beacon for Windows

[Download Beacon for Windows x64](https://github.com/HaydarZaid/Beacon/releases/latest/download/Beacon-Analytics.exe)

Get iPhone message alerts on your Windows PC. **No Bluetooth required** when you use iCloud Drive.

Mid-game or busy at work? Press **F2** and Beacon will remind you again in **5 minutes** by default, even if the banner has already disappeared. You can change the delay in the system tray.

Perfect for texting your girlfriend back before “just one more round” turns into “are you still alive?”

The standalone download includes nine setup videos. Exit any previous copy from the system tray before opening the new one.

## Start menu and sign-in

Save the EXE somewhere you plan to keep it and open it once. Beacon adds a shortcut for your Windows account. Press the Windows key and search for **Beacon**. If you move the EXE, exit Beacon from the tray and open it again from the new location to refresh the shortcut. Windows controls when search results update.

To launch silently at sign-in, open **Settings**, check **Start Beacon in the system tray when I sign in**, and save. This is optional. Opening the Start menu shortcut brings the running app back into view.

**Find it** under **Choose Beacon.txt** shows the watched file in Explorer. Beacon remembers your last selected folder.

## Connect your iPhone

- **Bluetooth** — Pair your nearby iPhone with Windows and allow notification sharing.
- **iCloud Drive** — No Bluetooth required. Follow Tutorials in Beacon to set up the Shortcuts automation. Choose the synced Beacon.txt in Beacon and keep the file downloaded on Windows.

Use **Test alert** to preview a banner. By default F1 dismisses the latest pending alert on the PC and F2 schedules a reminder. Change shortcuts, appearance, banner duration and privacy in Settings.

## Analytics

Use Daily or Weekly view for the current day or week and the previous 13 days or 11 weeks. Weeks begin Monday. Hover over a bar or heatmap cell for its count. The peak hour and heatmap use the selected range and the current PC time zone.

Median read time includes completed PC mark-read actions from the original banner or its reminder. Reminder reads count the fraction of mature reminder banners marked read within five minutes. A snooze is an action, but does not count as a read. Beacon cannot see replies or reads on your phone.

A miss means no PC action within five minutes. After 40 mature original alerts over at least three dates with five examples of each outcome, the app fits a regularized logistic regression using cyclic time-of-day features and a weekend flag. It compares mean squared probability error (Brier score) against the training miss rate on the newest 20 percent, then refits on all eligible alerts. This estimate can be unreliable, especially with few examples. Delays are ranked by (timely reads + 1) / (mature reminders + 2), breaking ties toward shorter delays. At least two delays must have three mature reminders each. Use the tray menu to try different delays. A suggestion takes effect only if you choose it.

The newest 4,000 events are kept under LocalAppData in BeaconMessages/metrics.bin, protected by Windows DPAPI for your current account. Records contain UTC time, delay, action code and elapsed seconds. There are no sender identifiers, message bodies or uploads. Test banners are excluded. Collection starts with new alerts. Pause stops collection. Clear data deletes the analytics separately from inbox history. Predictions and recommendations are computed locally from retained events. Timer gaps, closing the app, or pausing before responding can inflate the missed-alert estimate.

## Privacy and limitations

Beacon keeps up to 250 received previews encrypted for your Windows account by default. Clear history in the inbox or disable saving in Settings. The synced Beacon.txt separately contains the latest preview as plain text. Anyone with access to that file can read it. Rapid updates can overwrite earlier messages before sync. Beacon does not import older conversations.

The Windows executable is unsigned. The tutorial player temporarily writes embedded chapters to local storage during playback.

