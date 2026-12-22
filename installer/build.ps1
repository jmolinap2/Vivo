# Publica Vivo autocontenido y genera dist\Vivo-Setup-<versión>.exe
# Requisitos: .NET SDK 10 e Inno Setup 6 (winget install JRSoftware.InnoSetup)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$app = Join-Path $root 'dist\app'
if (Test-Path $app) { Remove-Item $app -Recurse -Force }

dotnet publish (Join-Path $root 'src\Vivo\Vivo.csproj') -c Release -r win-x64 --self-contained -o $app
if ($LASTEXITCODE) { throw 'dotnet publish falló' }

$iscc = @(
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup 6 no está instalado' }

& $iscc (Join-Path $PSScriptRoot 'Vivo.iss')
if ($LASTEXITCODE) { throw 'ISCC falló' }
Get-Item (Join-Path $root 'dist\Vivo-Setup-*.exe') | Select-Object Name, @{n='MB';e={[int]($_.Length/1MB)}}
