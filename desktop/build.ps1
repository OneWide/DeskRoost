[CmdletBinding()]
param([string]$OutputRoot = (Join-Path $PSScriptRoot 'release'), [switch]$Tests, [switch]$KeepPlugin, [switch]$OfflineTests)
$ErrorActionPreference = 'Stop'
$target = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputRoot)
[void][IO.Directory]::CreateDirectory($target)
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if(-not (Test-Path -LiteralPath $compiler)){$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'}
$opts = @('/nologo','/unsafe+','/optimize+','/langversion:5','/codepage:65001','/platform:anycpu','/reference:System.Windows.Forms.dll','/reference:System.Drawing.dll','/reference:System.Web.Extensions.dll')
$opts += '/win32manifest:'+(Join-Path $PSScriptRoot 'app.manifest')
$opts += '/win32icon:'+(Join-Path $PSScriptRoot 'assets\Lighthouse.ico')
foreach ($asset in (Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'assets') -File)) {
    if($asset.Extension -in @('.txt','.png')){$opts += '/resource:' + $asset.FullName + ',' + $asset.Name}
}
foreach($src in 'Identity','Ui','Partners','PartnerProgress','Activity','History','TurnReader','TaskHosts','TaskFeed','DshZstd','DshReader','DshFeed','AntigravityIndex','AntigravityHistory','AntigravityReader','AntigravityFeed','CommunityFeed','Roster','CastDialog','hook\FileTypes','Local','Scene','Moments','Desktop','ConnectDialog','GrowthDialog'){
    $opts += Join-Path $PSScriptRoot ($src+'.cs')
}
$desktopExe = Join-Path $target 'DeskRoost.exe'
& $compiler /target:winexe ("/out:" + $desktopExe) @opts (Join-Path $PSScriptRoot 'Program.cs')
if($LASTEXITCODE -ne 0){throw 'Desktop compile failed'}
$vendor = Join-Path $target 'vendor\zstd'
[void][IO.Directory]::CreateDirectory($vendor)
foreach($asset in 'libzstd.dll','LICENSE','NOTICE.txt'){
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot "vendor\zstd\$asset") -Destination $vendor -Force
}
$examples=Join-Path $target 'Community'
[void][IO.Directory]::CreateDirectory($examples)
foreach($asset in 'emit.py','README.md'){
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot "Community\$asset") -Destination $examples -Force
}
if(-not $KeepPlugin){ & (Join-Path $PSScriptRoot 'hook\build.ps1') -OutputRoot (Join-Path $target 'CodexPlugin') }
if(Test-Path -LiteralPath (Join-Path $PSScriptRoot 'README.md')){ Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'README.md') -Destination (Join-Path $target 'README.md') -Force }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'README.en.md') -Destination $target -Force
if($Tests -or $OfflineTests){
    & (Join-Path $PSScriptRoot 'hook\check.ps1') -OutputRoot (Join-Path $target 'CodexPlugin')
    $testDir = Join-Path $PSScriptRoot 'tests'
    # Keep test executables and generated sample pictures out of the source
    # tree and the distributable. Use the same library layout as DeskRoost.
    $testOutput = Join-Path $PSScriptRoot '.checks'
    $runtime = Join-Path $testOutput 'vendor\zstd'
    [void][IO.Directory]::CreateDirectory($runtime)
    foreach($asset in 'libzstd.dll','LICENSE','NOTICE.txt'){
        Copy-Item -LiteralPath (Join-Path $vendor $asset) -Destination $runtime -Force
    }
    $checks=@('ActivityTests','HistoryTests','GrowthTests','TurnReaderTests','PresenceTests','DshZstdTests','CodexSubmissionTests','DshReaderTests','AntigravityIndexTests','AntigravityReaderTests','AntigravityFeedTests','RosterTests','CommunityFeedTests','DuoSceneTests','PartnerStatsTests','PartnerSceneTests','PartnerProgressTests','AwardTests','LanguageTests')
    if($Tests){$checks+=@('HostExitTests','SharedHostTests','SharedActivityTests','WindowTests','CastDialogTests')}
    foreach($name in $checks){
        $binary=Join-Path $testOutput ($name+'.exe')
        & $compiler /target:exe ("/out:"+$binary) @opts (Join-Path $testDir ($name+'.cs'))
        if($LASTEXITCODE -ne 0){throw 'Test compile failed'}
        & $binary $target
        if($LASTEXITCODE -ne 0){throw "Failed $name"}
    }
}
Write-Host $desktopExe
