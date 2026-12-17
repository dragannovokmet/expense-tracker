<#
.SYNOPSIS
    Stops the API and the web app started by start-app.ps1.

.DESCRIPTION
    Stops only the two processes (and what they started) whose ids
    start-app.ps1 saved. It never stops other programs on the same ports.
#>
$pidFile = Join-Path $env:TEMP 'expense-tracker-pids.txt'
if (-not (Test-Path $pidFile)) {
    Write-Host 'Nothing to stop: no saved process ids (start-app.ps1 was not used).'
    exit 0
}

foreach ($id in Get-Content $pidFile) {
    if ($id -match '^\d+$' -and (Get-Process -Id $id -ErrorAction SilentlyContinue)) {
        # /T also stops the app process that `dotnet run` started.
        taskkill /PID $id /T /F | Out-Null
    }
}
Remove-Item $pidFile
Write-Host 'Stopped.'
