# Checking a release

Public release downloads contain the portable ZIP, source ZIP, and an MD5 file
covering those two archives. To check a download, run `Get-FileHash -Algorithm MD5`
and compare it with the matching line in MD5SUMS.txt. MD5 is a basic download
check, not proof of who published the file.

Local release preparation and CI also produce the detailed reports below. They
are kept with build artifacts instead of being listed as separate public downloads.
The commands below require that complete build output:

| File | What it checks |
| --- | --- |
| `SHA256SUMS.txt` | Whether downloaded files match the prepared release |
| `MD5SUMS.txt` | The same check for older tools; prefer SHA-256 |
| `SOURCE-FILES.sha256` | The hash of each source, document, script, and workflow file |
| `BUILD-MANIFEST.json` | Source, compiler, reference files, and EXE hashes used for the build |
| `REPRODUCIBILITY.json` | Whether rebuilding the packaged source produced the same EXE |
| `RELEASE-READINESS.json` | License, asset, package, and local build checks |

## Check a download

Put the complete local or CI build output in one folder. Extract the source ZIP, review its scripts,
and run this command from the extracted source folder:

```powershell
pwsh -NoProfile -File ./tools/Verify-Release.ps1 -ReleaseDirectory C:/Downloads/ChatterBlock-release
```

You do not need to extract the portable ZIP. The script checks its contents in a
temporary folder and removes that folder after a successful check. If a check
fails, the folder is kept to help diagnose the problem.

To inspect one file yourself, use `Get-FileHash -Algorithm SHA256`. MD5 is available
with `-Algorithm MD5` when an older tool requires it.

## Rebuild from the source ZIP

Add `-Rebuild` to run the packaged tests, build the app, and compare the EXE and
runtime configuration with the release:

```powershell
pwsh -NoProfile -File ./tools/Verify-Release.ps1 -ReleaseDirectory C:/Downloads/ChatterBlock-release -Rebuild
```

This executes scripts from the archive, so use source you have reviewed and trust.
The build runs in a separate temporary folder. Its report also compares compiler
and reference-file hashes.

For an exact match, use the versions and hashes recorded in `BUILD-MANIFEST.json`.
Pass `-ReferenceDirectory` if you need a different reference folder. Windows
updates, PowerShell or compiler updates, targeting packs, and signing can change
the output. A different result with a different toolchain does not by itself mean
the source was tampered with.

## What these checks cannot tell you

A checksum is not a signature. If someone replaces both a file and its checksum,
the pair can still match. Get the files and reports from a source you trust.
A matching rebuild connects the packaged source to that EXE for the recorded
build environment; it does not prove the app is free of bugs.

The license check is explained in [License review](LICENSE_REVIEW.md), with cat
animation permissions in [Asset notices](../ASSET-NOTICES.md). GitHub fork creation,
hosted CI, and publication must be checked on GitHub separately. The local checker
does not verify those actions.
