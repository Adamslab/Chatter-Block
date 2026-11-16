# Chatter Block

An offline Windows app that filters accidental double presses from mechanical
keyboard chatter. Set a delay for each key, or let calibration find one for you.

**[Download Chatter Block](https://github.com/Adamslab/Chatter-Block/releases/latest)**

![Chatter Block](docs/images/keys.png)

## Setup

Requires Windows 10 or 11 and .NET Framework 4.7.2 or newer.

1. Download and extract the portable ZIP.
2. Run `Chatter Block.exe`, keeping its `.exe.config` file beside it.
3. Turn on **Block Chatter** and set a default delay, or add individual keys.

Higher delays catch more chatter but may block intentional fast repeats. Set a
key to 0 to leave it unfiltered. When updating, exit the old copy and keep `config.txt`.

## Using it

- **Calibration:** open the tab and tap any keys at your own pace. Clear chatter can assign a filter
  after five distinct taps and two repeat bursts per key. Click Done to stop.
  It resumes automatically when you return to the tab. Clean or uncertain samples
  leave your settings alone.
- **Manage keys:** add one input or all missing keys. Update key finds an entry
  when you press it. Double-click a delay to edit; Undo restores recent changes.
- **Move settings:** Import and Export transfer key delays, filtering options,
  and app rules through local files.
- **Background modes:** choose taskbar, tray, or silent operation. Restore the
  window with **Ctrl+Alt+F12** or by launching the app again. Exit stops it.

Calibration cannot always distinguish chatter from deliberate repeats, so try
normal typing afterward. [Configuration details](docs/CONFIGURATION.md)

## Privacy

No telemetry, update checks, or typed-text logs. Only settings are saved. Filtering
and calibration use temporary key timings in memory. Optional per-key statistics
start off each launch, ask before being enabled, and clear when tracking stops.
Their rounded totals can still reveal which keys had repeats.
[Privacy details](SECURITY.md)

## Build and contribute

Open `ChatterBlock.sln` in Visual Studio, or use PowerShell 7 on Windows:

```powershell
pwsh -NoProfile -File ./tools/Build.ps1
pwsh -NoProfile -File ./tools/Build.ps1 -Test
```

[Build guide](docs/BUILDING.md) · [Contributing](CONTRIBUTING.md)
· [Report a problem](https://github.com/Adamslab/Chatter-Block/issues)

## Credits and license

An [Adamslab.ca](https://adamslab.ca/) edition of
[Keyboard Chatter Blocker](https://github.com/FreneticLLC/KeyboardChatterBlocker)
by Alex "mcmonkey" Goodwin and Frenetic LLC. Original history and notices are retained.

The code and cat animations are MIT licensed. See [LICENSE.txt](LICENSE.txt) and
[asset notices](ASSET-NOTICES.md).
