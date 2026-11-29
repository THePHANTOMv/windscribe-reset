[CmdletBinding()]
param(
    [switch]$CheckOnly,
    [switch]$NoLaunch,
    [switch]$NoBackup
)

$ErrorActionPreference = 'Continue'
$OutputEncoding = [System.Text.Encoding]::UTF8
[Console]::InputEncoding = [System.Text.Encoding]::UTF8
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
if ([string]::IsNullOrWhiteSpace($ScriptDir)) {
    $ScriptDir = (Get-Location).Path
}

$Candidates = New-Object System.Collections.Generic.List[string]
$runningProc = Get-Process -Name 'Windscribe' -ErrorAction SilentlyContinue | Select-Object -First 1
if ($runningProc -and $runningProc.Path) {
    $Candidates.Add((Split-Path -Parent $runningProc.Path))
}

try {
    $appPathKey = Get-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\Windscribe.exe' -ErrorAction SilentlyContinue
    if ($appPathKey -and $appPathKey.'(default)') {
        $Candidates.Add((Split-Path -Parent $appPathKey.'(default)'.Trim('"')))
    }
} catch {}

$Candidates.Add("C:\Program Files\Windscribe")
$Candidates.Add("C:\Program Files (x86)\Windscribe")
$Candidates.Add("$env:LOCALAPPDATA\Programs\Windscribe")

$WindscribeDir = $null
foreach ($dir in $Candidates) {
    if (-not [string]::IsNullOrWhiteSpace($dir) -and
        (Test-Path (Join-Path $dir "windscribe-cli.exe")) -and
        (Test-Path (Join-Path $dir "Windscribe.exe"))) {
        $WindscribeDir = $dir
        break
    }
}

if (-not $WindscribeDir) {
    Write-Host "[Error] Windscribe not found." -ForegroundColor Red
    exit 1
}

$CliPath = Join-Path $WindscribeDir "windscribe-cli.exe"
$GuiPath = Join-Path $WindscribeDir "Windscribe.exe"
$RegKey = "HKCU\Software\Microsoft\Windows\CurrentVersion\NetControlPort"
$PsRegKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\NetControlPort"
$RepoDir = Join-Path $ScriptDir "vpn-bypass"
$BypassScript = Join-Path $RepoDir "clear-account-record.ps1"

if ($CheckOnly) {
    Write-Host "Path: $WindscribeDir"
    Write-Host "Registry locked: $(Test-Path $PsRegKey)"
    exit 0
}

# 1. Logout
Write-Host "Logging out..."
try {
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = $CliPath
    $psi.Arguments = "logout off"
    $psi.UseShellExecute = $false
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $psi.CreateNoWindow = $true
    $proc = [System.Diagnostics.Process]::Start($psi)
    if (-not $proc.WaitForExit(20000)) {
        try { $proc.Kill() } catch {}
    }
} catch {}
Start-Sleep -Seconds 2

# 2. Close Windscribe cleanly
Write-Host "Closing Windscribe..."
Get-Process -Name 'windscribe-cli' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
$procs = @(Get-Process -Name 'Windscribe' -ErrorAction SilentlyContinue)
if ($procs.Count -gt 0) {
    foreach ($p in $procs) {
        try { if ($p.MainWindowHandle -ne [IntPtr]::Zero) { $null = $p.CloseMainWindow() } } catch {}
    }
    for ($i = 0; $i -lt 10; $i++) {
        if (-not (Get-Process -Name 'Windscribe' -ErrorAction SilentlyContinue)) { break }
        Start-Sleep -Milliseconds 250
    }
    Get-Process -Name 'Windscribe' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
}

for ($w = 0; $w -lt 16; $w++) {
    $guiPipes = @([System.IO.Directory]::GetFiles("\\.\pipe\") | Where-Object {
        $n = [System.IO.Path]::GetFileName($_)
        $n -like "Windscribe*" -and $n -ne "WindscribeService"
    })
    if ($guiPipes.Count -eq 0 -and -not (Get-Process -Name 'Windscribe' -ErrorAction SilentlyContinue)) { break }
    Start-Sleep -Milliseconds 250
}
Start-Sleep -Milliseconds 1200

# 3. Clean registry record
Write-Host "Cleaning registry..."
$scriptOk = $false
if (Test-Path $BypassScript) {
    $bypassArgs = @("-KillClient")
    if ($NoBackup) { $bypassArgs += "-NoBackup" }
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File $BypassScript @bypassArgs
    if ($LASTEXITCODE -eq 0) { $scriptOk = $true }
}

if (-not $scriptOk -and (Test-Path $PsRegKey)) {
    $backupSuccess = $true
    if (-not $NoBackup) {
        $backupDir = if (Test-Path $RepoDir) { Join-Path $RepoDir "backups" } else { Join-Path $ScriptDir "backups" }
        if (-not (Test-Path $backupDir)) { New-Item -ItemType Directory -Force -Path $backupDir | Out-Null }
        $stamp = (Get-Date).ToString('yyyyMMdd-HHmmss')
        $backupFile = Join-Path $backupDir "netcontrolport-$stamp.reg"
        $null = reg.exe export $RegKey $backupFile /y 2>&1
        if ($LASTEXITCODE -ne 0 -or -not (Test-Path $backupFile)) { $backupSuccess = $false }
    }
    if ($backupSuccess) { $null = reg.exe delete $RegKey /f 2>&1 }
}

if (Test-Path $PsRegKey) {
    Write-Host "[Error] Registry key still exists." -ForegroundColor Red
    exit 1
}

# 4. Launch Windscribe
if (-not $NoLaunch) {
    Write-Host "Starting Windscribe..."
    $existing = @(Get-Process -Name 'Windscribe' -ErrorAction SilentlyContinue)
    if ($existing.Count -eq 0) {
        Start-Process -FilePath $GuiPath -WorkingDirectory $WindscribeDir
    }
}

Write-Host "Done." -ForegroundColor Green
exit 0
