[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$OutputRoot)
$ErrorActionPreference = 'Stop'
$root = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputRoot)
$test = Join-Path $PSScriptRoot ("Verify-" + [Guid]::NewGuid().ToString("N") + ".exe")
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
try {
    & $compiler /target:exe /nologo /reference:System.Web.Extensions.dll "/out:$test" (Join-Path $PSScriptRoot 'Check.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Failed to compile the hook checks.' }
    & $test $root
    if ($LASTEXITCODE -ne 0) { throw 'Hook checks failed.' }
} finally {
    if (Test-Path -LiteralPath $test) { Remove-Item -LiteralPath $test -Force }
}
