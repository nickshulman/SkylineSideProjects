<#
.SYNOPSIS
    Publishes RelEx as static files for any web server.
.DESCRIPTION
    Writes the site to publish\wwwroot (or -Output\wwwroot): copy that folder's contents to the
    server. ProteoWizard.SkylineAlgorithms comes from the feed in NuGet.config, so build Skyline
    first when the package is not yet on nuget.org.
#>
param(
    [string]$Output = (Join-Path $PSScriptRoot 'publish')
)

$ErrorActionPreference = 'Stop'
# dotnet publish leaves the fingerprinted files of earlier builds behind; start empty so the
# folder holds only what this build needs
if (Test-Path $Output) {
    Remove-Item -Recurse -Force $Output
}
dotnet publish (Join-Path $PSScriptRoot 'RelEx.csproj') -c Release -o $Output -nologo
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}
Write-Host "Published to $(Join-Path $Output 'wwwroot')"
