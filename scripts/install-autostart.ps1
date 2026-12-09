# Registra una tarea de Windows para levantar Qpique al iniciar sesión.
#
# Uso (una sola vez):
#   powershell -ExecutionPolicy Bypass -File .\scripts\install-autostart.ps1
#
# Para quitarla:
#   Unregister-ScheduledTask -TaskName 'Qpique Docker' -Confirm:$false

[CmdletBinding()]
param(
    [string]$TaskName = 'Qpique Docker',
    [int]$DelaySeconds = 30
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$startScript = Join-Path $projectRoot 'scripts\start-qpique.ps1'

if (-not (Test-Path $startScript)) {
    throw "No se encontró el script de arranque: $startScript"
}

$currentUser = [System.Security.Principal.WindowsIdentity]::GetCurrent().Name

$action = New-ScheduledTaskAction `
    -Execute 'powershell.exe' `
    -Argument "-NoProfile -ExecutionPolicy Bypass -File `"$startScript`""

$trigger = New-ScheduledTaskTrigger -AtLogOn -User $currentUser
try {
    # Da tiempo a que el escritorio y la red estén listos.
    $trigger.Delay = "PT${DelaySeconds}S"
}
catch {
    Write-Warning 'No se pudo configurar el retraso del inicio; se ejecutará apenas inicie sesión.'
}

$settings = New-ScheduledTaskSettingsSet `
    -AllowStartIfOnBatteries `
    -DontStopIfGoingOnBatteries `
    -StartWhenAvailable `
    -ExecutionTimeLimit (New-TimeSpan -Minutes 15)

$principal = New-ScheduledTaskPrincipal `
    -UserId $currentUser `
    -LogonType Interactive `
    -RunLevel Limited

Register-ScheduledTask `
    -TaskName $TaskName `
    -Action $action `
    -Trigger $trigger `
    -Settings $settings `
    -Principal $principal `
    -Force | Out-Null

Write-Host "Tarea '$TaskName' registrada para el usuario $currentUser."
Write-Host 'Qpique se levantará automáticamente la próxima vez que inicies sesión.'
Write-Host ''
Write-Host "Para probarla ahora: Start-ScheduledTask -TaskName '$TaskName'"
