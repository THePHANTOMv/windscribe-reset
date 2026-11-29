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

function Test-GuiNamedPipe {
    try {
        $pipes = [System.IO.Directory]::GetFiles("\\.\pipe\") | Where-Object {
            $n = [System.IO.Path]::GetFileName($_)
            $n -like "Windscribe*" -and $n -ne "WindscribeService"
        }
        return (@($pipes).Count -gt 0)
    } catch {
        return $false
    }
}

function Get-WritableBackupDir {
    param([string]$Preferred)
    try {
        if (-not (Test-Path $Preferred)) {
            New-Item -ItemType Directory -Force -Path $Preferred | Out-Null
        }
        $probe = Join-Path $Preferred (".write_test_" + [guid]::NewGuid().ToString("N"))
        [System.IO.File]::WriteAllText($probe, "")
        Remove-Item -Path $probe -Force -ErrorAction SilentlyContinue
        return $Preferred
    } catch {
        $fallback = Join-Path $env:LOCALAPPDATA "WindscribeReset\backups"
        if (-not (Test-Path $fallback)) {
            New-Item -ItemType Directory -Force -Path $fallback | Out-Null
        }
        return $fallback
    }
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

foreach ($uninst in @(
    'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*',
    'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*',
    'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*'
)) {
    Get-ItemProperty -Path $uninst -ErrorAction SilentlyContinue |
        Where-Object { ($_.DisplayName -like '*Windscribe*' -or $_.PSChildName -like '*Windscribe*') -and $_.InstallLocation } |
        ForEach-Object { $Candidates.Add($_.InstallLocation.Trim('"')) }
}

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
Write-Host "Signing out..."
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
    $remaining = @(Get-Process -Name 'Windscribe' -ErrorAction SilentlyContinue)
    foreach ($p in $remaining) {
        try {
            Stop-Process -Id $p.Id -Force -ErrorAction Stop
        } catch {
            Write-Host "[Error] Failed to close Windscribe (PID $($p.Id)): $($_.Exception.Message)" -ForegroundColor Red
            Write-Host "If Windscribe is running as Administrator, run this script as Administrator." -ForegroundColor Yellow
            exit 1
        }
    }
}

for ($w = 0; $w -lt 16; $w++) {
    if (-not (Test-GuiNamedPipe) -and -not (Get-Process -Name 'Windscribe' -ErrorAction SilentlyContinue)) { break }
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
        $preferredDir = if (Test-Path $RepoDir) { Join-Path $RepoDir "backups" } else { Join-Path $ScriptDir "backups" }
        $backupDir = Get-WritableBackupDir -Preferred $preferredDir
        $stamp = (Get-Date).ToString('yyyyMMdd-HHmmss')
        $backupFile = Join-Path $backupDir "netcontrolport-$stamp.reg"
        $null = reg.exe export $RegKey $backupFile /y 2>&1
        if ($LASTEXITCODE -eq 0 -and (Test-Path $backupFile)) {
            Write-Host "Backup saved: $backupFile" -ForegroundColor Gray
        } else {
            Write-Host "[Error] Registry backup failed; deletion aborted." -ForegroundColor Red
            $backupSuccess = $false
        }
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
        for ($i = 0; $i -lt 15; $i++) {
            Start-Sleep -Milliseconds 400
            if ((Get-Process -Name 'Windscribe' -ErrorAction SilentlyContinue) -and (Test-GuiNamedPipe)) { break }
        }
        if (-not (Get-Process -Name 'Windscribe' -ErrorAction SilentlyContinue)) {
            Write-Host "[Warning] Windscribe process did not appear within timeout." -ForegroundColor Yellow
        }
    } else {
        Write-Host "Windscribe is already running." -ForegroundColor Gray
    }
}

Write-Host "Done." -ForegroundColor Green
exit 0
