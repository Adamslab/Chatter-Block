Set-StrictMode -Version Latest

function Get-ReleaseSourceFiles([string]$Root) {
    $files = [Collections.Generic.List[IO.FileInfo]]::new()
    foreach ($name in @('README.md', 'ABOUT.md', 'ASSET-NOTICES.md', 'LICENSE.txt', 'VERSION', 'CHANGELOG.md', 'CONTRIBUTING.md', 'SECURITY.md', 'ChatterBlock.sln', '.gitignore', '.gitattributes', '.editorconfig')) {
        $path = Join-Path $Root $name
        if (Test-Path -LiteralPath $path -PathType Leaf) { $files.Add((Get-Item -LiteralPath $path)) }
    }
    foreach ($directory in @('src', 'tests', 'tools', 'docs', '.github')) {
        $path = Join-Path $Root $directory
        if (!(Test-Path -LiteralPath $path)) { continue }
        foreach ($file in Get-ChildItem -LiteralPath $path -Recurse -File -Force) {
            $relative = [IO.Path]::GetRelativePath($Root, $file.FullName).Replace('\', '/')
            if ($relative -match '(^|/)(bin|obj|\.vs)(/|$)' -or $file.Name -match '^config\.txt(\.(bak|tmp))?$' -or $file.Extension -eq '.csv') { continue }
            if ($file.Extension -in @('.cs', '.csproj', '.config', '.manifest', '.ico', '.png', '.gif', '.md', '.ps1', '.yml', '.yaml', '.json')) { $files.Add($file) }
        }
    }
    return $files.ToArray() | Sort-Object { [IO.Path]::GetRelativePath($Root, $_.FullName).Replace('\', '/') }
}

function Get-TextSha256([string]$Text) {
    $algorithm = [Security.Cryptography.SHA256]::Create()
    try { return [BitConverter]::ToString($algorithm.ComputeHash([Text.Encoding]::UTF8.GetBytes($Text))).Replace('-', '').ToLowerInvariant() }
    finally { $algorithm.Dispose() }
}

function Get-SourceFingerprint([string]$Root) {
    $entries = @(Get-ReleaseSourceFiles $Root | ForEach-Object {
        [ordered]@{ Path = [IO.Path]::GetRelativePath($Root, $_.FullName).Replace('\', '/'); Sha256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant() }
    })
    $canonical = ($entries | ForEach-Object { $_.Sha256 + '  ' + $_.Path }) -join "`n"
    return [pscustomobject]@{ Sha256 = Get-TextSha256 ($canonical + "`n"); Files = $entries }
}

function Write-ReleaseJson([string]$Path, $Value) {
    [IO.File]::WriteAllText($Path, ($Value | ConvertTo-Json -Depth 12) + "`n", [Text.UTF8Encoding]::new($false))
}
