[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$OutputRoot)
$ErrorActionPreference = 'Stop'
$target = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputRoot)
$binaryRoot = Join-Path $target 'plugins\lighthouse'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (-not (Test-Path -LiteralPath (Join-Path $framework 'csc.exe'))) {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
}
foreach ($dir in @('.agents\plugins','plugins\lighthouse\.codex-plugin','plugins\lighthouse\hooks')) {
    [void][System.IO.Directory]::CreateDirectory((Join-Path $target $dir))
}
function Write-LighthouseJson([string]$Path, $Data) {
    $json = $Data | ConvertTo-Json -Depth 12
    [System.IO.File]::WriteAllText($Path, $json, [System.Text.UTF8Encoding]::new($false))
}
$binary = Join-Path $binaryRoot 'SceneTableHook.exe'
& (Join-Path $framework 'csc.exe') /nologo /target:winexe /optimize+ /platform:anycpu /langversion:5 "/out:$binary" /reference:System.Web.Extensions.dll (Join-Path $PSScriptRoot '..\Identity.cs') (Join-Path $PSScriptRoot 'Hook.cs') (Join-Path $PSScriptRoot 'FileTypes.cs')
if ($LASTEXITCODE -ne 0) { throw 'SceneTableHook compilation failed.' }
Write-LighthouseJson (Join-Path $target '.agents\plugins\marketplace.json') ([ordered]@{
    name = 'scenetable-desktop'
    interface = @{displayName = 'DeskRoost'}
    plugins = @([ordered]@{
        name = 'lighthouse'
        source = @{source = 'local'; path = './plugins/lighthouse'}
        policy = @{installation = 'AVAILABLE'; authentication = 'ON_INSTALL'}
        category = 'Productivity'
    })
})
Write-LighthouseJson (Join-Path $binaryRoot '.codex-plugin\plugin.json') ([ordered]@{
    name = 'lighthouse'
    version = '0.3.0'
    description = 'Connect Codex to DeskRoost on Windows. Sends activity and recognized item types to a local named pipe.'
})
# No raw path is interpolated into shell code. Use a literal command valid under
# both powershell and cmd, with PLUGIN_ROOT taken from the plugin environment.
$command = 'powershell.exe -NoLogo -NoProfile -NonInteractive -Command "& ([IO.Path]::Combine([Environment]::GetEnvironmentVariable(''PLUGIN_ROOT''),''SceneTableHook.exe''))"'
$events = [ordered]@{}
foreach ($event in @('UserPromptSubmit','PreToolUse','PermissionRequest','PostToolUse','PostModelRequest','Stop','Interrupt')) {
    $events[$event] = @(@{hooks = @([ordered]@{type='command'; command=$command; async=$true; timeout=3})})
}
Write-LighthouseJson (Join-Path $binaryRoot 'hooks\hooks.json') @{hooks=$events}
