<#
.SYNOPSIS
    Starts the API and the web app for using the app by hand, in one command.

.DESCRIPTION
    Builds the solution, starts the API (http://localhost:5180) and the web app
    (http://localhost:5190) in the background, waits until both answer, and
    remembers their process ids so stop-app.ps1 can stop exactly these two.
    Logs go to the temp folder (expense-tracker-api.log, expense-tracker-web.log).

    By default the API uses the `http` launch profile, which means your own
    database `ExpenseTracker`. Automated tests use `-ApiProfile e2e`
    (database ExpenseTracker_E2E); the README explains the difference.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File scripts/start-app.ps1 -Open
#>
param(
    [string]$ApiProfile = 'http',
    [switch]$NoBuild,
    [switch]$Open
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$pidFile = Join-Path $env:TEMP 'expense-tracker-pids.txt'
$apiUrl = 'http://localhost:5180'
$webUrl = 'http://localhost:5190'

$busy = Get-NetTCPConnection -LocalPort 5180, 5190 -State Listen -ErrorAction SilentlyContinue
if ($busy) {
    Write-Error 'Port 5180 or 5190 is already in use. Run scripts/stop-app.ps1, or stop the other program.'
}

# A running app locks its DLLs, so the build has to come first.
if (-not $NoBuild) {
    Write-Host 'Building...'
    dotnet build $root --nologo -v q
    if ($LASTEXITCODE -ne 0) { Write-Error 'The build failed.' }
}

function Start-Part([string]$project, [string]$launchProfile, [string]$log) {
    $logPath = Join-Path $env:TEMP $log
    Start-Process dotnet -PassThru -WindowStyle Hidden `
        -ArgumentList 'run', '--no-build', '--project', ('"' + (Join-Path $root $project) + '"'), '--launch-profile', $launchProfile `
        -RedirectStandardOutput $logPath -RedirectStandardError ($logPath + '.err')
}

$api = Start-Part 'src/ExpenseTracker.Api' $ApiProfile 'expense-tracker-api.log'
$web = Start-Part 'src/ExpenseTracker.Web' 'http' 'expense-tracker-web.log'
"$($api.Id)`n$($web.Id)" | Set-Content $pidFile

Write-Host 'Waiting for the API and the web app...'
$ready = $false
for ($i = 0; $i -lt 60 -and -not $ready; $i++) {
    Start-Sleep -Seconds 2
    if ($api.HasExited -or $web.HasExited) {
        Write-Warning "A process stopped. See the logs in $env:TEMP (expense-tracker-*.log and .err)."
        exit 1
    }
    try {
        $a = (Invoke-WebRequest "$apiUrl/health" -UseBasicParsing -TimeoutSec 3).StatusCode
        $w = (Invoke-WebRequest $webUrl -UseBasicParsing -TimeoutSec 3).StatusCode
        $ready = ($a -eq 200 -and $w -eq 200)
    } catch { }
}

if (-not $ready) {
    Write-Warning "Not ready after 2 minutes. See the logs in $env:TEMP (expense-tracker-*.log)."
    exit 1
}

Write-Host "Ready. Web app: $webUrl   API: $apiUrl   (API profile: $ApiProfile)"
Write-Host 'Stop it with: powershell -ExecutionPolicy Bypass -File scripts/stop-app.ps1'
if ($Open) { Start-Process $webUrl }
