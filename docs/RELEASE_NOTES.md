# Chatter Block 1.27.4

Chatter Block is now available as a public portable release from the Adamslab fork.
This edition includes per-key filtering, continuous multi-key calibration, optional
per-key statistics, the retro interface, and state-aware cat animations.

## Included in this release

- Custom key/input delays, quick-add, key lookup, undo, and configuration transfer.
- Calibration that listens to any keys and assigns clear chatter filters automatically.
- Optional memory-only statistics with rounded timings and selected-key graphs.
- Taskbar, tray, and silent background modes with a recovery shortcut.
- Updated README following the original project's setup and reference layout.
- Complete MIT notices, asset attribution, and a commit-pinned upstream license review.
- Portable and source ZIPs with checksums, build records, and rebuild verification.

## Downloads

- `ChatterBlock-1.27.4-windows-portable.zip` contains the app, runtime configuration,
  user guide, notices, and build details. It contains no personal settings.
- `ChatterBlock-1.27.4-source.zip` contains the project, source, assets, tests,
  scripts, documentation, and optional GitHub workflow.
- `SHA256SUMS.txt` and `MD5SUMS.txt` let you check the downloaded files. Prefer SHA-256.
- `SOURCE-FILES.sha256` and `BUILD-MANIFEST.json` record the source and build inputs.
- `REPRODUCIBILITY.json` records the comparison with a rebuild from the source ZIP.
- `RELEASE-READINESS.json` records the local notice, asset, package, and build checks.

The EXE is unsigned. Matching checksums do not identify the publisher; see
`docs/VERIFYING.md` in the source package for the limits and commands.

## Updating

Exit the old copy before extracting and running the new one. Keep your `config.txt`
and leave `Chatter Block.exe.config` beside the EXE. Starting a second copy brings
the existing app forward rather than replacing it.

If you used Start with Windows before the EXE was renamed, turn that option off
and on once to update its path. Old activity logs in the active settings folder
are removed at startup; other folders are left alone.

The app needs Windows 10 or 11 and .NET Framework 4.7.2 or newer. It works offline
and does not request administrator access. Temporary input timing is still needed
for filtering and calibration, but typed text is not saved.

LICENSE.txt and ASSET-NOTICES.md are included in both packages. For the Adamslab fork
and further development, follow `docs/FORKING.md`.
For future releases, local packaging is separate from hosted CI and publication.
