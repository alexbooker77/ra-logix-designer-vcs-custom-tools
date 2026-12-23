# Installs the optional Rockwell SDK worker on THIS licensed engineering workstation.
# The public installer includes this script and the worker's source, not Rockwell binaries.
$ErrorActionPreference = 'Stop'
$configPath = $null

try {
    $repoRoot = Split-Path -Parent $PSScriptRoot
    $project = Join-Path $repoRoot 'src\LogixToolbox.SdkWorker\LogixToolbox.SdkWorker.csproj'
    if (-not (Test-Path -LiteralPath $project)) {
        $project = Join-Path $PSScriptRoot 'LogixToolbox.SdkWorker\LogixToolbox.SdkWorker.csproj'
    }
    if (-not (Test-Path -LiteralPath $project)) {
        throw 'SDK worker source is missing. Repair or reinstall Logix Toolbox.'
    }

    $sdkNuget = 'C:\Users\Public\Documents\Studio 5000\Logix Designer SDK\dotnet'
    if (-not (Test-Path -LiteralPath $sdkNuget -PathType Container)) {
        throw "Rockwell SDK folder is not installed at $sdkNuget. Install the licensed Logix Designer SDK first."
    }

    # Find the actual .nupkg feed rather than assuming an SDK documentation directory
    # is a valid NuGet source. Rockwell normally places the CSClient nupkg here.
    $packages = @(Get-ChildItem -LiteralPath $sdkNuget -Filter 'RockwellAutomation.LogixDesigner.CSClient.*.nupkg' -File -Recurse -ErrorAction Stop)
    if ($packages.Count -eq 0) {
        throw "No RockwellAutomation.LogixDesigner.CSClient.*.nupkg package was found under $sdkNuget. Install the Rockwell Logix Designer SDK C# client component; an SDK folder alone is not enough."
    }
    $sdkFeed = $packages[0].DirectoryName
    Write-Host "Rockwell SDK package: $($packages[0].Name)"
    Write-Host "Rockwell local NuGet feed: $sdkFeed"

    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
        throw '.NET 10 SDK is required for the one-time local SDK worker build. Install it from https://dotnet.microsoft.com/download/dotnet/10.'
    }
    $sdkVersions = @(& dotnet --list-sdks)
    if ($LASTEXITCODE -ne 0 -or -not ($sdkVersions | Where-Object { $_ -match '^10[.]' })) {
        throw '.NET 10 SDK (not just the runtime) is required for this local adapter build.'
    }

    # IMPORTANT: Passing repeated --source flags with a local source first can
    # mistakenly treat https://api.nuget.org/v3/index.json as a LOCAL FILE,
    # resulting in NU1301. Instead, use one explicit per-run NuGet.Config.
    # We do not edit any user's machine-wide or repository NuGet configuration.
    $configPath = Join-Path ([System.IO.Path]::GetTempPath()) ("LogixToolbox-NuGet-" + [guid]::NewGuid().ToString('N') + '.Config')
    $xml = New-Object System.Xml.XmlDocument
    $declaration = $xml.CreateXmlDeclaration('1.0', 'utf-8', $null)
    [void]$xml.AppendChild($declaration)
    $configuration = $xml.CreateElement('configuration')
    [void]$xml.AppendChild($configuration)
    $sources = $xml.CreateElement('packageSources')
    [void]$configuration.AppendChild($sources)
    [void]$sources.AppendChild($xml.CreateElement('clear'))
    foreach ($source in @(
        @{ key = 'rockwell-sdk-local'; value = $sdkFeed },
        @{ key = 'nuget.org'; value = 'https://api.nuget.org/v3/index.json' }
    )) {
        $element = $xml.CreateElement('add')
        $element.SetAttribute('key', $source.key)
        $element.SetAttribute('value', $source.value)
        [void]$sources.AppendChild($element)
    }
    $xml.Save($configPath)

    $destination = Join-Path $env:LOCALAPPDATA 'LogixToolbox\SdkWorker'
    New-Item -ItemType Directory -Force -Path $destination | Out-Null
    Write-Host 'Restoring the SDK worker from a verified local Rockwell feed plus nuget.org...'
    & dotnet restore $project -r win-x64 -p:SelfContained=true --configfile $configPath
    if ($LASTEXITCODE -ne 0) {
        throw 'NuGet restore failed. Check errors ABOVE for network, licensing-independent package version, or SDK installation issues.'
    }
    Write-Host 'Compiling the optional SDK worker on this PC...'
    & dotnet publish $project -c Release -r win-x64 --self-contained true --no-restore -p:PublishSingleFile=true -p:PublishTrimmed=false -o $destination
    if ($LASTEXITCODE -ne 0) {
        throw 'SDK worker compilation failed. Check errors ABOVE for Rockwell SDK version or API compatibility.'
    }

    $worker = Join-Path $destination 'LogixToolbox.SdkWorker.exe'
    if (-not (Test-Path -LiteralPath $worker -PathType Leaf)) {
        throw 'Build returned success but did not produce the SDK worker executable.'
    }
    Write-Host ''
    Write-Host "SDK worker installed: $worker" -ForegroundColor Green
    Write-Host 'Restart Logix Toolbox. ACD conversion additionally requires working Rockwell licensing and a compatible installed Logix Designer.'
}
catch {
    Write-Host ''
    Write-Host "SDK setup failed: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}
finally {
    if ($configPath -and (Test-Path -LiteralPath $configPath)) {
        Remove-Item -LiteralPath $configPath -Force -ErrorAction SilentlyContinue
    }
}
