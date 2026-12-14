[CmdletBinding()]
param([switch]$Test)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { throw 'Windows x64 and .NET Framework 4.8 required.' }
Push-Location -LiteralPath $root
try {
    New-Item -ItemType Directory -Force -Path out | Out-Null
    $sources = @(Get-ChildItem -LiteralPath src -Filter '*.cs' | Select-Object -ExpandProperty FullName)
    $options = @('/nologo','/platform:x64','/optimize+','/codepage:65001','/warnaserror+',
        '/win32manifest:src\app.manifest','/win32icon:assets\logo\DeskNest.ico',
        '/resource:LICENSE,LICENSE','/resource:NOTICE,NOTICE',
        '/reference:System.dll,System.Core.dll,System.Windows.Forms.dll,System.Drawing.dll,System.Web.Extensions.dll,Microsoft.CSharp.dll')
    & $compiler @options /target:winexe /out:out\DeskNest.exe @sources
    if ($LASTEXITCODE) { throw 'DeskNest compilation failed.' }
    if ($Test) {
        $tests = @(Get-ChildItem -LiteralPath tests -Filter '*.cs' | Select-Object -ExpandProperty FullName)
        & $compiler @options /target:exe /define:SIMULATION /main:DeskNest.SelfChecks /out:out\Checks.exe @sources @tests
        if ($LASTEXITCODE) { throw 'Test compilation failed.' }
        $dir = Join-Path $root ('out\checks-' + [Guid]::NewGuid().ToString('N'))
        & .\out\Checks.exe $dir
        if ($LASTEXITCODE) { throw 'Simulation failed.' }
        Write-Host "Simulation output: $dir"
    }
} finally {
    Pop-Location
}
