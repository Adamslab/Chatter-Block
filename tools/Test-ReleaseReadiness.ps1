#Requires -Version 7.0
[CmdletBinding()]
param([string]$ReleaseDirectory, [string]$ReportPath)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'Release-Common.ps1')
$root = Split-Path $PSScriptRoot -Parent
$license = [IO.File]::ReadAllText((Join-Path $root 'LICENSE.txt')).Replace("`r`n","`n").TrimEnd() + "`n"
$licenseHash = Get-TextSha256 $license
if ($licenseHash -ne '6887a140d21b338675a43915ef9980c3bb7f1a7d27b5b09c65bcae9e3338aa81') { throw 'Original MIT license differs from the reviewed license. Review changes before releasing.' }
$files = @(Get-ReleaseSourceFiles $root)
foreach ($file in $files) {
    $relative = [IO.Path]::GetRelativePath($root,$file.FullName).Replace('\','/')
    if ($relative -match '(^|/)(artifacts|dist|bin|obj|\.git|\.aws|\.codex)(/|$)|(^|/)config\.txt|\.(pfx|pem|key|csv|exe|dll|pdb)$') { throw "Private or generated source payload: $relative" }
    if ($file.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Source links are not permitted: $relative" }
    if ($file.Extension -notin @('.gif','.png','.ico')) {
        $text = [IO.File]::ReadAllText($file.FullName)
        if ($text -match '-----BEGIN (RSA |EC |OPENSSH )?PRIVATE KEY-----|gh[pousr]_[A-Za-z0-9]{30,}|AKIA[0-9A-Z]{16}') { throw "Potential credential in $relative; inspect locally." }
    }
}
[xml]$project = Get-Content -Raw (Join-Path $root 'src/ChatterBlock/ChatterBlock.csproj')
$references = @($project.Project.ItemGroup.Reference | ForEach-Object Include)
if (Compare-Object @('System','System.Core','System.Drawing','System.Windows.Forms') @($references)) { throw 'Runtime references changed; review dependency licenses and offline behavior.' }
$assetHashes = @{
    'SleepingCat.gif' = '1c27d9db20a020eab3d9c63e0900945d7051342d6a9ab87e12de0a47fec32603'
    'ActiveCat.gif' = '0d823bb4b944ca68e403fab4fac53af17fc9a764781648f127c0c77167f0caba'
}
foreach ($name in $assetHashes.Keys) {
    if ((Get-FileHash -LiteralPath (Join-Path $root ('src/ChatterBlock/Assets/' + $name)) -Algorithm SHA256).Hash -ne $assetHashes[$name]) { throw 'Asset changed; update provenance and license review.' }
}
foreach ($script in $files | Where-Object Extension -eq '.ps1') {
    $errors = $null
    $null = [Management.Automation.Language.Parser]::ParseFile($script.FullName,[ref]$null,[ref]$errors)
    if ($errors) { throw "PowerShell parse errors: $($script.Name)" }
}
$upstream = Get-Content -Raw (Join-Path $root 'docs/UPSTREAM.json') | ConvertFrom-Json
if ($upstream.Commit -notmatch '^[0-9a-f]{40}$' -or $upstream.LicenseSha256 -ne $licenseHash -or $upstream.Repository -ne 'https://github.com/FreneticLLC/KeyboardChatterBlocker') { throw 'Upstream license review metadata is invalid.' }
$result = [ordered]@{
    Version = (Get-Content -Raw (Join-Path $root 'VERSION')).Trim()
    OriginalMitNoticesVerified = $true
    LicenseNormalizedSha256 = $licenseHash
    UpstreamLicensePage = $upstream.Repository + '/blob/' + $upstream.Commit + '/LICENSE.txt'
    UpstreamCommitPinned = $true
    ReviewedUpstreamCommit = $upstream.Commit
    AssetOwnerConfirmedMitGrant = $true
    AssetHashesVerified = $true
    SourceAllowlistReviewed = $true
    CredentialPatternScanPassed = $true
    CredentialScanScope = 'Known private-key and token patterns; not a comprehensive secret/security audit'
    RuntimeReferences = $references
    BuildScriptsParse = $true
    PackageNoticesVerified = $false
    ExtractedSourceRebuildVerified = $false
    TestsPassed = $null
    GitHubDestination = 'Adamslab/Chatter-Block'
    GitHubForkCreated = $null
    GitHubCiRun = $null
    Published = $null
    ExternalStatus = 'Fork parent was verified during import. This local checker does not query hosted CI, branch uploads or release publication.'
    Signed = $false
}
if ($ReleaseDirectory) {
    $release = (Resolve-Path -LiteralPath $ReleaseDirectory).Path
    $repro = Get-Content -Raw (Join-Path $release 'REPRODUCIBILITY.json') | ConvertFrom-Json
    if (!$repro.ByteForByteMatch -or !$repro.RebuildPerformed -or !$repro.PackagedSourceVerified -or !$repro.ChecksumReportsVerified) { throw 'Release rebuild checks are incomplete.' }
    if ((Get-SourceFingerprint $root).Sha256 -ne $repro.SourceTreeSha256) { throw 'Source changed after the release build.' }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    foreach ($kind in @('source','windows-portable')) {
        $zip = [IO.Compression.ZipFile]::OpenRead((Join-Path $release "ChatterBlock-$($result.Version)-$kind.zip"))
        try {
            $prefix = if ($kind -eq 'source') { "ChatterBlock-$($result.Version)/" } else { '' }
            foreach ($name in @('LICENSE.txt','ASSET-NOTICES.md','ABOUT.md')) {
                $entry = $zip.GetEntry($prefix + $name)
                if (!$entry) { throw "Missing notice in $kind archive: $name" }
                $reader = [IO.StreamReader]::new($entry.Open())
                try { $actual = $reader.ReadToEnd() } finally { $reader.Dispose() }
                if ($actual -ne [IO.File]::ReadAllText((Join-Path $root $name))) { throw "Altered notice in $kind archive: $name" }
            }
            $bad = @($zip.Entries | Where-Object { $_.FullName -match '(^|/)(artifacts|dist|bin|obj|\.git|\.aws|\.codex)(/|$)|(^|/)config\.txt|\.(pfx|pem|csv|pdb)$' })
            if ($bad.Count) { throw "Unexpected content in $kind archive." }
        } finally { $zip.Dispose() }
    }
    $result.PackageNoticesVerified = $true
    $result.ExtractedSourceRebuildVerified = $true
    $result.TestsPassed = $repro.TestsPassed
}
if ($ReportPath) { Write-ReleaseJson ([IO.Path]::GetFullPath($ReportPath)) $result }
$result | ConvertTo-Json -Depth 5 | Write-Output
