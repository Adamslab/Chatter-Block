# How the code is organized

```text
src/ChatterBlock/
  Core/          Filtering, temporary key state, settings, and statistics
  Input/         Windows input hooks, key names, and hotkeys
  Calibration/   Per-key sample windows and chatter analysis
  Platform/      Fullscreen detection, process checks, and Windows startup
  UI/            Forms, layouts, theme, and window controls
  Properties/    Assembly information
  Assets/        The two cat animations and their source notes
  Program.cs     Startup, single-instance handling, and cleanup
  app.manifest   Windows compatibility and execution permissions
```

The app and EXE are named Chatter Block. The old namespace, settings folder,
startup entry, and single-instance identifiers remain so existing settings and
shortcuts still work. No third-party runtime packages are used.

## Filtering and input

`KeyboardInterceptor` translates Windows input events and asks `KeyBlocker`
whether to pass them through. Hook callbacks must stay quick: they do not write
files, update tables, or build an input-history queue.

`InputCapture` is used only by a key-selection dialog or the open Calibration
page. It sees input before filtering so chatter is still available to measure.
`KeySelectionForm` handles both Add and Update, keeping key detection and cleanup
in one place.

`KeyBlocker.cs` holds the state needed for filtering. A maintenance timer removes
expired entries; pausing or turning filtering off clears state and detaches hooks.
`KeyBlocker.Configuration.cs` reads and saves local settings and removes known
activity logs left by old versions.

## Calibration and statistics

The Calibration tab is always available. Tab selection, activation, visibility
and minimize events keep capture in step with the focused page; returning to the
page re-arms it automatically. The Calibrate shortcut only selects that page and
does not reset an active session. Done returns to Keys.

`CalibrationSession` keeps up to 128 recent samples for each keyboard key. Keys
are analyzed separately even when their taps are mixed. The hook only collects
samples; the UI timer uses `CalibrationAnalyzer` to compare short and long gaps
without assuming a tempo.

A filter is applied after five distinct taps and two chatter bursts give a clear,
nonzero result. Changes are saved together, with an undo snapshot. Clean or
uncertain keys stay unchanged. Samples used for a learned filter are cleared, and
calibration keeps listening. Later results in that session can raise the learned
filter but cannot lower it. Leaving calibration clears all remaining raw samples.
The analysis cannot know whether a rapid repeat was intentional.

`ChatterMetrics` receives a key and gap only when tracking is enabled and a repeat
is blocked. It rounds timing before adding it to that key's totals and graph bins.
There are no event timestamps, event order, or counts of accepted presses. The UI
shows alphabetical rows and refreshes every five seconds. Permission lasts only
for the session; disabling tracking clears everything. Graphs are painted outside
the input hook.

## UI and settings changes

The main form is split into partial classes for layout, key operations, app rules,
calibration, configuration tools, and window actions. Layouts are handwritten.
Platform classes keep Windows-specific queries separate from the form.

Configuration import checks a separate candidate before changing live settings.
Key undo keeps at most 20 settings snapshots for the session. Neither stores a
history of typing.

## Tests and releases

`tests/Tests.cs` is a small regression runner with no external test framework.
It uses simulated input and offscreen forms to check filtering, calibration,
selection, settings, cleanup, and the manifest. Native input hooks are disabled
in tests, so no real typing is generated or monitored.

`Build.ps1` builds the app and records its inputs. `New-Release.ps1` packages the
approved source files and portable app, then tests and rebuilds an extracted copy.
`Verify-Release.ps1` compares hashes. Generated output stays in ignored folders.

Some older code is still needed: settings migration, startup-shortcut handling,
and old log removal prevent broken startup entries or private files being left
behind. Old installer, signing, resource-designer, and distribution scripts were
removed because the current app no longer uses them.
