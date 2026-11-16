#Requires -Version 7.0
[CmdletBinding()]
param([string]$OutputDirectory, [string]$ReferenceDirectory, [switch]$Force)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'Release-Common.ps1')
$root = Split-Path $PSScriptRoot -Parent
$version = (Get-Content -Raw (Join-Path $root 'VERSION')).Trim()
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'VERSION must contain a three-part numeric version.' }
$release = if ($OutputDirectory) { [IO.Path]::GetFullPath($OutputDirectory) } else { Join-Path $root "dist/v$version" }
if ((Test-Path -LiteralPath (Join-Path $release "ChatterBlock-$version-source.zip")) -and !$Force) { throw 'Release already exists. Use -Force to replace generated release assets.' }
New-Item -ItemType Directory -Force $release | Out-Null
$work = Join-Path $root ('artifacts/release-work-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $work | Out-Null
$success = $false
try {
    & (Join-Path $PSScriptRoot 'Test-ReleaseReadiness.ps1')
    $buildArguments = @{ OutputDirectory = (Join-Path $work 'build') }
    if ($ReferenceDirectory) { $buildArguments.ReferenceDirectory = $ReferenceDirectory }
    & (Join-Path $PSScriptRoot 'Build.ps1') @buildArguments -Test
    & (Join-Path $PSScriptRoot 'Build.ps1') @buildArguments
    $build = $buildArguments.OutputDirectory
    $manifest = Get-Content -Raw (Join-Path $build 'BUILD-MANIFEST.json') | ConvertFrom-Json
    $binaryVersion = (Get-Item -LiteralPath (Join-Path $build $manifest.Binary)).VersionInfo.FileVersion
    if ($binaryVersion -ne ($version + '.0')) { throw 'VERSION and AssemblyInfo version do not match.' }
    $portable = Join-Path $release 'portable'
    New-Item -ItemType Directory -Force $portable | Out-Null
    $portableFiles = @{}
    $portableFiles[$manifest.Binary] = Join-Path $build $manifest.Binary
    $portableFiles[$manifest.Binary + '.config'] = Join-Path $build ($manifest.Binary + '.config')
    foreach ($name in @('LICENSE.txt','SECURITY.md','CHANGELOG.md','ABOUT.md','ASSET-NOTICES.md')) { $portableFiles[$name] = Join-Path $root $name }
    $portableFiles['README.md'] = Join-Path $root 'docs/PORTABLE_README.md'
    $portableFiles['BUILD-MANIFEST.json'] = Join-Path $build 'BUILD-MANIFEST.json'
    $existingFiles = @(Get-ChildItem -LiteralPath $portable -File -Force)
    if ($existingFiles | Where-Object { !$portableFiles.ContainsKey($_.Name) }) { throw 'Portable directory contains unexpected files; use a fresh output directory.' }
    foreach ($name in $portableFiles.Keys) { Copy-Item -LiteralPath $portableFiles[$name] -Destination (Join-Path $portable $name) -Force }
    Copy-Item -LiteralPath (Join-Path $build 'BUILD-MANIFEST.json') -Destination (Join-Path $release 'BUILD-MANIFEST.json') -Force
    Copy-Item -LiteralPath (Join-Path $root 'docs/RELEASE_NOTES.md') -Destination (Join-Path $release 'RELEASE_NOTES.md') -Force
    $sourceRoot = Join-Path $work "ChatterBlock-$version"
    New-Item -ItemType Directory -Path $sourceRoot | Out-Null
    foreach ($file in Get-ReleaseSourceFiles $root) {
        $relative = [IO.Path]::GetRelativePath($root, $file.FullName)
        $target = Join-Path $sourceRoot $relative
        New-Item -ItemType Directory -Force (Split-Path $target -Parent) | Out-Null
        Copy-Item -LiteralPath $file.FullName -Destination $target
    }
    Compress-Archive -LiteralPath $sourceRoot -DestinationPath (Join-Path $release "ChatterBlock-$version-source.zip") -Force
    Compress-Archive -LiteralPath @(Get-ChildItem -LiteralPath $portable -File | ForEach-Object FullName) -DestinationPath (Join-Path $release "ChatterBlock-$version-windows-portable.zip") -Force
    [IO.File]::WriteAllText((Join-Path $release 'SOURCE-FILES.sha256'), (($manifest.SourceFiles | ForEach-Object { $_.Sha256 + '  ' + $_.Path }) -join "`n") + "`n", [Text.UTF8Encoding]::new($false))
    function Write-Checksums {
        $files = @(Get-ChildItem -LiteralPath $release -Recurse -File | Where-Object { $_.Name -notin @('SHA256SUMS.txt','MD5SUMS.txt') } | Sort-Object FullName)
        foreach ($algorithm in @('SHA256','MD5')) {
            $lines = $files | ForEach-Object { (Get-FileHash -LiteralPath $_.FullName -Algorithm $algorithm).Hash.ToLowerInvariant() + '  ' + [IO.Path]::GetRelativePath($release,$_.FullName).Replace('\','/') }
            [IO.File]::WriteAllText((Join-Path $release ($algorithm + 'SUMS.txt')), ($lines -join "`n") + "`n", [Text.UTF8Encoding]::new($false))
        }
    }
    Write-Checksums
    $verifyArguments = @{ ReleaseDirectory = $release; Rebuild = $true; ReportPath = (Join-Path $release 'REPRODUCIBILITY.json') }
    if ($ReferenceDirectory) { $verifyArguments.ReferenceDirectory = $ReferenceDirectory }
    & (Join-Path $PSScriptRoot 'Verify-Release.ps1') @verifyArguments
    & (Join-Path $PSScriptRoot 'Test-ReleaseReadiness.ps1') -ReleaseDirectory $release -ReportPath (Join-Path $release 'RELEASE-READINESS.json')
    Write-Checksums
    & (Join-Path $PSScriptRoot 'Verify-Release.ps1') -ReleaseDirectory $release
    $success = $true
    Write-Output "Release ready: $release"
}
finally {
    if ($success) {
        $allowed = [IO.Path]::GetFullPath((Join-Path $root 'artifacts')).TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
        $resolved = [IO.Path]::GetFullPath($work)
        if (!$resolved.StartsWith($allowed,[StringComparison]::OrdinalIgnoreCase) -or [IO.Path]::GetFileName($resolved) -notlike 'release-work-*') { throw 'Unsafe release cleanup path.' }
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
    else { Write-Warning "Release workspace retained: $work" }
}
