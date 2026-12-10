# Levanta Qpique con Docker Compose.
# Si Docker Desktop no está iniciado, lo abre y espera a que esté listo.
#
# Uso:
#   powershell -ExecutionPolicy Bypass -File .\scripts\start-qpique.ps1
#   powershell -ExecutionPolicy Bypass -File .\scripts\start-qpique.ps1 -Build

[CmdletBinding()]
param(
    [switch]$Build
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
Set-Location $projectRoot

function Test-DockerReady {
    try {
        docker info *> $null
        return $LASTEXITCODE -eq 0
    }
    catch {
        return $false
    }
}

function Get-EnvValue {
    param([string]$Key, [string]$Default)

    $envFile = Join-Path $projectRoot '.env'
    if (Test-Path $envFile) {
        $line = Get-Content $envFile |
            Where-Object { $_ -match "^\s*$([regex]::Escape($Key))\s*=" } |
            Select-Object -First 1
        if ($line) {
            return ($line -split '=', 2)[1].Trim()
        }
    }
    return $Default
}

if (-not (Test-DockerReady)) {
    $candidates = @(
        (Join-Path $env:LOCALAPPDATA 'Programs\DockerDesktop\Docker Desktop.exe'),
        (Join-Path $env:ProgramFiles 'Docker\Docker\Docker Desktop.exe')
    )
    $desktop = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1

    if ($desktop) {
        Write-Host 'Iniciando Docker Desktop...'
        Start-Process $desktop | Out-Null
    }

    Write-Host 'Esperando a que Docker esté disponible...'
    $ready = $false
    for ($i = 0; $i -lt 120; $i++) {
        if (Test-DockerReady) { $ready = $true; break }
        Start-Sleep -Seconds 5
    }

    if (-not $ready) {
        throw 'Docker no respondió después de 10 minutos.'
    }
}

$composeArgs = @('compose', 'up', '-d')
if ($Build) { $composeArgs += '--build' }

Write-Host 'Levantando Qpique...'
& docker @composeArgs

if ($LASTEXITCODE -ne 0) {
    # Algunas versiones de Docker Compose devuelven un código distinto de cero
    # aunque los servicios hayan arrancado. Verificamos el estado real.
    $running = @(& docker compose ps --services --filter status=running)
    $allRunning = ($running -contains 'db') -and ($running -contains 'api') -and ($running -contains 'web')
    if (-not $allRunning) {
        throw "docker compose up terminó con código $LASTEXITCODE y los servicios no están corriendo."
    }
    Write-Warning "docker compose devolvió código $LASTEXITCODE, pero los servicios están corriendo."
}

$webPort = Get-EnvValue -Key 'WEB_PORT' -Default '8080'
$apiPort = Get-EnvValue -Key 'API_PORT' -Default '5210'

Write-Host ''
Write-Host 'Qpique está en ejecución.'
if ($webPort -eq '80') {
    Write-Host '  Web:     http://qpique.local  (o http://localhost)'
}
else {
    Write-Host "  Web:     http://qpique.local:$webPort  (o http://localhost:$webPort)"
}
Write-Host "  API:     http://localhost:$apiPort  (Swagger solo si SWAGGER_ENABLED=true)"
