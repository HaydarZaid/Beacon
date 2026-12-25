<p align="center">
  <img src="Beacon.png" width="104" alt="">
</p>

<h1 align="center">Beacon for Windows</h1>

<p align="center">
  See iPhone message previews on your PC. Press <kbd>F2</kbd> to get a reminder in five minutes.
</p>

<p align="center">
  <a href="https://github.com/HaydarZaid/Beacon/releases/latest/download/Beacon.exe"><img src="docs/images/download.svg" width="312" alt="Download Beacon.exe for Windows x64"></a>
</p>

<p align="center">
  <a href="https://github.com/HaydarZaid/Beacon/releases/latest">Release notes</a> &nbsp; · &nbsp;
  <a href="#get-started">Setup</a> &nbsp; · &nbsp;
  <a href="#privacy">Privacy</a> &nbsp; · &nbsp;
  <a href="BUILD.md">Build from source</a>
</p>

<p align="center">
  <img src="docs/images/reminder.gif" width="800" alt="Maya asks whether plans are still on for 8. Pressing F2 snoozes the alert and the same message reappears five minutes later.">
  <br><sub>Sample alert with the wait shortened. You can change the delay in the tray menu.</sub>
</p>

## Get started

1. **Open [Beacon.exe](https://github.com/HaydarZaid/Beacon/releases/latest/download/Beacon.exe)** on Windows x64. Save it somewhere permanent. The standalone file includes nine video tutorials and requires no extraction. It's unsigned, so Windows may show a warning. If you're updating, exit the old copy from the tray first.
2. **Choose a connection** using the table below. To try the banner before pairing, click **Test alert**.
3. **Have someone send a test message.** Check that it appears in the inbox, then press <kbd>F2</kbd> to try the reminder. Leave Beacon running in the tray.

| If your phone is… | Choose | How it works |
| --- | --- | --- |
| Near your PC | **Bluetooth** | Pair your iPhone in Windows, select it in Beacon, and allow notification sharing on your phone. Requires compatible Bluetooth LE hardware. No Shortcut needed. |
| Away from your PC | **iCloud Drive** | **No Bluetooth required.** Use **Tutorials** to create a Messages automation in Shortcuts. Install iCloud for Windows and select the synced `Beacon.txt` in Beacon. |

**Before choosing iCloud Drive**, know that the latest preview is stored as readable text on signed-in devices. Sync can take minutes. If several messages arrive quickly, a newer preview can overwrite one that hasn't synced yet.

### Follow along on your iPhone

The first time you choose **Use iCloud Drive**, Beacon opens the first lesson automatically. Reopen **Tutorials** anytime to follow nine videos with 110 numbered steps. A blue circle shows where to tap and moves with swipes and drags. Instructions appear below the recording so you can still see the controls.

Use **Back a step** or **Next step** to pause on an action while you try it. Press **Play** to continue, or use the five-second skips to review a transition.

[Preview the Find Contacts lesson](Lessons/05.mp4)

## When a message arrives

| Default control | What happens |
| --- | --- |
| <kbd>F1</kbd> | Dismiss the latest pending alert on this PC. Your iPhone's read status stays unchanged. |
| <kbd>F2</kbd> | Show the same alert again in five minutes. The shortcut still works after the banner disappears, while the alert is pending. |
| **Tray menu** | Change the reminder delay, reopen the latest alert or switch connections. |
| **Settings** | Change keybinds, banner duration (2–60 seconds), theme, preview visibility and startup behavior. |

Beacon displays alerts and reminders. You still reply from your phone. Handy when “one more round” turns into “are you still alive?”

## Inside Beacon

### Messages

Search up to 250 recent previews by sender or message. Double-click a row to read the preview. Beacon starts collecting new alerts when connected and doesn't import earlier conversations.

Switch **Dark mode** on or off in **Settings**. The inbox, tutorials, and notification banners follow your choice. **Clear glass** lets a hint of the desktop show through the main window. Turn it off for an opaque background.

| Dark mode | Light mode |
| --- | --- |
| [![Charcoal inbox with sample messages](docs/images/inbox.png)](docs/images/inbox.png) | [![Silver inbox with sample messages](docs/images/inbox-light.png)](docs/images/inbox-light.png) |

Switch between **Messages** and **Analytics** without losing your search. The sliding transitions follow your Windows animation setting.

### Analytics

See when messages arrive, how long it takes to dismiss alerts and how often you act on reminders. Hover over a day or hour for exact counts. Once enough examples accumulate, Beacon estimates missed-alert risk and suggests a reminder delay. Applying a suggestion is optional.

![Sample dashboard showing daily message counts, an hourly heatmap, median time to mark read and reminder outcomes](docs/images/analytics.png)

*All screenshots use fictional data.* [How the metrics and predictions work](docs/analytics.md)

## Privacy

| Data | Where it lives | Your controls |
| --- | --- | --- |
| Message history | Up to 250 previews, encrypted for your Windows account by default | Disable saving in **Settings** or use **Clear history** in Messages. |
| Analytics | Up to 4,000 timing and action records, encrypted locally. No sender names or message contents. | **Pause** or **Clear data** in Analytics. |
| iCloud preview | The latest sender and message in the synced `Beacon.txt` file | **Find it** opens the file location. Clearing Beacon's history leaves this file in place. |

Beacon keeps its local files in `%LOCALAPPDATA%\BeaconMessages`. The tutorial player writes temporary copies of embedded video chapters during playback.

## Common questions

<details>
<summary><strong>How do I open Beacon again or run it at sign-in?</strong></summary>

Open the EXE once to add a Start menu shortcut. Press the Windows key and search for Beacon. If you move the EXE, exit from the tray and open it again from the new location. Windows controls when search results update.

For silent startup, enable **Start Beacon in the system tray when I sign in** in Settings and save. Double-click the tray icon to reopen the window.

</details>

<details>
<summary><strong>Why did the test banner work but my message didn't appear?</strong></summary>

**Test alert** checks the PC banner only. For Bluetooth, check notification sharing and your iPhone's preview settings. For iCloud, check whether the sender or message matches your automation. A space in **Message Contains** can skip one-word messages.

Use **Find it** beneath **Choose Beacon.txt** to check the watched file. Keep it downloaded on Windows. It should contain the sender on the first line and the message below it. Beacon remembers the last selected folder.

</details>

<details>
<summary><strong>How can I verify the download or build it myself?</strong></summary>

Use the [release page](https://github.com/HaydarZaid/Beacon/releases/latest) to inspect the asset and its SHA-256 digest. To calculate your copy's digest in PowerShell, run `Get-FileHash .\Beacon.exe -Algorithm SHA256` in its folder. Compare the entire value for the same version.

The [build guide](BUILD.md) covers the .NET Framework compiler, SDK dependency and built-in tests.

</details>

## Feedback

[Report an issue](https://github.com/HaydarZaid/Beacon/issues/new) with your Windows and iOS versions, connection type, and what happened. Please remove names, numbers and message contents before sharing screenshots. Never attach your real `Beacon.txt`.
