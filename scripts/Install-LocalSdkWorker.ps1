# Run this script on a Windows engineering workstation that has the licensed
# Rockwell Logix Designer SDK and the .NET 10 SDK installed.
# It builds a PRIVATE local integration worker, not a redistributable SDK binary.
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repoRoot 'src\LogixToolbox.SdkWorker\LogixToolbox.SdkWorker.csproj'
$sdkNuget = 'C:\Users\Public\Documents\Studio 5000\Logix Designer SDK\dotnet'
if (-not (Test-Path $sdkNuget)) {
    throw "Could not find Rockwell SDK package directory: $sdkNuget. Install the licensed Rockwell Logix Designer SDK first."
}
$destination = Join-Path $env:LOCALAPPDATA 'LogixToolbox\SdkWorker'
New-Item -ItemType Directory -Force -Path $destination | Out-Null
dotnet restore $project -r win-x64 -p:SelfContained=true --source $sdkNuget --source 'https://api.nuget.org/v3/index.json'
if ($LASTEXITCODE -ne 0) { throw "SDK restore failed. Check SDK packages and licensing." }
dotnet publish $project -c Release -r win-x64 --self-contained true --no-restore -p:PublishSingleFile=true -p:PublishTrimmed=false -o $destination
if ($LASTEXITCODE -ne 0) { throw "SDK worker build failed." }
Write-Host "SDK worker installed locally at: $destination"
Write-Host "Restart Logix Toolbox, then select ACD to L5X. The worker still requires a functioning licensed Rockwell SDK."
