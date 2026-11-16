# Chatter Block 1.27.3

This release connects the prepared Chatter Block edition to its GitHub fork.
Filtering, calibration, and statistics behavior is unchanged.

## What changed

- Source and About links now point to Adamslab/Chatter-Block.
- The imported development branch keeps the original project's Git history.
- The license review records the exact upstream commit and matching MIT text.
- The source and portable packages have been rebuilt and checked together.

## Downloads

- `ChatterBlock-1.27.3-windows-portable.zip` contains the app, runtime configuration,
  user guide, notices, and build details. It contains no personal settings.
- `ChatterBlock-1.27.3-source.zip` contains the project, source, assets, tests,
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
Building these packages does not run hosted CI or publish a GitHub Release.
