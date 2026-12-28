$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    dotnet restore GameVault.slnx
    if ($LASTEXITCODE -ne 0) { throw 'Restore failed' }
    dotnet build GameVault.slnx -c Release --no-restore
    if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
    dotnet test GameVault.slnx -c Release --no-build
    if ($LASTEXITCODE -ne 0) { throw 'Tests failed' }
} finally {
    Pop-Location
}
