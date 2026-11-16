# Contributing

Start with [the build guide](docs/BUILDING.md). You can use PowerShell 7 or open
`ChatterBlock.sln` in Visual Studio. If you are setting up a fork, follow
[the fork guide](docs/FORKING.md) to keep the original Git history.

Keep changes focused and leave generated files and personal settings out of
commits. The UI layouts are written by hand in `*.Layout.cs`; edit those files
as code rather than using the Windows Forms designer.

Preserve compatibility with existing settings. Do not add telemetry, typed-text
history, automatic downloads, or background activity logs. Input hooks must do as
little work as possible: keep file access and UI updates out of their callbacks.
Use simulated input in tests instead of recording real typing.

Add tests when behavior changes or a bug needs a regression check. Simple wording
and spacing edits usually need a visual check instead. Comments should briefly
explain a reason or constraint that the code cannot make obvious.

Keep the MIT notices and attribution. In a pull request, describe what users will
notice and how you checked the change. Before a release, update the version and
notes, run `tools/New-Release.ps1`, and review the reports described in
[Checking a release](docs/VERIFYING.md).
