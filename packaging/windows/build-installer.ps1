<#
.SYNOPSIS
  Builds the Windows installer (Inno Setup) from a self-contained win-x64 publish folder.

.EXAMPLE
  dotnet publish src/ConfigurableReader/ConfigurableReader.csproj -c Release -r win-x64 --self-contained true -o publish
  ./packaging/windows/build-installer.ps1 -PublishDir publish -Version 1.2.0 -OutDir dist

  Uses ISCC.exe from an Inno Setup installation (or the path in $env:ISCC). In CI, where it may be
  missing, pass -InstallInnoSetup to install it with Chocolatey first.
#>
param(
    [Parameter(Mandatory)] [string] $PublishDir,
    [Parameter(Mandatory)] [string] $Version,
    [string] $OutDir = "dist",
    [switch] $InstallInnoSetup
)
$ErrorActionPreference = "Stop"

$iscc = $env:ISCC
if (-not $iscc) {
    $found = Get-ChildItem "C:\Program Files*\Inno Setup*\ISCC.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $found -and $InstallInnoSetup) {
        choco install innosetup --no-progress -y | Out-Host
        $found = Get-ChildItem "C:\Program Files*\Inno Setup*\ISCC.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
    }
    if (-not $found) { throw "Inno Setup (ISCC.exe) not found. Install it from https://jrsoftware.org or set `$env:ISCC." }
    $iscc = $found.FullName
}

$script = Join-Path $PSScriptRoot "ConfigurableReader.iss"
$source = (Resolve-Path $PublishDir).Path
New-Item -ItemType Directory -Force $OutDir | Out-Null
$out = (Resolve-Path $OutDir).Path

& $iscc "/DAppVersion=$($Version.TrimStart('v'))" "/DSourceDir=$source" "/O$out" $script
if ($LASTEXITCODE -ne 0) { throw "ISCC failed with exit code $LASTEXITCODE" }
Get-ChildItem $out -Filter "*.exe" | ForEach-Object { "Built {0} ({1:N1} MB)" -f $_.FullName, ($_.Length / 1MB) }
