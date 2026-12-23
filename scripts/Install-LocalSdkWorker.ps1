# Run from the Logix Toolbox Start Menu entry on a licensed engineering workstation.
# Requires locally installed Rockwell Logix Designer SDK packages and .NET 10 SDK.
# Builds the worker on THIS computer. No Git or source checkout is needed.
$ErrorActionPreference = 'Stop'
try {
    $repoRoot = Split-Path -Parent $PSScriptRoot
    $project = Join-Path $repoRoot 'src\LogixToolbox.SdkWorker\LogixToolbox.SdkWorker.csproj'
    if (-not (Test-Path $project)) {
        $project = Join-Path $PSScriptRoot 'LogixToolbox.SdkWorker\LogixToolbox.SdkWorker.csproj'
    }
    if (-not (Test-Path $project)) {
        throw "SDK worker source not found in the installed application. Repair or reinstall Logix Toolbox."
    }
    $sdkNuget = 'C:\Users\Public\Documents\Studio 5000\Logix Designer SDK\dotnet'
    if (-not (Test-Path $sdkNuget)) {
        throw "Rockwell SDK package directory not found: $sdkNuget. Install a licensed Rockwell Logix Designer SDK. This installer does not include proprietary Rockwell packages."
    }
    $dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
    if (-not $dotnet) {
        throw ".NET 10 SDK is required to compile the local licensed adapter. Install the SDK from https://dotnet.microsoft.com/download/dotnet/10."
    }
    $sdkVersions = & dotnet --list-sdks
    if ($LASTEXITCODE -ne 0 -or -not ($sdkVersions | Where-Object { $_ -match '^10[.]' })) {
        throw ".NET 10 SDK is required (not merely the .NET runtime). Install it from https://dotnet.microsoft.com/download/dotnet/10."
    }
    $destination = Join-Path $env:LOCALAPPDATA 'LogixToolbox\SdkWorker'
    New-Item -ItemType Directory -Force -Path $destination | Out-Null
    Write-Host 'Restoring the SDK worker using local Rockwell packages...'
    & dotnet restore $project -r win-x64 -p:SelfContained=true --source $sdkNuget --source 'https://api.nuget.org/v3/index.json'
    if ($LASTEXITCODE -ne 0) { throw "SDK restore failed. Check the locally installed Rockwell SDK and package version." }
    Write-Host 'Building locally licensed SDK integration...'
    & dotnet publish $project -c Release -r win-x64 --self-contained true --no-restore -p:PublishSingleFile=true -p:PublishTrimmed=false -o $destination
    if ($LASTEXITCODE -ne 0) { throw "SDK worker compilation failed. Check Rockwell SDK API compatibility and packages." }
    $worker = Join-Path $destination 'LogixToolbox.SdkWorker.exe'
    if (-not (Test-Path $worker)) { throw 'Worker executable was not generated.' }
    Write-Host ''
    Write-Host "SDK worker installed: $worker" -ForegroundColor Green
    Write-Host 'Restart Logix Toolbox to detect the worker.'
    Write-Host 'Actual ACD conversion still requires compatible Logix Designer versions and SDK licensing.'
}
catch {
    Write-Host ''
    Write-Host "SDK setup failed: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}
