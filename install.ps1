$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"
[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12

$repository = "devsamuca/barry"
$asset = "barry-win-x64.zip"
$installDir = if ($env:BARRY_INSTALL_DIR) { $env:BARRY_INSTALL_DIR } else { Join-Path $env:LOCALAPPDATA "Programs\barry" }
$url = "https://github.com/$repository/releases/latest/download/$asset"
$zip = Join-Path ([IO.Path]::GetTempPath()) "barry-$([Guid]::NewGuid().ToString('N')).zip"

Write-Host "Downloading $url"
try {
    Invoke-WebRequest -Uri $url -OutFile $zip -UseBasicParsing
    New-Item -ItemType Directory -Force -Path $installDir | Out-Null
    Expand-Archive -Path $zip -DestinationPath $installDir -Force
}
catch {
    Write-Host "Installation failed: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host "If barry is running, close it and try again."
    exit 1
}
finally {
    Remove-Item $zip -Force -ErrorAction SilentlyContinue
}

$userPath = [Environment]::GetEnvironmentVariable("Path", "User")
$entries = @($userPath -split ";" | Where-Object { $_ -ne "" })
if ($entries -notcontains $installDir) {
    [Environment]::SetEnvironmentVariable("Path", (($entries + $installDir) -join ";"), "User")
    Write-Host "Added $installDir to your user PATH."
}

if (($env:Path -split ";") -notcontains $installDir) {
    $env:Path = "$env:Path;$installDir"
}

Write-Host "Installed $(& (Join-Path $installDir 'barry.exe') --version) to $installDir" -ForegroundColor Green
Write-Host "Run 'barry help' to get started. Terminals that were already open need to be restarted."
