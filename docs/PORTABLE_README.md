# Chatter Block 1.27.5

Extract all files into a local folder you can write to, then run `Chatter Block.exe`.
Keep `Chatter Block.exe.config` beside it. You need Windows 10 or 11 and .NET
Framework 4.7.2 or newer. No installation or account is required.

## Set up filtering

Turn on **Block Chatter** and choose a default delay. Higher values catch more
chatter but may block intentional fast repeats. A key value of 0 disables its filter.

**Add input** adds a key, and **Add all keys** fills in missing keyboard entries.
**Update key** finds the entry for the key you press. Press Enter or double-click
a delay to edit it. Reset or Delete removes a custom value so the default applies.
Mouse inputs are available in the Add input dropdown.

Open the **Calibration** tab and tap any keys at your own pace; no start button
is needed. Each key is checked separately, including mixed and overlapping presses.
After five distinct taps and two short-repeat bursts, a clear result can assign a
filter automatically. There is no beat, pause, or deadline. Clean or uncertain
samples leave settings alone. **Done** stops capture and keeps applied filters;
leaving the page or switching away also stops it. Returning to the tab or window
starts listening again. Done returns to Keys. Keyboard input is used by calibration
only while that tab is active and the window has focus.

Use **Undo** on Keys to restore recent edits. **Clear all** asks before removing
custom key values. **Import** and **Export** transfer timings, filtering options,
and app rules through local text files. Startup settings, background mode, hotkeys,
and permission to track statistics stay on this computer.

## Statistics and background modes

Optional chatter statistics start off each launch and ask before being enabled.
The Chatter tab shows per-key blocked repeats and timing rounded to 10 ms. Select
a key for its graph. These summaries can reveal activity, but contain no typed
text, event order, event timestamps, or counts of accepted keypresses. They stay
in memory and are cleared when tracking stops; they cannot be exported.

Choose taskbar, system tray, or silent operation in Settings. Closing the window
uses that mode; **Exit** stops the app. Restore it with Ctrl+Alt+F12, the tray menu,
or another launch. The cat swats a fly when filtering is enabled and sleeps when off.

## Updating and local data

Exit the old copy before updating, and keep `config.txt`. It normally lives beside
the EXE; under Program Files it lives in `%LOCALAPPDATA%/KeyboardChatterBlocker`.
The `.bak` file holds the previous settings. If you used Start with Windows before
the executable was renamed, switch that option off and on once to update its path.

Only settings are saved. Temporary input timings are needed for filtering and
calibration. SECURITY.md explains those details and the cleanup of old activity logs.

## Source and license

The matching source ZIP and an MD5 file for both downloads are provided on the
release page. Detailed build reports stay in local or CI build output. The EXE
is unsigned. The source includes build and verification instructions.

This Adamslab.ca edition is based on Keyboard Chatter Blocker. ABOUT.md and the
About tab give credit to the original authors and explain where to find the source.
The software and cat animations are MIT licensed. Keep LICENSE.txt and
ASSET-NOTICES.md when redistributing them.
