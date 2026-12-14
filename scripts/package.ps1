[CmdletBinding()]
param([string]$WixBin)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$root = Split-Path -Parent $PSScriptRoot
Push-Location -LiteralPath $root
try {
    if (-not (Test-Path -LiteralPath out\DeskNest.exe)) { throw 'Run scripts\build.ps1 -Test first.' }
    if (!$WixBin) {
        $archive = Join-Path $root 'out\wix314-binaries.zip'
        $sha = '6ac824e1642d6f7277d0ed7ea09411a508f6116ba6fae0aa5f2c7daa2ff43d31'
        if (-not (Test-Path -LiteralPath $archive)) {
            Invoke-WebRequest -UseBasicParsing -Uri 'https://github.com/wixtoolset/wix3/releases/download/wix3141rtm/wix314-binaries.zip' -OutFile $archive
        }
        if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne $sha) { throw 'Unexpected WiX archive.' }
        $WixBin = Join-Path $root ('out\wix-' + [Guid]::NewGuid().ToString('N'))
        Expand-Archive -LiteralPath $archive -DestinationPath $WixBin
    }
    $version = (Get-Item -LiteralPath out\DeskNest.exe).VersionInfo.ProductVersion
    if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'Invalid version' }
    & (Join-Path $WixBin 'candle.exe') -nologo -arch x64 "-dVersion=$version" -out out\DeskNest.wixobj installer\DeskNest.wxs
    if ($LASTEXITCODE) { throw 'WiX compilation failed.' }
    # ICE91 describes our intended per-user installation.
    & (Join-Path $WixBin 'light.exe') -nologo -sice:ICE91 -spdb -out out\DeskNest-Setup.msi out\DeskNest.wixobj
    if ($LASTEXITCODE) { throw 'MSI packaging failed.' }
    $lines = foreach ($name in @('DeskNest.exe','DeskNest-Setup.msi')) {
        (Get-FileHash -LiteralPath "out\$name" -Algorithm SHA256).Hash.ToLowerInvariant() + '  ' + $name
    }
    Set-Content -LiteralPath out\SHA256SUMS.txt -Value $lines -Encoding ASCII
    $lines
} finally {
    Pop-Location
}
