#Requires -Version 7.0
[CmdletBinding()]
param([Parameter(Mandatory)][string]$CheckoutPath, [string]$SourceRoot = (Split-Path $PSScriptRoot -Parent))
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'Release-Common.ps1')
$source = (Resolve-Path -LiteralPath $SourceRoot).Path
$checkout = (Resolve-Path -LiteralPath $CheckoutPath).Path
if ((Get-Item -LiteralPath $checkout -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Checkout root cannot be a link.' }
$prefix = $checkout.TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
if ($source -eq $checkout -or $source.StartsWith($prefix,[StringComparison]::OrdinalIgnoreCase) -or $checkout.StartsWith($source.TrimEnd([IO.Path]::DirectorySeparatorChar)+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)) { throw 'Use separate source and checkout directories.' }
function Invoke-ForkGit([string[]]$Arguments) {
    $output = & git -C $checkout @Arguments
    if ($LASTEXITCODE -ne 0) { $output | Write-Output; throw ('Git failed: ' + ($Arguments -join ' ')) }
    return $output
}
$top = Invoke-ForkGit -Arguments @('rev-parse','--show-toplevel')
if ([IO.Path]::GetFullPath($top) -ne $checkout) { throw 'CheckoutPath must be the repository root.' }
if (Invoke-ForkGit -Arguments @('status','--porcelain','--untracked-files=all')) { throw 'Use a clean clone; existing edits or untracked files would be overwritten.' }
$upstream = Invoke-ForkGit -Arguments @('remote','get-url','upstream')
if ($upstream -notmatch '^(https://github\.com/|git@github\.com:)FreneticLLC/KeyboardChatterBlocker(\.git)?$') { throw 'Configure upstream to the original repository first.' }
$null = Invoke-ForkGit -Arguments @('merge-base','HEAD','refs/remotes/upstream/master')
$files = @(Get-ReleaseSourceFiles $source)
$expected = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
foreach ($file in $files) { $null = $expected.Add([IO.Path]::GetRelativePath($source,$file.FullName).Replace('\','/')) }
function Assert-ForkTarget([string]$Relative) {
    $target = [IO.Path]::GetFullPath((Join-Path $checkout $Relative))
    if (!$target.StartsWith($prefix,[StringComparison]::OrdinalIgnoreCase) -or $Relative -match '(^|[\\/])\.git([\\/]|$)') { throw 'Unsafe checkout target.' }
    $walk = $target
    while ($walk -ne $checkout) {
        if ((Test-Path -LiteralPath $walk) -and ((Get-Item -LiteralPath $walk -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw 'Reparse points are not supported during source import.' }
        $walk = Split-Path $walk -Parent
    }
    return $target
}
# Validate every path before removing any tracked upstream files.
$remove = @(Invoke-ForkGit -Arguments @('ls-files') | Where-Object { !$expected.Contains($_) } | ForEach-Object { Assert-ForkTarget $_ })
$copies = @($files | ForEach-Object {
    if ($_.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Source links are not supported.' }
    [pscustomobject]@{ Source = $_.FullName; Target = Assert-ForkTarget ([IO.Path]::GetRelativePath($source,$_.FullName)) }
})
foreach ($path in $remove) { if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Force } }
foreach ($copy in $copies) {
    New-Item -ItemType Directory -Path (Split-Path $copy.Target -Parent) -Force | Out-Null
    Copy-Item -LiteralPath $copy.Source -Destination $copy.Target -Force
}
$null = Invoke-ForkGit -Arguments @('add','--all')
$null = Invoke-ForkGit -Arguments @('diff','--cached','--check')
Invoke-ForkGit -Arguments @('diff','--cached','--stat')
Write-Output 'Source staged for review. No commit, history rewrite or push was performed.'
