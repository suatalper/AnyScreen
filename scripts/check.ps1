$ErrorActionPreference = 'Stop'
$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path

Push-Location $projectRoot
try {
    dotnet build src/AnyScreen.Host/AnyScreen.Host.csproj -c Release --ignore-failed-sources
    if ($LASTEXITCODE -ne 0) { throw 'Windows host build failed.' }

    dotnet build tests/AnyScreen.ProtocolChecks/AnyScreen.ProtocolChecks.csproj -c Release --ignore-failed-sources
    if ($LASTEXITCODE -ne 0) { throw 'Local check build failed.' }

    dotnet run --project tests/AnyScreen.ProtocolChecks/AnyScreen.ProtocolChecks.csproj -c Release --no-build
    if ($LASTEXITCODE -ne 0) { throw 'Local protocol/recovery checks failed.' }

    dotnet run --project src/AnyScreen.Host/AnyScreen.Host.csproj -c Release --no-build -- --capture-check
    if ($LASTEXITCODE -ne 0) { throw 'Desktop capture check failed.' }

    Write-Host 'Local checks passed. Android, FFmpeg and virtual display still require separate validation.'
}
finally { Pop-Location }
