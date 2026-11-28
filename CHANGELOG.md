# Changelog

## 1.27.6 - 2026-11-28

- Fixed the 3-pixel black window border so it stays continuous around every rounded corner, including after resizing.

## 1.27.5 - 2026-11-16

- Calibration starts when its tab is selected and resumes when the window regains focus.
- Done returns to Keys; the Calibrate shortcut no longer resets active samples.
- Added checks for random whole-keyboard input, overlapping keys and tab/focus changes.


## 1.27.4 - 2026-11-16

- Published the current edition with portable/source downloads and verification files.
- Reworked the README to follow the original project's setup and reference layout.
- Made the current edition the default branch of the public Adamslab fork.


## 1.27.3 - 2026-11-15

- Imported the edition into the Adamslab fork while keeping upstream history.
- Added actual source links and pinned the upstream license review to its commit.


## 1.27.2 - 2026-11-15

- Rewrote the user and developer guides in plain language.
- Updated About and corrected an old single-key calibration description.
- Kept the license notices, commands, and privacy details intact.

## 1.27.1 - 2026-11-15

- Added checks for notices and assets, with a release-readiness report.
- Recorded the owner's MIT grant for both cat animations.
- Added a fork guide and import helper that keep the original Git history.

## 1.27.0 - 2026-11-15

- Continuous multi-key calibration: switch keys freely, with independent automatic filtering.
- Apply only clear chatter results; clean keys keep existing filters and calibration keeps running.
- Limited each key to recent samples, clearing them when a filter is applied or capture stops.

## 1.26.1 - 2026-11-15

- Reduced the breathing cat to match the visible size of the active cat, with a shared bottom baseline.

## 1.26.0 - 2026-11-15

- Fixed native square borders bleeding outside custom rounded buttons.
- Replaced global statistics with opt-in per-key summaries and selectable histograms.
- Round gaps before aggregation; no event timestamps/history; clear on disable.
- Added active fly-swatting cat / inactive sleeping cat animation states.
- Named the executable Chatter Block.exe; added About, source attribution and full MIT notices.

## 1.25.1 - 2026-11-15

- Replaced the drawn cat with the supplied eight-frame sleeping-cat GIF.
- Blue background is made transparent during rendering, preserving original timing.
- Cached small sprites keep animation subtle; playback pauses while hidden/minimized.

## 1.25.0 - 2026-11-10

- Block Chatter slider, rounded buttons/pages, sorted settings, footer recovery hint and animated pixel cat.
- Keys Undo, confirmed Clear all and validated local configuration import/export.
- In-window automatic-key, free-tempo calibration; five taps minimum, pause to apply.
- Optional consented, memory-only aggregate chatter metrics and interactive histogram.

## 1.24.0 - 2026-11-10

- Organized source into Core, Input, Calibration, Platform, and UI responsibilities.
- Consolidated Add/Update input selection, including correct physical modifier keys.
- Simplified native hook dispatch, hotkey parsing, startup handling, and disposal.
- Removed unused form resources, designer stubs, stale screenshots, vendor process
  exclusions, installer-only relaunch code, MSI packaging, and obsolete private
  signing/Chocolatey scripts.
- Removed unused helpers/imports and reduced comments to short explanations of constraints.
- Kept settings migration and former log-file cleanup for privacy compatibility.
- Added repeatable builds, source and compiler records, MD5/SHA-256 reports,
  source ZIPs, and extracted-source rebuild verification.
- Added build, configuration, architecture, privacy, contribution, and release documentation.

## 1.23.0

- Added Update key to locate and select an existing timing entry.
- Removed activity logs, statistics, input-history queues, and logging options.
- Added timing-state expiration, legacy log cleanup, local-only paths, and an
  explicit non-elevating manifest.

## Earlier local versions

Added guided 60 BPM calibration, missed-beat handling, live calibration summaries,
per-key quick-add, background modes, and rounded retro window styling.
