param(
    [string]$Destination = (Join-Path $PSScriptRoot 'upstream-windows-driver-samples')
)

$ErrorActionPreference = 'Stop'
if (Test-Path -LiteralPath $Destination) {
    throw "Destination already exists: $Destination. Keep the existing checkout or choose another path."
}

git clone --depth 1 --filter=blob:none --sparse https://github.com/microsoft/Windows-driver-samples.git $Destination
if ($LASTEXITCODE -ne 0) { throw 'Could not clone the Microsoft sample repository.' }

git -C $Destination sparse-checkout set video/IndirectDisplay
if ($LASTEXITCODE -ne 0) { throw 'Could not select video/IndirectDisplay.' }

$commit = git -C $Destination rev-parse HEAD
if ($LASTEXITCODE -ne 0) { throw 'Could not read the upstream commit.' }
$commit | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'UPSTREAM_COMMIT.txt') -Encoding utf8
Write-Host "IddSample ready at: $Destination\video\IndirectDisplay"
Write-Host "Upstream commit: $commit"
Write-Host 'This script did not build or install a driver.'
