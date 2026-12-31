# Publishes a self-contained Windows x64 build to .\dist
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue) -or -not ((dotnet --list-sdks) -match '^10\.')) {
    Write-Host "The .NET 10 SDK is required (not Visual Studio). Install it with:" -ForegroundColor Yellow
    Write-Host "  winget install Microsoft.DotNet.SDK.10"
    Write-Host "Then open a new PowerShell window and run this script again."
    exit 1
}

dotnet publish src/FrostClient/FrostClient.csproj -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o dist
if ($LASTEXITCODE -ne 0) { Write-Host "Build failed." -ForegroundColor Red; exit $LASTEXITCODE }
if (-not (Test-Path dist/FrostClient.exe)) { Write-Host "No EXE was produced." -ForegroundColor Red; exit 1 }
Write-Host "Built: $PSScriptRoot\dist\FrostClient.exe" -ForegroundColor Green
