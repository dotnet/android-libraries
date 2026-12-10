[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent
$installDirectory = Join-Path $repoRoot '.dotnet'
$globalJson = Get-Content (Join-Path $repoRoot 'global.json') -Raw | ConvertFrom-Json
$sdkVersion = $globalJson.sdk.version
if ($sdkVersion -ne $globalJson.tools.dotnet) {
    throw 'global.json sdk.version and tools.dotnet must match.'
}

# Run Arcade's installer in a child process because it exits on completion.
if ($IsWindows) {
    & pwsh -NoProfile -File (Join-Path $PSScriptRoot 'common' 'dotnet-install.ps1') `
        -version $sdkVersion -runtime '' -dotnetPath $installDirectory `
        -RuntimeSourceFeed 'https://ci.dot.net/public'
} else {
    & bash (Join-Path $PSScriptRoot 'common' 'dotnet-install.sh') `
        -version $sdkVersion -runtime sdk -dotnetPath $installDirectory `
        -runtimesourcefeed 'https://ci.dot.net/public'
}
if ($LASTEXITCODE -ne 0) {
    throw "SDK installation failed with exit code $LASTEXITCODE."
}

$dotnet = Join-Path $installDirectory $(if ($IsWindows) { 'dotnet.exe' } else { 'dotnet' })
$env:DOTNET_ROOT = $installDirectory
$env:PATH = "$installDirectory$([IO.Path]::PathSeparator)$env:PATH"
$env:DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE = 'true'
$configFile = Join-Path $repoRoot 'NuGet.config'
$packages = Join-Path $repoRoot 'output' 'provision-dotnet' 'packages'

Push-Location $repoRoot
try {
    & $dotnet restore (Join-Path $PSScriptRoot 'AndroidWorkload.csproj') --packages $packages --configfile $configFile
    if ($LASTEXITCODE -ne 0) {
        throw "Android manifest restore failed with exit code $LASTEXITCODE."
    }

    [xml] $versions = Get-Content (Join-Path $PSScriptRoot 'Versions.props')
    $manifestId = $versions.Project.PropertyGroup.AndroidManifestPackageId.ToLowerInvariant()
    $androidVersion = $versions.Project.PropertyGroup.MicrosoftAndroidVersion
    $manifestData = Join-Path $packages $manifestId $androidVersion 'data'
    if (!(Test-Path (Join-Path $manifestData 'WorkloadManifest.json'))) {
        throw "Android workload manifest was not restored to $manifestData."
    }

    # Install into this SDK's band, even if Android was built for an earlier preview band.
    $sdkMatch = [regex]::Match($sdkVersion, '^(\d+\.\d+\.)(\d+)(-[a-z]+\.\d+)?')
    if (!$sdkMatch.Success) {
        throw "Cannot determine the workload feature band for SDK $sdkVersion."
    }
    $band = $sdkMatch.Groups[1].Value + ([math]::Floor([int]$sdkMatch.Groups[2].Value / 100) * 100) + $sdkMatch.Groups[3].Value
    $manifestDirectory = Join-Path $installDirectory 'sdk-manifests' $band 'microsoft.net.sdk.android'
    # A bundled versioned manifest takes precedence over an unversioned replacement.
    if (Test-Path $manifestDirectory) {
        Remove-Item -LiteralPath $manifestDirectory -Recurse -Force
    }
    New-Item -ItemType Directory -Path $manifestDirectory -Force | Out-Null
    Copy-Item (Join-Path $manifestData '*') $manifestDirectory -Recurse -Force

    & $dotnet workload install android --skip-manifest-update --skip-sign-check --configfile $configFile
    if ($LASTEXITCODE -ne 0) {
        throw "Android workload installation failed with exit code $LASTEXITCODE."
    }
    $workloads = & $dotnet workload list
    if ($LASTEXITCODE -ne 0) {
        throw "Cannot list installed workloads (exit code $LASTEXITCODE)."
    }
    $workloads | Write-Host
    $installed = [regex]::Match(($workloads -join "`n"), '(?m)^\s*android\s+([^/\s]+)')
    if (!$installed.Success -or $installed.Groups[1].Value -ne $androidVersion) {
        throw "Expected Android workload $androidVersion; the installed workload does not match."
    }
} finally {
    Pop-Location
}

if ($env:TF_BUILD -eq 'True') {
    Write-Host "##vso[task.prependpath]$installDirectory"
    Write-Host "##vso[task.setvariable variable=DOTNET_ROOT]$installDirectory"
}
if ($env:GITHUB_PATH) {
    Add-Content $env:GITHUB_PATH $installDirectory
    Add-Content $env:GITHUB_ENV "DOTNET_ROOT=$installDirectory"
}
