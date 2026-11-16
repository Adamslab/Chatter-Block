# Building Chatter Block

## Build with PowerShell

Use PowerShell 7 on Windows with .NET Framework 4.7.2 or newer installed. The full
PowerShell distribution includes the Roslyn compiler files used by these scripts:
`Microsoft.CodeAnalysis.dll` and `Microsoft.CodeAnalysis.CSharp.dll`.

From the project folder, run:

```powershell
pwsh -NoProfile -File ./tools/Build.ps1
pwsh -NoProfile -File ./tools/Build.ps1 -Test
```

The app is written to `artifacts/build`; the test runner and preview images go to
`artifacts/build/tests`. Tests use simulated input and forms placed offscreen.
They do not install system input hooks or record real typing.

The build uses C# 7.3, Release optimization, and Any CPU. It downloads no packages.
By default it uses Framework files from
`%WINDIR%/Microsoft.NET/Framework64/v4.0.30319`. Use `-ReferenceDirectory` to choose
another Framework reference or targeting-pack folder. Use `-OutputDirectory` to
build elsewhere, for example when a running EXE would lock the usual output file.

Each build writes `BUILD-MANIFEST.json` with the source hashes, compiler and
reference-file hashes, environment versions, and the EXE's SHA-256 and MD5.
Source paths passed to the compiler are relative to the project, so moving the
folder does not change them. This release was checked with PowerShell 7.6.5.

## Build with Visual Studio

Install the .NET desktop development workload and .NET Framework 4.7.2 targeting
pack, then open `ChatterBlock.sln`. Choose Debug or Release with Any CPU.

The UI layouts are handwritten `*.Layout.cs` files. Edit them as code rather than
opening the Windows Forms designer. Tests use a small console runner compiled
from the same app source, without an external test framework.

Release packages use the PowerShell build. A Visual Studio build may use a
different compiler or reference files and produce a different hash.

## Prepare a release

1. Update `VERSION`, both version attributes in
   `src/ChatterBlock/Properties/AssemblyInfo.cs`, the changelog, and release notes.
   The assembly and file versions should be `VERSION.0`. Update versioned names
   in the README and portable guide too.
2. Run `pwsh -NoProfile -File ./tools/New-Release.ps1`. Use `-Force` only when you
   mean to replace the generated files for that version. `-ReferenceDirectory`
   is also available here and is passed to the build and rebuild checks.
3. Review the previews and reports in `dist/v<version>`, especially
   `REPRODUCIBILITY.json` and `RELEASE-READINESS.json`.
4. Check that the source ZIP contains no personal settings, old releases,
   temporary files, or build output.
5. Commit the reviewed source and tag that commit. Publish the portable ZIP,
   source ZIP, and an MD5 file covering those two downloads. Keep the detailed
   verification reports in the local build or CI artifacts, rather than adding
   them as separate release downloads. Put a short description in the release body.

The script runs the tests, builds the app, packages the source and portable files,
then tests and rebuilds the extracted source in another folder. The rebuilt EXE
must match the release EXE byte for byte.

It also checks the reviewed license text, asset hashes, included notices, script
syntax, and known credential patterns. These checks help catch packaging mistakes;
they are not a full security audit. See [Checking a release](VERIFYING.md).

The EXE is unsigned. Signing it later changes its hash and requires new checksum
files and a clear description of the signed download. The script does not sign
or publish anything.

## GitHub builds

The Windows workflow in `.github/workflows/ci.yml` runs release preparation and
uploads its output. It has read-only repository permissions and does not publish
a release or use repository secrets. Its checkout and upload actions are pinned
to specific commits; review updates before changing them.

GitHub builds use the network. Local builds and the app do not need it. Check the
Actions page for the hosted result; a successful local build does not confirm CI.
For initial setup, follow [Forking and local development](FORKING.md).
