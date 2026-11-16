# Chatter Block

Chatter Block is a small Windows app for mechanical keyboards that sometimes type
a key twice. It lets you set a delay for each key, so you can filter a troublesome
switch without slowing down the rest of the keyboard.

It runs offline on Windows 10 or 11 with .NET Framework 4.7.2 or newer.

![Chatter Block](docs/images/keys.png)

## Getting started

1. Extract the portable ZIP into a local folder you can write to.
2. Run `Chatter Block.exe`. Keep `Chatter Block.exe.config` in the same folder.
3. Turn on **Block Chatter** and choose a **Default window (ms)**.

A larger delay catches longer bursts of chatter, but it can also block intentional
fast repeats. Setting a key to 0 turns filtering off for that key.

## Adjusting individual keys

Use **Add input** and press the key you want to change. Mouse buttons and wheel
filtering are available in the dropdown. **Add all keys** adds missing keyboard
keys at the current default delay, leaving your existing values alone.

To find a key in a long list, click **Update key** and press it. Double-click its
delay, or press Enter, to edit. **Reset** or Delete removes the custom value and
returns that key to the default delay.

**Undo** restores up to 20 recent changes to key settings and the default delay.
**Clear all** asks before removing every custom key value; the default still applies.

**Import** and **Export** let you move key timings, filtering preferences, and app
rules between local text files. Import checks the file before asking to replace
your settings. Startup options, background mode, hotkeys, and permission to track
statistics stay on the current computer.

## Calibrating keys

Click **Calibrate** and tap any keys repeatedly at your own pace. You can switch
between keys whenever you like. There is no beat to follow or time limit.

Once a key has five distinct taps and two separate bursts of rapid repeats,
Chatter Block can assign a filter automatically. It keeps listening afterward, so
you can continue with the same key or try another. Clean or uncertain results leave
existing filters alone. A filter learned during the session can increase as more
chatter is found, but it will not be lowered during that session.

The table shows recent presses, taps, likely chatter, average gaps, and learned
delays for each key. Held-key repeats and software-generated input do not count.
While calibration is open, keyboard input goes to calibration rather than other
controls. Click **Done** to stop and keep the filters, or leave the page or app to
stop capture. Use **Undo** on Keys to restore earlier filter values.

Calibration keeps at most 128 recent samples per key in memory. It discards samples
as filters are learned and clears the rest when capture stops. It cannot always
tell chatter from an intentional double-tap, so try normal typing afterward.

## Chatter statistics

**Track chatter statistics** starts off each time you launch the app and asks for
confirmation when enabled. The Chatter tab shows each key's blocked repeats, rate
per minute, and approximate shortest, longest, and average gaps. Select a row to
inspect that key's graph with the mouse or arrow keys.

Timings are rounded to 10 ms, and the display updates every five seconds. The app
does not keep the order or timestamps of events, typed text, counts of accepted
keypresses, or the names of apps you use. Statistics stay in memory and are cleared
when you stop tracking. They are never saved or exported. The key names and totals
can still reveal which keys had repeats; these summaries are not anonymous.

## Running in the background

Settings offers **Taskbar**, **System tray**, and **Silent** modes. Closing the
window or clicking **Send to Background** uses your chosen mode. **Exit** stops the
app. Enable **Start minimized / hidden** to use that mode at startup.

Bring the window back with **Ctrl+Alt+F12**, the tray menu, or by launching the app
again. Silent mode is available only when the recovery shortcut can be registered.
App rules can pause filtering for selected programs or fullscreen apps. The tray
menu also has pause and resume.

## Updating

Exit the old copy before starting the new one and keep your `config.txt`. Launching
a second copy brings the existing one forward rather than replacing it. If you are
upgrading from the old executable name and use **Start with Windows**, turn that
option off and on once to update its path.

## Privacy

Chatter Block does not connect to the internet, send telemetry, check for updates,
read the clipboard, or save typed text. Only settings are saved. Filtering and
calibration need temporary key timings in memory; optional statistics keep the
summaries described above. See [security and privacy](SECURITY.md) for details.

## Building and working on the source

The app is written in C# with Windows Forms. To build, test, and package it:

```powershell
pwsh -NoProfile -File ./tools/Build.ps1
pwsh -NoProfile -File ./tools/Build.ps1 -Test
pwsh -NoProfile -File ./tools/New-Release.ps1
```

The scripts use PowerShell 7's compiler and installed .NET Framework files, without
downloading packages. Visual Studio users can open `ChatterBlock.sln`.

Release files go into `dist/v1.27.3`. They include portable and source ZIPs, SHA-256
and MD5 checksums, build details, and a report comparing a source rebuild with the
released EXE. Prefer SHA-256 when checking a download.

- [Build instructions](docs/BUILDING.md)
- [Source on GitHub](https://github.com/Adamslab/Chatter-Block)
- [Forking and local development](docs/FORKING.md)
- [Checking a release](docs/VERIFYING.md)
- [Configuration reference](docs/CONFIGURATION.md)
- [How the code is organized](docs/ARCHITECTURE.md)
- [Release notes](docs/RELEASE_NOTES.md) and [changelog](CHANGELOG.md)
- [Contributing](CONTRIBUTING.md)

## Credits and license

This is the Adamslab.ca edition of [Keyboard Chatter Blocker](https://github.com/FreneticLLC/KeyboardChatterBlocker),
originally written by Alex "mcmonkey" Goodwin and Frenetic LLC. It adds the retro
interface, calibration, key-management tools, optional statistics, and animated cats.
The original authors' notices are preserved; this edition is not an upstream release.

The software and supplied cat animations are MIT licensed. Keep [LICENSE.txt](LICENSE.txt)
and [ASSET-NOTICES.md](ASSET-NOTICES.md) when redistributing them. [About](ABOUT.md)
and the [license review](docs/LICENSE_REVIEW.md) contain more detail.
