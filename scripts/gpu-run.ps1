<#
.SYNOPSIS
  Reserve the shared GPU, run one command, free the GPU (D-029).
.DESCRIPTION
  scripts\gpu-run.ps1 <program> [arguments...]
  Takes the lock that NPCSystem and AssetLab use (NPCSystem DEC-376): the folder %LOCALAPPDATA%\hackathons\gpu.lock with
  `pid` (a Windows pid) and `owner`. A dead holder is reclaimed; a folder without a pid is being created for its first 30 s.
  When the command ends, also on a failure or Ctrl+C, every loaded Ollama model is unloaded, then the lock is released.
  The exit code is the command's own; 75 when the GPU stayed busy for the whole wait; 2 on a usage error.
  There is no param block on purpose: every argument belongs to the command. Settings are environment variables:
  GPU_LOCK_DIR, GPU_LOCK_WAIT_SECS (3600), GPU_LOCK_POLL_SECS (30), GPU_RUN_OLLAMA_URL (http://127.0.0.1:11434).
#>
$ErrorActionPreference = 'Stop'
$ExitUsage = 2
$ExitBusy  = 75
$PidlessGraceSec  = 30
$UnloadTimeoutSec = 60

function Get-Setting([string]$name, $default) {
    $value = [Environment]::GetEnvironmentVariable($name)
    if ($value) { $value } else { $default }
}
$LockDir   = Get-Setting 'GPU_LOCK_DIR' (Join-Path $env:LOCALAPPDATA 'hackathons\gpu.lock')
$WaitSec   = [int](Get-Setting 'GPU_LOCK_WAIT_SECS' 3600)
$PollSec   = [int](Get-Setting 'GPU_LOCK_POLL_SECS' 30)
$OllamaUrl = Get-Setting 'GPU_RUN_OLLAMA_URL' 'http://127.0.0.1:11434'

# New-Item checks and then creates, so two callers can both succeed. The Win32 call is atomic.
Add-Type -Namespace GpuRun -Name Native -MemberDefinition @'
[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
public static extern bool CreateDirectoryW(string path, IntPtr securityAttributes);
'@

function Read-LockFile([string]$name) {
    try { [IO.File]::ReadAllText((Join-Path $LockDir $name)).Trim() } catch [IO.IOException] { '' }
}

function Get-HolderPid {
    # 0 when there is no lock, or its pid is not written yet.
    $holder = 0
    [void][int]::TryParse((Read-LockFile 'pid'), [ref]$holder)
    return $holder
}

function Get-HolderText {
    $holder = Get-HolderPid
    if ($holder -gt 0) { "$(Read-LockFile 'owner') (pid $holder)" } else { 'a process starting up' }
}

function Test-StaleLock {
    $holder = Get-HolderPid
    if ($holder -gt 0) { return -not (Get-Process -Id $holder -ErrorAction SilentlyContinue) }
    if (-not (Test-Path -LiteralPath $LockDir)) { return $false }   # just released: the next try takes it
    return ([DateTime]::UtcNow - [IO.Directory]::GetLastWriteTimeUtc($LockDir)).TotalSeconds -ge $PidlessGraceSec
}

function Request-GpuLock([string]$owner) {
    [void][IO.Directory]::CreateDirectory((Split-Path $LockDir -Parent))
    if (-not [GpuRun.Native]::CreateDirectoryW($LockDir, [IntPtr]::Zero)) {
        if (-not (Test-StaleLock)) { return $false }
        Remove-Item -LiteralPath $LockDir -Recurse -Force -ErrorAction SilentlyContinue
        if (-not [GpuRun.Native]::CreateDirectoryW($LockDir, [IntPtr]::Zero)) { return $false }
    }
    [IO.File]::WriteAllText((Join-Path $LockDir 'pid'), "$PID`n")      # UTF-8 without a BOM: Python and bash read it
    [IO.File]::WriteAllText((Join-Path $LockDir 'owner'), "$owner`n")
    return $true
}

function Wait-GpuLock([string]$owner) {
    $deadline = (Get-Date).AddSeconds($WaitSec)
    $shown = ''
    while (-not (Request-GpuLock $owner)) {
        $holder = Get-HolderText
        if ((Get-Date) -ge $deadline) { Write-Host "gpu-run: gave up after $WaitSec s; the GPU is held by $holder"; return $false }
        if ($holder -ne $shown) { Write-Host "gpu-run: waiting up to $WaitSec s; the GPU is held by $holder"; $shown = $holder }
        Start-Sleep -Seconds $PollSec
    }
    return $true
}

function Get-LoadedModels { @((Invoke-RestMethod "$OllamaUrl/api/ps" -TimeoutSec 5).models | Where-Object { $_ } | ForEach-Object { $_.name }) }

function Clear-OllamaModels {
    # A failure here is reported, never thrown: the command's result stands and the lock must still be released.
    try {
        foreach ($model in Get-LoadedModels) {
            $body = @{ model = $model; keep_alive = 0 } | ConvertTo-Json -Compress
            Invoke-RestMethod "$OllamaUrl/api/generate" -Method Post -ContentType 'application/json' -Body $body -TimeoutSec $UnloadTimeoutSec | Out-Null
            Write-Host "gpu-run: unloaded $model"
        }
        $deadline = (Get-Date).AddSeconds($UnloadTimeoutSec)
        while (($left = @(Get-LoadedModels)).Count -and (Get-Date) -lt $deadline) { Start-Sleep -Seconds 1 }
        if ($left.Count) { Write-Host "gpu-run: WARNING still loaded: $($left -join ', ')" }
    } catch { Write-Host "gpu-run: could not unload models at ${OllamaUrl}: $($_.Exception.Message)" }
}

if ($args.Count -eq 0) { Write-Host 'usage: gpu-run.ps1 <program> [arguments...]'; exit $ExitUsage }
$program = [string]$args[0]
$programArgs = @($args | Select-Object -Skip 1)
if (-not (Get-Command $program -CommandType Application -ErrorAction SilentlyContinue)) {
    Write-Host "gpu-run: '$program' is not a program (for a script: powershell -NoProfile -File <script>)"; exit $ExitUsage
}

$code = 1
try {
    if (-not (Wait-GpuLock "NpcDemoUnity gpu-run: $(Split-Path $program -Leaf)")) { exit $ExitBusy }
    $ErrorActionPreference = 'Continue'   # PS 5.1 turns redirected native stderr into terminating errors under 'Stop'
    & $program @programArgs | Out-Host    # the pipe makes PowerShell wait for a windowed program too
    $code = $LASTEXITCODE
} finally {
    if ((Get-HolderPid) -eq $PID) {       # not ours: the models and the lock belong to another holder
        Clear-OllamaModels
        if ((Get-HolderPid) -eq $PID) { Remove-Item -LiteralPath $LockDir -Recurse -Force -ErrorAction SilentlyContinue }
    }
}
exit $code
