<#
.SYNOPSIS
  Builds the Synex installer and update packages into .\releases (Windows only).
.EXAMPLE
  .\scripts\build-release.ps1 -Version 1.0.0 -ServerUrl https://synex.example.ir -DownloadPrevious
.NOTES
  Secrets are read from parameters or environment variables; never commit them.
#>
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^\d+\.\d+\.\d+$')]
    [string]$Version,

    [string]$ServerUrl = $env:SYNEX_SERVER_URL,
    [string]$GoogleClientId = $env:SYNEX_GOOGLE_CLIENT_ID,
    [string]$GoogleClientSecret = $env:SYNEX_GOOGLE_CLIENT_SECRET,

    [ValidatePattern('^[A-Za-z0-9-]+$')]
    [string]$Channel = 'win',

    # Passed to signtool.exe through "vpk pack --signParams"; empty means unsigned.
    [string]$SignParams = $env:VPK_SIGN_PARAMS,

    # Fetches the published release first, so a delta package can be made.
    [switch]$DownloadPrevious,

    # Only for test builds: keeps the placeholder server address.
    [switch]$AllowPlaceholderServer
)

$ErrorActionPreference = 'Stop'

# Must match the Velopack package version in Synex.Client.csproj.
$vpkVersion = '1.2.161'

function Invoke-Checked([string]$Command, [string[]]$Arguments) {
    & $Command @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Command failed with exit code $LASTEXITCODE." }
}

if (-not $ServerUrl -and -not $AllowPlaceholderServer) {
    throw 'Set -ServerUrl (or SYNEX_SERVER_URL) to the production HTTPS address.'
}
if ($ServerUrl -and $ServerUrl -notmatch '^https://') {
    throw 'A release must use an HTTPS server address.'
}

$root = Split-Path $PSScriptRoot -Parent
$publishDir = Join-Path $root 'publish\client'
$releaseDir = Join-Path $root 'releases'
$toolDir = Join-Path $root 'publish\tools'

if (-not (Test-Path (Join-Path $root 'data\keys\definitions.public.pem'))) {
    Write-Warning 'No definition public key (docs/ASSETS.md): this build will not update game definitions.'
}
if (-not $SignParams) {
    Write-Warning 'Unsigned build: Windows SmartScreen will warn users.'
}

# Start clean, so no file of an earlier build slips into the package.
if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }

# Environment variables become MSBuild properties without appearing on a command line.
$env:SynexServerUrl = $ServerUrl
$env:SynexGoogleClientId = $GoogleClientId
$env:SynexGoogleClientSecret = $GoogleClientSecret
try {
    Invoke-Checked 'dotnet' @(
        'publish', (Join-Path $root 'src\Synex.Client\Synex.Client.csproj'),
        '-c', 'Release', '-r', 'win-x64', '--self-contained', 'true',
        "-p:Version=$Version", '-o', $publishDir)
}
finally {
    Remove-Item Env:SynexServerUrl, Env:SynexGoogleClientId, Env:SynexGoogleClientSecret -ErrorAction SilentlyContinue
}

$vpk = Join-Path $toolDir 'vpk.exe'
if (-not (Test-Path $vpk)) {
    Invoke-Checked 'dotnet' @('tool', 'install', 'vpk', '--version', $vpkVersion, '--tool-path', $toolDir)
}

if ($DownloadPrevious -and $ServerUrl) {
    # VERIFY: untried against a real server. Without a previous release only a full package is made.
    & $vpk download http --url "$($ServerUrl.TrimEnd('/'))/updates" --channel $Channel --outputDir $releaseDir
    if ($LASTEXITCODE -ne 0) { Write-Warning 'No previous release downloaded; no delta package.' }
}

$pack = @(
    'pack',
    '--packId', 'Synex',
    '--packVersion', $Version,
    '--packDir', $publishDir,
    '--mainExe', 'Synex.exe',
    '--packTitle', 'Synex',
    '--packAuthors', 'Synex',
    '--runtime', 'win-x64',
    '--channel', $Channel,
    '--outputDir', $releaseDir)

# VERIFY: after the title change an update may rename or duplicate the old shortcut.
$icon = Join-Path $root 'src\Synex.Client\Assets\synex.ico'
if (Test-Path $icon) { $pack += @('--icon', $icon) }
if ($SignParams) { $pack += @('--signParams', $SignParams) }

Invoke-Checked $vpk $pack

Write-Host "Release $Version ($Channel) is in $releaseDir"
Get-ChildItem $releaseDir | Format-Table Name, Length -AutoSize
