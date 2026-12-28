<#
.SYNOPSIS
  Copies a built release to the server's Updates:Directory over SSH (scp).
.EXAMPLE
  .\scripts\publish-updates.ps1 -Destination deploy@server:/var/lib/synex/updates
.NOTES
  Feed files go last, so clients never see a release whose package is missing.
#>
param(
    [Parameter(Mandatory)]
    [string]$Destination,

    [string]$ReleaseDir = (Join-Path (Split-Path $PSScriptRoot -Parent) 'releases')
)

$ErrorActionPreference = 'Stop'

$files = Get-ChildItem $ReleaseDir -File
if (-not $files) { throw "No release files in $ReleaseDir." }

$isFeed = { $_.Name -match '^((releases|assets)\..+\.json|RELEASES(-.+)?)$' }
$packages = @($files | Where-Object { -not (& $isFeed) })
$feeds = @($files | Where-Object $isFeed)

foreach ($file in $packages + $feeds) {
    Write-Host "Uploading $($file.Name)"
    scp $file.FullName "$($Destination.TrimEnd('/'))/"
    if ($LASTEXITCODE -ne 0) { throw "Upload of $($file.Name) failed." }
}
