# Security and privacy

Chatter Block works offline. It has no telemetry, accounts, update checks, clipboard
monitoring, or typed-text history. The app does not install a service or download
other components. Only settings are saved to disk.

## What filtering keeps in memory

Filtering needs to know when each key was last pressed or released and whether it
is still held. The app keeps only the state needed to decide whether a repeat
should pass. A one-second maintenance timer removes expired entries once their
filter window ends. Held keys remain tracked until release. Pausing or turning
filtering off clears this state and detaches the input hooks.

There is no ordered history of normal typing. App rules read process names, not
window titles or text. Editable Windows controls still support normal copy and
paste when you use them; the app does not watch the clipboard.

## Calibration

Selecting the Calibration tab starts listening automatically. It resumes when
you return to that tab or bring the window back into focus, without another button
press. Calibration temporarily measures the physical keyboard keys you tap.
Each key has its own rolling window of at most 128 relative press/release samples
in memory. Held repeats and software-generated input do not add taps. The page
shows recent counts and gaps while calibration is open.

The input hook collects samples; a UI timer analyzes them. A filter is assigned
only after five distinct taps and two separate repeat bursts produce a clear,
nonzero result. Samples are discarded when a filter is learned. Done, leaving the
page, switching apps, hiding, minimizing, or closing the window clears the rest.
Already-applied filters remain in settings and can be undone from Keys.
Calibration captures keyboard input only on its selected tab while the app is
visible and focused. It stops when the app loses focus, then starts a fresh sample
window on return. Done returns to Keys so it does not immediately restart.
The Add/Update key dialog returns one selected input and saves no selection history.

## Optional chatter statistics

Statistics start off every launch and ask for confirmation whenever you enable
them. They keep a summary for each key with blocked repeats: its name, count,
rounded total gap, shortest and longest gaps, and eight graph bins. Timing is
rounded to 10 ms before it is added, and the displayed average is also rounded.
One session timer is used to calculate the rate per minute.

The tracker keeps no event timestamps or order, counts of accepted keypresses,
typed characters, scan codes, app names, or window titles. A held repeat is not
counted again and again. The table is alphabetical and updates every five seconds.

Per-key statistics are not anonymous. They show which keys had repeats, and someone
watching the changing display may infer activity. Rounding and leaving out event
history reduce the detail collected; they do not make the data confidential.

Statistics and permission to collect them are never saved, imported, or exported.
Clear statistics removes all key names and measurements. Turning tracking off or
exiting does the same. Only supported input codes can create entries, which keeps
memory use bounded. Old logging settings cannot turn tracking on.

## Files and Windows settings

The app writes these settings files:

- `config.txt` contains preferences, custom key delays, app rules, and hotkeys.
- `config.txt.bak` holds the previous settings. A temporary `.tmp` file is used
  while saving, so an interrupted write is less likely to damage the settings.
- Start with Windows, if enabled, uses the current user's `KeyboardChatterBlocker`
  entry under `Software/Microsoft/Windows/CurrentVersion/Run`.

Typing normally does not save settings. Exporting a configuration is an explicit
settings save, not an input log. Import accepts a local text file up to 64 KB,
checks its settings before applying them, and never runs code or registers imported
startup commands or hotkeys. The EXE and settings must use local drives.

For older installations, startup deletes only `chatter_log.csv`,
`chatter_log.csv.tmp`, and `blocker_stats.csv` from the active data folder, without
reading their contents. If deletion is blocked, startup stops with an error.
Other folders and unrelated files are left alone. The old `save_stats` and
`save_chatter_log` settings are ignored.

## Permissions and limits

The app requests no elevation: its manifest uses `asInvoker` and `uiAccess=false`.
It runs as an ordinary desktop app, not inside an enforced sandbox. Input filtering
uses Windows keyboard and mouse hooks and cannot cover protected input screens.
Launching it from an administrator account can give it that account's permissions.

Windows paging, crash reports, external memory dumps, and modified runtimes or
binaries are outside the app's control. These privacy choices are not a promise
that the software has no vulnerabilities. Use source and releases you trust.
The About page reads bundled text without fetching websites. Optional GitHub CI
uses networking to build and upload files, but it is separate from the app and
is not needed for a local build.

## Reporting a problem

Use private security reporting if it is enabled on the repository, or contact the
maintainer through their published private channel. Include the app version,
Windows and .NET versions, and steps that reproduce the issue with simulated input.
Do not post passwords, real input traces, or private settings. Reports are sent
manually; the app has no automatic reporting feature.
