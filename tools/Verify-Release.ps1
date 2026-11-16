#Requires -Version 7.0
[CmdletBinding()]
param([Parameter(Mandatory)][string]$ReleaseDirectory, [switch]$Rebuild, [string]$ReferenceDirectory, [string]$ReportPath)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'Release-Common.ps1')
$release = (Resolve-Path -LiteralPath $ReleaseDirectory).Path
$manifestPath = Join-Path $release 'BUILD-MANIFEST.json'
$manifest = Get-Content -Raw -LiteralPath $manifestPath | ConvertFrom-Json
$version = $manifest.Version
$work = Join-Path ([IO.Path]::GetTempPath()) ('ChatterBlock-verify-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $work | Out-Null
$success = $false
try {
    Expand-Archive -LiteralPath (Join-Path $release "ChatterBlock-$version-windows-portable.zip") -DestinationPath (Join-Path $work 'portable')
    $binary = Join-Path $work ('portable/' + $manifest.Binary)
    foreach ($report in @(@('SHA256SUMS.txt','SHA256',64), @('MD5SUMS.txt','MD5',32))) {
        foreach ($line in Get-Content -LiteralPath (Join-Path $release $report[0])) {
            if (!$line.Trim()) { continue }
            if ($line -notmatch ('^([a-fA-F0-9]{' + $report[2] + '})  (.+)$')) { throw "Malformed checksum line in $($report[0])." }
            $expected = $Matches[1]
            $relative = $Matches[2]
            if ($relative -match '(^|/)\.\.?(/|$)|^[\\/]|:') { throw 'Invalid checksum path.' }
            $target = [IO.Path]::GetFullPath((Join-Path $release $relative))
            if (!$target.StartsWith($release + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw 'Checksum path escapes release directory.' }
            if ($relative.StartsWith('portable/', [StringComparison]::Ordinal)) { $target = Join-Path $work $relative }
            if ((Get-FileHash -LiteralPath $target -Algorithm $report[1]).Hash -ne $expected) { throw "Checksum mismatch: $relative" }
        }
    }
    if ((Get-FileHash -LiteralPath $binary -Algorithm SHA256).Hash -ne $manifest.BinarySha256) { throw 'Executable differs from build manifest.' }
    Expand-Archive -LiteralPath (Join-Path $release "ChatterBlock-$version-source.zip") -DestinationPath (Join-Path $work 'source')
    $sourceRoot = Join-Path $work "source/ChatterBlock-$version"
    $actualFiles = @(Get-ChildItem -LiteralPath $sourceRoot -Recurse -File -Force | ForEach-Object { [IO.Path]::GetRelativePath($sourceRoot,$_.FullName).Replace('\','/') } | Sort-Object)
    $expectedFiles = @($manifest.SourceFiles.Path | Sort-Object)
    if (Compare-Object $actualFiles $expectedFiles) { throw 'Source archive has missing or unexpected files.' }
    $fingerprint = Get-SourceFingerprint $sourceRoot
    if ($fingerprint.Sha256 -ne $manifest.SourceTreeSha256) { throw 'Packaged source does not match the source fingerprint.' }
    $result = [ordered]@{
        Version = $version
        ChecksumReportsVerified = $true
        PackagedSourceVerified = $true
        SourceTreeSha256 = $fingerprint.Sha256
        ReleasedBinarySha256 = $manifest.BinarySha256
        RebuildPerformed = [bool]$Rebuild
        ByteForByteMatch = $null
        TestsPassed = $null
    }
    if ($Rebuild) {
        $pwsh = Join-Path $PSHOME 'pwsh.exe'
        $buildScript = Join-Path $sourceRoot 'tools/Build.ps1'
        $output = Join-Path $work 'rebuilt'
        $parameters = @('-NoProfile','-ExecutionPolicy','Bypass','-File',$buildScript,'-OutputDirectory',$output)
        if ($ReferenceDirectory) { $parameters += @('-ReferenceDirectory',$ReferenceDirectory) }
        $testOutput = & $pwsh @parameters -Test 2>&1
        if ($LASTEXITCODE -ne 0) { $testOutput | Write-Output; throw 'Packaged source failed its tests.' }
        $testMatch = [regex]::Match(($testOutput -join "`n"), '(\d+) checks passed')
        if (!$testMatch.Success) { throw 'No completed test result in packaged-source build.' }
        $result.TestsPassed = [int]$testMatch.Groups[1].Value
        $buildOutput = & $pwsh @parameters 2>&1
        if ($LASTEXITCODE -ne 0) { $buildOutput | Write-Output; throw 'Packaged source failed to build.' }
        $rebuilt = Get-Content -Raw (Join-Path $output 'BUILD-MANIFEST.json') | ConvertFrom-Json
        $result['RebuiltBinarySha256'] = $rebuilt.BinarySha256
        $result['CompilerMatches'] = @(Compare-Object @($manifest.Compiler | ForEach-Object { $_.Name + ':' + $_.Sha256 }) @($rebuilt.Compiler | ForEach-Object { $_.Name + ':' + $_.Sha256 })).Count -eq 0
        $result['ReferencesMatch'] = @(Compare-Object @($manifest.References | ForEach-Object { $_.Name + ':' + $_.Sha256 }) @($rebuilt.References | ForEach-Object { $_.Name + ':' + $_.Sha256 })).Count -eq 0
        $result.ByteForByteMatch = $manifest.BinarySha256 -eq $rebuilt.BinarySha256
        if (!$result.ByteForByteMatch) { throw 'Rebuilt executable differs. Compare compiler/reference fingerprints before treating a different toolchain as a source mismatch.' }
        if ((Get-FileHash -LiteralPath ($binary + '.config') -Algorithm SHA256).Hash -ne (Get-FileHash -LiteralPath (Join-Path $output ($manifest.Binary + '.config')) -Algorithm SHA256).Hash) { throw 'Runtime configuration differs from rebuilt source.' }
    }
    if ($ReportPath) { Write-ReleaseJson ([IO.Path]::GetFullPath($ReportPath)) $result }
    $result | ConvertTo-Json -Depth 4 | Write-Output
    $success = $true
}
finally {
    if ($success) {
        $allowed = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
        $resolved = [IO.Path]::GetFullPath($work)
        if (!$resolved.StartsWith($allowed,[StringComparison]::OrdinalIgnoreCase) -or [IO.Path]::GetFileName($resolved) -notlike 'ChatterBlock-verify-*') { throw 'Unsafe verification cleanup path.' }
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
    else { Write-Warning "Verification workspace retained: $work" }
}
