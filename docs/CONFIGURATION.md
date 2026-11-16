# Configuration

Settings normally live in `config.txt` beside the EXE. Under Program Files, the
file is stored in `%LOCALAPPDATA%/KeyboardChatterBlocker` instead. Settings must
stay on a local drive. The app saves through a temporary `.tmp` file and keeps
the previous settings in `.bak`. It does not write a typing history or activity log.

Each line uses `name: value`. Blank lines and lines starting with `#` are ignored.
Delays are nonnegative whole numbers in milliseconds. A key value of 0 turns its
filter off; Reset removes that value so the default applies again.

| Setting | Meaning / default |
| --- | --- |
| `is_enabled` | Block Chatter enabled; default `false` |
| `global_chatter` | Default blocking window; default `100` ms |
| `key.H`, `key.Space`, etc. | Custom keyboard delay |
| `key.mouse_left`, `key.mouse_right`, `key.mouse_middle` | Custom mouse delay; off unless added |
| `key.mouse_forward`, `key.mouse_backward` | Custom side-button delay; off unless added |
| `key.wheel_change` | Wheel direction-change delay; off unless added |
| `background_mode` | `Taskbar`, `Tray` (default), or `Silent` |
| `hide_in_system_tray` | Start minimized/hidden; default `false` |
| `minimum_chatter_time` | Exempt gaps below this minimum; default `0` |
| `measure_from` | `Press` (default) or `Release` |
| `other_key_resets_timeout` | Another key resets repeat timing; default `false` |
| `auto_disable_programs` | Executable names without `.exe`, separated by `/` |
| `auto_disable_on_fullscreen` | Pause in the fullscreen state reported by Windows; default `false` |
| `disable_only_on_focus` | Apply named app rules only to the focused process; default `false` |
| `exclude_injected` | Ignore software-generated keyboard input; default `false` |

Increasing a mouse button window can interfere with intentional double-clicks.
Wheel filtering and mouse input remain opt-in; **Add all keys** does not enable them.

## Hotkeys

`hotkey_toggle`, `hotkey_enable`, `hotkey_disable`, `hotkey_tempenable`,
`hotkey_tempdisable`, and `hotkey_showform` accept one keyboard key plus optional
`control`, `alt`, `shift`, and `win`, separated by `+`. Example:

```text
hotkey_toggle: win + shift + pause
```

Modifier-only combinations and multiple ordinary keys are rejected. Windows or
other applications may already reserve a valid combination. `Ctrl+Alt+F12` is the
built-in window recovery shortcut; silent mode is unavailable if it cannot register.

`hotkey_tempblock` is different: it blocks input while its exact key names are held,
such as `LShiftKey + Pause`. Normal pause/resume and enabled state are separate.

## Older settings

`disable_tray_icon: true` is read as silent mode; new saves use `background_mode`.
`save_stats` and `save_chatter_log` are read only to ignore them. They cannot enable
recording and are omitted from new settings. Known legacy activity files in the
active data folder are removed on startup; see [SECURITY.md](../SECURITY.md).

The old settings-folder name is kept for compatibility. The executable is now
`Chatter Block.exe`; existing settings can still be used.

## Configuration transfer and session state

Use Import and Export on Keys to transfer timings, filtering preferences, and app
rules through local text files. Import accepts up to 64 KB, checks all supported
values, and asks before replacing settings. Background mode, startup options,
hotkeys, and permission to track statistics are left alone. Old logging flags
are ignored. Undo restores up to 20 recent key/default-delay snapshots.

Track chatter statistics is not saved in the configuration. It starts off each
launch, asks before being enabled, and keeps summaries in memory until disabled
or the app exits. Per-key totals can reveal which keys had repeats, but there is
no event order or timestamp history. Statistics are not exported.
