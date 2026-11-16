#Requires -Version 7.0
[CmdletBinding()]
param([switch]$Test, [string]$OutputDirectory, [string]$ReferenceDirectory)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'Release-Common.ps1')
if (!$IsWindows) { throw 'Building this Windows desktop application requires Windows.' }
$root = Split-Path $PSScriptRoot -Parent
$source = Join-Path $root 'src/ChatterBlock'
$output = if ($OutputDirectory) { [IO.Path]::GetFullPath($OutputDirectory) } else { Join-Path $root 'artifacts/build' }
if ($Test) { $output = Join-Path $output 'tests' }
New-Item -ItemType Directory -Force $output | Out-Null
$compilerFiles = @('Microsoft.CodeAnalysis.dll', 'Microsoft.CodeAnalysis.CSharp.dll')
foreach ($name in $compilerFiles) {
    $path = Join-Path $PSHOME $name
    if (!(Test-Path -LiteralPath $path)) { throw 'This PowerShell installation does not include Roslyn. Use the full PowerShell 7 Windows distribution.' }
    Add-Type -Path $path
}
$framework = if ($ReferenceDirectory) { [IO.Path]::GetFullPath($ReferenceDirectory) } else { Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319' }
[xml]$project = Get-Content -Raw (Join-Path $source 'ChatterBlock.csproj')
$parse = [Microsoft.CodeAnalysis.CSharp.CSharpParseOptions]::Default.WithLanguageVersion([Microsoft.CodeAnalysis.CSharp.LanguageVersion]::CSharp7_3)
$trees = [Collections.Generic.List[Microsoft.CodeAnalysis.SyntaxTree]]::new()
$codeFiles = @(Get-ChildItem -LiteralPath $source -Filter '*.cs' -Recurse | Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' })
if ($Test) { $codeFiles += @(Get-ChildItem (Join-Path $root 'tests') -Filter '*.cs' -Recurse) }
foreach ($file in $codeFiles | Sort-Object { [IO.Path]::GetRelativePath($root, $_.FullName).Replace('\', '/') }) {
    # Relative paths keep a rebuild independent of the checkout directory.
    $path = [IO.Path]::GetRelativePath($root, $file.FullName).Replace('\', '/')
    $trees.Add([Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText([IO.File]::ReadAllText($file.FullName), $parse, $path))
}
$refs = [Collections.Generic.List[Microsoft.CodeAnalysis.MetadataReference]]::new()
$referenceNames = @('mscorlib') + @($project.Project.ItemGroup.Reference | ForEach-Object { $_.Include })
$referenceInfo = @()
foreach ($name in $referenceNames) {
    $path = Join-Path $framework ($name + '.dll')
    if (!(Test-Path -LiteralPath $path)) { throw "Missing Framework reference: $path" }
    $refs.Add([Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($path))
    $referenceInfo += [ordered]@{ Name = $name + '.dll'; Sha256 = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant(); AssemblyVersion = [Reflection.AssemblyName]::GetAssemblyName($path).Version.ToString() }
}
$name = if ($Test) { 'ChatterBlock.Tests' } else { 'Chatter Block' }
$main = if ($Test) { 'KeyboardChatterBlocker.Tests' } else { 'KeyboardChatterBlocker.Program' }
$kind = if ($Test) { [Microsoft.CodeAnalysis.OutputKind]::ConsoleApplication } else { [Microsoft.CodeAnalysis.OutputKind]::WindowsApplication }
$options = [Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new($kind).WithMainTypeName($main).WithOptimizationLevel([Microsoft.CodeAnalysis.OptimizationLevel]::Release).WithDeterministic($true)
$compilation = [Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create($name, $trees, $refs, $options)
$resources = [Collections.Generic.List[Microsoft.CodeAnalysis.ResourceDescription]]::new()
foreach ($resource in @($project.Project.ItemGroup.EmbeddedResource)) {
    $resourcePath = Join-Path $source $resource.Include
    $provider = [Func[IO.Stream]]({ [IO.File]::OpenRead($resourcePath) }.GetNewClosure())
    $resources.Add([Microsoft.CodeAnalysis.ResourceDescription]::new($resource.LogicalName, $provider, $true))
}
$exe = Join-Path $output ($name + '.exe')
$stream = [IO.File]::Create($exe)
$icon = [IO.File]::OpenRead((Join-Path $source 'keyboard.ico'))
$manifest = [IO.File]::OpenRead((Join-Path $source 'app.manifest'))
$win32 = $compilation.CreateDefaultWin32Resources($true, $false, $manifest, $icon)
try { $result = $compilation.Emit($stream, $null, $null, $win32, $resources, $null, [Threading.CancellationToken]::None) }
finally { $stream.Dispose(); $icon.Dispose(); $manifest.Dispose(); $win32.Dispose() }
foreach ($diagnostic in $result.Diagnostics) { if ($diagnostic.Severity -ne 'Hidden') { Write-Output $diagnostic.ToString() } }
if (!$result.Success) { throw 'Compilation failed.' }
Copy-Item -LiteralPath (Join-Path $source 'App.config') -Destination ($exe + '.config') -Force
$fingerprint = Get-SourceFingerprint $root
$metadata = [ordered]@{
    Version = (Get-Content -Raw (Join-Path $root 'VERSION')).Trim()
    Binary = $name + '.exe'
    BinarySha256 = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash.ToLowerInvariant()
    BinaryMd5 = (Get-FileHash -LiteralPath $exe -Algorithm MD5).Hash.ToLowerInvariant()
    SourceTreeSha256 = $fingerprint.Sha256
    Deterministic = $true
    PowerShell = $PSVersionTable.PSVersion.ToString()
    OperatingSystem = [Runtime.InteropServices.RuntimeInformation]::OSDescription
    Runtime = [Runtime.InteropServices.RuntimeInformation]::FrameworkDescription
    Compiler = @($compilerFiles | ForEach-Object { $path = Join-Path $PSHOME $_; [ordered]@{ Name = $_; Sha256 = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant(); FileVersion = (Get-Item -LiteralPath $path).VersionInfo.FileVersion } })
    References = $referenceInfo
    SourceFiles = $fingerprint.Files
}
Write-ReleaseJson (Join-Path $output 'BUILD-MANIFEST.json') $metadata
Write-Output "Built $exe"
if ($Test) {
    & $exe
    if ($LASTEXITCODE -ne 0) { throw 'Tests failed.' }
}
