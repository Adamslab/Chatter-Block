# Chatter Block

A Windows app that filters mechanical keyboard chatter, with per-key delays and
automatic calibration. Requires Windows 10 or 11 and .NET Framework 4.7.2 or newer.

**[Download](https://github.com/Adamslab/Chatter-Block/releases/latest)**

![Chatter Block](docs/images/keys.png)

## Setup

1. Extract the portable ZIP.
2. Run `Chatter Block.exe` with its `.exe.config` file beside it.
3. Turn on **Block Chatter** and choose a default delay or configure individual keys.

Higher delays block more repeats; 0 disables filtering for a key. Before updating,
exit the old copy and keep `config.txt`.

## Using it

- **Calibration:** open the tab and tap any keys. Each key learns independently;
  clear chatter applies a filter automatically. Try normal typing afterward.
- **Keys:** add, find, or edit entries. Undo restores recent changes; Import and
  Export move settings between local files.
- **Background:** choose taskbar, tray, or silent mode. **Ctrl+Alt+F12** restores
  the window; **Exit** stops the app.

[Configuration guide](docs/CONFIGURATION.md)

## Privacy

Runs locally and works entirely offline. No telemetry, uploads, or saved keystroke
history. Only settings are saved locally; optional statistics stay in memory.
[Details](SECURITY.md)

## Development

Open `ChatterBlock.sln` in Visual Studio, or follow the [build guide](docs/BUILDING.md).
[Contribute](CONTRIBUTING.md) or [report a problem](https://github.com/Adamslab/Chatter-Block/issues).

## Credits and license

An [Adamslab.ca](https://adamslab.ca/) edition of
[Keyboard Chatter Blocker](https://github.com/FreneticLLC/KeyboardChatterBlocker)
by Alex "mcmonkey" Goodwin and Frenetic LLC.

MIT licensed. See [LICENSE.txt](LICENSE.txt) and [asset notices](ASSET-NOTICES.md).
