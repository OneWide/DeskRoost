#Requires -Version 5.1
[CmdletBinding()]
param(
    [string]$ReleaseRoot = (Join-Path $PSScriptRoot '..\desktop\release'),
    [string]$OutputRoot = (Join-Path $PSScriptRoot '..\artifacts')
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
$repo = [IO.Path]::GetDirectoryName($PSScriptRoot)
$ReleaseRoot = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($ReleaseRoot)
$OutputRoot = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputRoot)

# Check each component before walking into it, including the output directory.
function Assert-PackagePath([string]$Path, [switch]$AllowMissing) {
    if ($Path -notmatch '^[A-Za-z]:\\' -or $Path.Substring(2).Contains(':')) {
        throw "Expected a local drive path: $Path"
    }
    $current = [IO.Path]::GetPathRoot($Path)
    foreach ($part in $Path.Substring($current.Length).Split('\')) {
        if (!$part) { continue }
        $current = [IO.Path]::Combine($current, $part)
        try { $attributes = [IO.File]::GetAttributes($current) }
        catch [IO.FileNotFoundException], [IO.DirectoryNotFoundException] {
            if ($AllowMissing) { return }
            throw
        }
        if ($attributes -band [IO.FileAttributes]::ReparsePoint) {
            throw "Reparse points are not allowed: $current"
        }
    }
}

Assert-PackagePath $repo
Assert-PackagePath $ReleaseRoot
Assert-PackagePath $OutputRoot -AllowMissing
$program = Join-Path $repo 'desktop\Program.cs'
$exe = Join-Path $ReleaseRoot 'DeskRoost.exe'
Assert-PackagePath $program
Assert-PackagePath $exe
$pattern = '(?m)^\s*\[assembly\s*:\s*AssemblyVersion\s*\(\s*"(\d+\.\d+\.\d+(?:\.\d+)?)"\s*\)\s*\]'
$versions = [regex]::Matches([IO.File]::ReadAllText($program), $pattern)
if ($versions.Count -ne 1) { throw 'Expected one numeric AssemblyVersion in desktop/Program.cs.' }
$declared = [version]$versions[0].Groups[1].Value
$version = $declared.ToString(3)
if ($declared.Revision -lt 0) { $declared = [version]"$version.0" }
if ($declared.Build -eq 0 -and $declared.Revision -eq 0) { $version = $declared.ToString(2) }
if ([Reflection.AssemblyName]::GetAssemblyName($exe).Version -ne $declared) {
    throw "DeskRoost.exe does not match AssemblyVersion $declared. Rebuild the release first."
}

$shared = @(
    'README.md', 'README.en.md', 'Community/README.md', 'Community/emit.py',
    'vendor/zstd/libzstd.dll', 'vendor/zstd/LICENSE', 'vendor/zstd/NOTICE.txt'
)
$windows = $shared + @(
    'DeskRoost.exe',
    'CodexPlugin/.agents/plugins/marketplace.json',
    'CodexPlugin/plugins/lighthouse/.codex-plugin/plugin.json',
    'CodexPlugin/plugins/lighthouse/SceneTableHook.exe',
    'CodexPlugin/plugins/lighthouse/hooks/hooks.json'
)
$source = @(
    'README.md', 'README.zh-CN.md', 'LICENSE', '.gitignore', 'scripts/pack.ps1', 'scripts/brand.mjs', 'scripts/showcase.mjs', 'scripts/showcase_cards.py',
    'docs/PROJECT.md', 'docs/SOURCES.md',
    'docs/images/wordmark.png', 'docs/images/social.png', 'docs/images/deskroost.gif', 'docs/images/growth.png',
    'docs/images/codex.png', 'docs/images/dsh.png', 'docs/images/antigravity.png',
    'docs/images/Agents.png', 'docs/images/Album.png', 'docs/images/Cast.png',
    'docs/images/companions.png', 'docs/images/Conversation.png', 'docs/images/PartnerMini.png',
    'docs/images/Recovery.png', 'docs/images/Reviving.png', 'docs/images/Awards.png', 'docs/images/lifetime.png',
    'docs/images/showcase-recovery.png', 'docs/images/showcase-modes.png', 'docs/images/showcase-windows.png',
    'docs/images/showcase-recovery-en.png', 'docs/images/showcase-windows-en.png',
    'desktop/BUILD.md', 'desktop/build.ps1', 'desktop/app.manifest',
    'desktop/assets/Items.txt', 'desktop/assets/Partners.txt', 'desktop/assets/Lighthouse.ico',
    'desktop/hook/Check.cs', 'desktop/hook/FileTypes.cs', 'desktop/hook/Hook.cs',
    'desktop/hook/build.ps1', 'desktop/hook/check.ps1'
)
foreach ($file in $shared) { $source += "desktop/$file" }

# Only enumerate the named directory, never its children.
$groups = [ordered]@{
    'desktop' = '.cs'
    'desktop/art' = '.mjs'
    'desktop/art/lib' = '.mjs'
    'desktop/assets' = '.png'
    'desktop/tests' = '.cs'
}
foreach ($folder in $groups.Keys) {
    $dir = Join-Path $repo $folder
    Assert-PackagePath $dir
    $files = @(Get-ChildItem -LiteralPath $dir -Force -File | Where-Object { $_.Extension -eq $groups[$folder] })
    if (!$files.Count) { throw "Missing source files in $folder" }
    foreach ($file in $files) { $source += "$folder/$($file.Name)" }
}

# Both archives are small. Build and check both in memory before creating either file.
function New-PackageBytes([string]$Root, [string[]]$Files, [hashtable]$Overrides = @{}) {
    $buffer = [IO.MemoryStream]::new()
    try {
        $zip = [IO.Compression.ZipArchive]::new($buffer, [IO.Compression.ZipArchiveMode]::Create, $true)
        try {
            foreach ($file in $Files) {
                $path = if ($Overrides.ContainsKey($file)) { $Overrides[$file] } else { Join-Path $Root $file }
                Assert-PackagePath $path
                $entry = $zip.CreateEntry("DeskRoost/$file")
                $stream = $entry.Open()
                try {
                    $inputFile = [IO.File]::OpenRead($path)
                    try { $inputFile.CopyTo($stream) } finally { $inputFile.Dispose() }
                } finally { $stream.Dispose() }
            }
        } finally { $zip.Dispose() }
        $buffer.Position = 0
        $zip = [IO.Compression.ZipArchive]::new($buffer, [IO.Compression.ZipArchiveMode]::Read, $true)
        try {
            if ($zip.Entries.Count -ne $Files.Count) { throw 'Archive entry count mismatch.' }
            foreach ($file in $Files) {
                $entry = $zip.GetEntry("DeskRoost/$file")
                if (!$entry) { throw "Missing archive entry: $file" }
                $stream = $entry.Open()
                try { $actual = (Get-FileHash -InputStream $stream -Algorithm SHA256).Hash }
                finally { $stream.Dispose() }
                $path = if ($Overrides.ContainsKey($file)) { $Overrides[$file] } else { Join-Path $Root $file }
                $expected = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
                if ($actual -ne $expected) { throw "Archive content mismatch: $file" }
            }
        } finally { $zip.Dispose() }
        return ,$buffer.ToArray()
    } finally { $buffer.Dispose() }
}

$licensePath = Join-Path $repo 'LICENSE'
Assert-PackagePath $licensePath
$packages = [ordered]@{
    "DeskRoost-Source-$version.zip" = @{ Root = $repo; Files = $source; Overrides = @{} }
    "DeskRoost-Windows-$version.zip" = @{ Root = $ReleaseRoot; Files = ($windows + 'LICENSE'); Overrides = @{ 'LICENSE' = $licensePath } }
}
foreach ($name in $packages.Keys) {
    $path = Join-Path $OutputRoot $name
    Assert-PackagePath $path -AllowMissing
    if (Test-Path -LiteralPath $path) { throw "Refusing to overwrite $path" }
}
foreach ($package in $packages.Values) {
    $package.Bytes = New-PackageBytes $package.Root ($package.Files | Sort-Object) $package.Overrides
}
[void][IO.Directory]::CreateDirectory($OutputRoot)
Assert-PackagePath $OutputRoot
foreach ($name in $packages.Keys) {
    $path = Join-Path $OutputRoot $name
    $bytes = $packages[$name].Bytes
    $outputFile = [IO.File]::Open($path, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::None)
    try { $outputFile.Write($bytes, 0, $bytes.Length) } finally { $outputFile.Dispose() }
    $hash = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
    Write-Output "SHA256 $hash  $path"
}
