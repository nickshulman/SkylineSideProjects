<#
.SYNOPSIS
Adds a .nupkg to the static NuGet feed in this folder.

.DESCRIPTION
The feed is a NuGet v3 flat container (PackageBaseAddress), which is all that restore needs:
flatcontainer/<id>/index.json lists the versions, and flatcontainer/<id>/<version>/<id>.<version>.nupkg
is the package, all in lower case. index.json points restore at the copy on GitHub, so a package
added here is available to everyone once it is pushed.

A version that is already in the feed is never replaced: anyone who restored it keeps the old copy
in their NuGet cache. Build the package again with a new version instead.

.EXAMPLE
pwsh -File ./nuget/Add-Package.ps1 I:/git_i/sky_skylinealgorithms/pwiz_tools/Skyline/bin/nuget/ProteoWizard.SkylineAlgorithms.26.1.2.338.nupkg
#>
param(
    [Parameter(Mandatory = $true)]
    [string]$Package
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem

$zip = [System.IO.Compression.ZipFile]::OpenRead((Resolve-Path $Package))
try {
    $entry = $zip.Entries | Where-Object { $_.FullName -notmatch '/' -and $_.Name -like '*.nuspec' } | Select-Object -First 1
    $reader = New-Object System.IO.StreamReader($entry.Open())
    [xml]$nuspec = $reader.ReadToEnd()
    $reader.Dispose()
}
finally {
    $zip.Dispose()
}
$id = $nuspec.package.metadata.id.ToLowerInvariant()
$version = $nuspec.package.metadata.version.ToLowerInvariant()

$packageFolder = Join-Path $PSScriptRoot "flatcontainer/$id"
$versionFolder = Join-Path $packageFolder $version
if (Test-Path $versionFolder) {
    throw "$id $version is already in the feed. Build the package with a new version."
}
New-Item -ItemType Directory -Force $versionFolder | Out-Null
Copy-Item $Package (Join-Path $versionFolder "$id.$version.nupkg")

$versions = Get-ChildItem $packageFolder -Directory | ForEach-Object { $_.Name } |
    Sort-Object { [version]($_ -replace '-.*$', '') }
@{ versions = @($versions) } | ConvertTo-Json | Set-Content -NoNewline (Join-Path $packageFolder 'index.json')
Write-Output "Added $id $version. Commit and push nuget/ to publish it."
