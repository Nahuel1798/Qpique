# Configura el nombre http://qpique.local para acceder a Qpique.
#
# En la PC servidor (127.0.0.1 apunta a esta misma maquina):
#   powershell -ExecutionPolicy Bypass -File .\scripts\setup-local-domain.ps1
#
# En otra PC de la red (usa la IP del servidor):
#   powershell -ExecutionPolicy Bypass -File .\scripts\setup-local-domain.ps1 -ServerIP 192.168.1.37
#
# Requiere ejecutarse como Administrador.

[CmdletBinding()]
param(
    [string]$Domain = 'qpique.local',
    [string]$ServerIP = '127.0.0.1',
    [switch]$SkipFirewall
)

$ErrorActionPreference = 'Stop'

$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole(
    [Security.Principal.WindowsBuiltInRole]::Administrator
)
if (-not $isAdmin) {
    throw 'Este script necesita permisos de Administrador. Abri PowerShell como Administrador y volve a ejecutarlo.'
}

$hostsPath = Join-Path $env:SystemRoot 'System32\drivers\etc\hosts'
$content = Get-Content -Path $hostsPath -Raw -ErrorAction SilentlyContinue
$existingPattern = "(?m)^\s*$([regex]::Escape($ServerIP))\s+$([regex]::Escape($Domain))\s*$"

if ($content -match $existingPattern) {
    Write-Host "La entrada ya existe: $ServerIP -> $Domain"
}
else {
    $prefix = if ($content -and -not $content.EndsWith("`n")) { "`r`n" } else { '' }
    Add-Content -Path $hostsPath -Value "$prefix# Qpique`r`n$ServerIP`t$Domain" -Encoding Ascii
    Write-Host "Entrada agregada al archivo hosts: $ServerIP -> $Domain"
}

if (-not $SkipFirewall) {
    $ruleName = 'Qpique Web (HTTP)'
    if (Get-NetFirewallRule -DisplayName $ruleName -ErrorAction SilentlyContinue) {
        Write-Host 'La regla de firewall ya existe.'
    }
    else {
        New-NetFirewallRule -DisplayName $ruleName -Direction Inbound -Protocol TCP -LocalPort 80 -Action Allow -Profile Any | Out-Null
        Write-Host 'Regla de firewall creada para el puerto 80.'
    }
}

Write-Host ''
Write-Host "Listo. Proba: http://$Domain"
