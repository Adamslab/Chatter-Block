Chatter Block
=============

A small, offline Windows app for blocking mechanical keyboard chatter, with custom
filters for individual keys and automatic calibration.

This is the [Adamslab.ca](https://adamslab.ca/) edition of
[Keyboard Chatter Blocker](https://github.com/FreneticLLC/KeyboardChatterBlocker).
It keeps the original project's history and MIT license, with a new interface,
continuous calibration, and optional per-key statistics.

**[Download the latest release](https://github.com/Adamslab/Chatter-Block/releases/latest)**
· [Setup](#setup) · [Source](https://github.com/Adamslab/Chatter-Block)
· [Report a problem](https://github.com/Adamslab/Chatter-Block/issues)

---

1. [Why this exists](#the-problem)
2. [What Chatter Block does](#this-projects-solution)
3. [Screenshots](#screenshots)
4. [Requirements](#requirements)
5. [Setup](#setup)
6. [Perfecting your settings](#perfecting-your-settings)
7. [General notes](#general-notes)
8. [Config file notes](#config-file-notes)
9. [Other features](#other-features)
10. [Build and development](#build-and-development)
11. [License and credits](#license-and-credits)

## The Problem

Mechanical keyboards can develop chatter: a single press produces two or more
keypresses. A switch might repeat after a few milliseconds, or only occasionally
repeat after a longer delay. Using one large delay for every key can stop the
chatter but also get in the way of normal fast typing.

## This Project's Solution

Chatter Block lets you filter each key separately. Keep a small default delay,
give a troublesome key more time, or set the default to 0 and filter only the keys
that need it. The first press passes immediately; rapid repeats inside the chosen
window are blocked. A key set to 0 is left unfiltered.

The **Calibrate** page can learn a filter while you tap. Switch between keys at
any pace: each key is measured independently, and clear chatter results are
applied automatically. There is no metronome or fixed trial duration.

## Screenshots

### Key settings

![Chatter Block key settings](docs/images/keys.png)

### Continuous calibration

![Calibration with separate results for each key](docs/images/calibration.png)

[View the optional per-key statistics screen](docs/images/chatter.png).
The small cat sleeps when Block Chatter is off and swats a fly when it is on.

## Requirements

- Windows 10 or 11.
- .NET Framework 4.7.2 or newer.
- A local folder you can write to for the portable app and settings.

The app uses C# and Windows Forms. You do not need a compiler, account, or internet
connection to run the portable build.

## Setup

1. Open the [latest release](https://github.com/Adamslab/Chatter-Block/releases/latest)
   and download `ChatterBlock-1.27.4-windows-portable.zip`.
2. Extract the whole ZIP to a local folder. Keep `Chatter Block.exe.config` beside
   `Chatter Block.exe` and run the EXE from the extracted folder.
3. Turn on **Block Chatter** and set **Default window (ms)**, or configure individual
   keys as described below.
4. Choose your background mode in **Settings**. If wanted, enable **Start with
   Windows** and **Start minimized / hidden**.

To update, use **Exit** to stop the old copy and keep your `config.txt`. Starting a
second copy brings the existing one forward rather than replacing it. If you are
upgrading from the old executable name, turn Start with Windows off and on once
to update its path.

The source ZIP is for building or editing the app. This edition is distributed as
a portable ZIP; the original project's installer and package-manager instructions
do not apply to this release.

## Perfecting Your Settings

For a keyboard with just one or two troublesome keys, set the default delay to 0
and add filters only where needed. Use the smallest delay that stops the unwanted
repeats without blocking deliberate fast presses.

### Adjust a key yourself

1. Click **Add input** and press the key you want to configure.
2. Double-click its delay, or select it and press Enter, to change the value.
3. Try normal typing and adjust as needed. A higher value catches longer bursts
   but can block intentional repeats. A value of 0 disables that key's filter.

**Add all keys** fills missing keyboard entries with the current default and keeps
your existing values. **Update key** finds a configured key in a long list when
you press it. **Reset** or Delete removes its custom value so the default applies.
**Undo** restores up to 20 recent key/default-delay changes. **Clear all** asks
before removing every custom key value; the default still applies afterward.

### Let calibration help

Click **Calibrate** and repeatedly tap any keys at your own pace. Move between
keys whenever you like. After a key has five distinct taps and two separate bursts
of rapid repeats, a clear result can assign a filter automatically. Calibration
keeps listening after applying it, with no pause or key selection needed.

Clean or uncertain samples leave current settings alone. A learned filter can
increase as more chatter is found in that session, but will not be lowered.
Held-key repeats and software-generated input do not count. The table shows recent
presses, taps, likely chatter, average gaps, and learned delays for each key.

Keyboard input goes to calibration while it is open. **Done**, leaving the page,
switching apps, hiding, or minimizing stops capture and clears samples. Applied
filters stay in settings; use Undo on Keys to restore earlier values. At most 128
recent samples per key are kept in memory, and samples used to learn a filter are
discarded immediately. Timing cannot always distinguish chatter from an intentional
double-tap, so test normal typing afterward.

## General Notes

- **Taskbar**, **System tray**, and **Silent** background modes are available.
  Closing the window or choosing **Send to Background** uses that mode; **Exit**
  stops the app. Restore the window with **Ctrl+Alt+F12**, the tray menu, or another
  launch. Silent mode needs the recovery shortcut to be available.
- App rules can pause filtering for selected programs or fullscreen apps. The
  tray menu also has pause and resume.
- Mouse buttons and wheel direction changes are available in the Add input
  dropdown. They are off unless configured, and Add all keys does not enable them.
  Large mouse delays can interfere with intentional double-clicks.
- Keys must arrive as ordinary Windows keyboard input to be recognized. Protected
  Windows input screens, such as sign-in, are outside the app's scope.
- Chatter Block runs as a normal desktop app and requests no administrator access.
  It is not an enforced sandbox.

## Config File Notes

Settings normally live in `config.txt` beside the EXE. Under Program Files, the
folder is `%LOCALAPPDATA%/KeyboardChatterBlocker`. The old folder name is kept for
compatibility. Settings use `name: value` lines, for example:

```text
is_enabled: true
global_chatter: 0
key.H: 80
background_mode: Tray
```

Exit the app before editing settings by hand. The `.bak` file holds the preceding
settings. See the [configuration reference](docs/CONFIGURATION.md) for all options,
including hotkeys and app rules.

**Import** and **Export** on Keys transfer timings, filtering options, and app
rules through local text files. Import validates the file and asks before replacing
settings. Startup options, background mode, custom hotkeys, and permission to track
statistics stay on the current computer.

## Other Features

### Optional chatter statistics

**Track chatter statistics** starts off every launch and asks before being enabled.
The Chatter tab shows each key's blocked repeats, session rate per minute, and
approximate shortest, longest, and average gaps. Select a row for its histogram;
use the mouse or arrow keys to inspect the bars.

Timings are rounded to 10 ms before they are added. The table is alphabetical and
refreshes every five seconds. Statistics stay in memory and are cleared when
tracking stops; they are never saved or exported. They contain no typed text, event
order or timestamps, counts of accepted keypresses, or app/window names. Per-key
totals still reveal which keys had repeats and are not anonymous.

### Offline operation

The app does not send telemetry, check for updates, connect to the internet, or
monitor the clipboard. Only settings are saved. Filtering and calibration use
temporary key timings in memory. Old logging options cannot enable disk recording.
See [security and privacy](SECURITY.md) for the full behavior and limits.

## Build and Development

Clone [this repository](https://github.com/Adamslab/Chatter-Block) and open
`ChatterBlock.sln`, or use PowerShell 7 on Windows:

```powershell
pwsh -NoProfile -File ./tools/Build.ps1
pwsh -NoProfile -File ./tools/Build.ps1 -Test
pwsh -NoProfile -File ./tools/New-Release.ps1
```

The scripts use PowerShell's compiler and installed .NET Framework files without
downloading packages. A release includes the portable and source ZIPs, SHA-256 and
MD5 checksums, build details, and an exact source-rebuild comparison. Prefer SHA-256
when checking downloads. The EXE is unsigned.

- [Build guide](docs/BUILDING.md)
- [Forking and local development](docs/FORKING.md)
- [Checking a release](docs/VERIFYING.md)
- [Source layout](docs/ARCHITECTURE.md)
- [Release notes](docs/RELEASE_NOTES.md) and [changelog](CHANGELOG.md)
- [Contributing](CONTRIBUTING.md)

## License and Credits

This edition is maintained by [Adamslab.ca](https://adamslab.ca/) and is based on
[Keyboard Chatter Blocker](https://github.com/FreneticLLC/KeyboardChatterBlocker)
by Alex "mcmonkey" Goodwin and Frenetic LLC. The original Git history and copyright
notices are preserved. This is a separate edition, not an upstream release or endorsement.

The software and supplied cat animations are MIT licensed. Keep the full
[LICENSE.txt](LICENSE.txt) and [ASSET-NOTICES.md](ASSET-NOTICES.md) when redistributing
them. [About](ABOUT.md) and the [license review](docs/LICENSE_REVIEW.md) provide
additional attribution and the exact upstream commit used for the review.

### Full license

The MIT License (MIT)

Copyright (c) 2019-2024 Alex "mcmonkey" Goodwin
Copyright (c) 2024-2026 Frenetic LLC

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
