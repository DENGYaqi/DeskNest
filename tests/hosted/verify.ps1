$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:DESKNEST_TEST_MACHINE -ne 'github-hosted' -or
    $env:GITHUB_REPOSITORY_ID -ne '1495799579' -or $env:GITHUB_REF -ne 'refs/heads/main') {
    throw 'This test is only for the upstream disposable Windows runner.'
}
$msi = (Resolve-Path -LiteralPath 'out\DeskNest-Setup.msi').Path
$exe = Join-Path $env:LOCALAPPDATA 'DeskNestApp\DeskNest.exe'
$link = Join-Path ([Environment]::GetFolderPath('Programs')) 'DeskNest.lnk'
if ((Test-Path -LiteralPath $exe) -or (Test-Path -LiteralPath $link)) { throw 'Requires a clean VM.' }
function Invoke-DeskNestInstaller([string]$operation) {
    $proc = Start-Process -FilePath "$env:WINDIR\System32\msiexec.exe" -WindowStyle Hidden -Wait -PassThru -ArgumentList @(
        $operation, ('"'+$msi+'"'), '/qn', '/norestart')
    if ($proc.ExitCode -ne 0) { throw "MSI $operation failed with code $($proc.ExitCode)." }
}
Invoke-DeskNestInstaller '/i'
try {
    if (!(Test-Path -LiteralPath $link)) { throw 'Missing Start menu shortcut.' }
    if ((Get-FileHash -LiteralPath $exe).Hash -ne (Get-FileHash -LiteralPath out\DeskNest.exe).Hash) {
        throw 'Installed payload mismatch.'
    }
    if (Test-Path -LiteralPath (Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'DeskNest.lnk')) {
        throw 'Unwanted desktop shortcut.'
    }
    Write-Host 'MSI: installed for current user, EXE verified, Start menu entry present.'
} finally {
    Invoke-DeskNestInstaller '/x'
}
if ((Test-Path -LiteralPath $exe) -or (Test-Path -LiteralPath $link)) { throw 'Incomplete uninstall.' }
Write-Host 'MSI: app and shortcut removed.'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$sources = @(Get-ChildItem -LiteralPath src -Filter '*.cs' | Select-Object -ExpandProperty FullName)
& $compiler /nologo /platform:x64 /codepage:65001 /main:DeskNest.ExplorerCheck /win32manifest:src\app.manifest /out:out\ExplorerCheck.exe /reference:System.dll,System.Core.dll,System.Windows.Forms.dll,System.Drawing.dll,System.Web.Extensions.dll,Microsoft.CSharp.dll @sources tests\hosted\ExplorerCheck.cs
if ($LASTEXITCODE) { throw 'Explorer check compilation failed.' }
& .\out\ExplorerCheck.exe
if ($LASTEXITCODE) { throw 'Explorer check failed.' }
