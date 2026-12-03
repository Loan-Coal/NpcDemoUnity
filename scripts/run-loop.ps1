<#
.SYNOPSIS
  Serial task runner (D-002, D-012): one fresh `claude -p "/demo-next --auto"` session per task.
.DESCRIPTION
  Stops on HALT, OWNER_RUN, a missing status line, a red gate, a dirty tree after a session, or -MaxTasks.
  The Unity Editor must be closed (the gate runs in batch). Appends one row per task to planning/LOOP_LOG.md
  (left uncommitted; excluded from the dirty check). Full transcripts go to %LOCALAPPDATA%\NpcDemoUnity\loop.
  Sessions also load scripts/loop.settings.json: denies that only the headless agent gets.
#>
param([int]$MaxTasks = 3)
$ErrorActionPreference = 'Continue'
$Root = Split-Path $PSScriptRoot -Parent
$Log = Join-Path $Root 'planning\LOOP_LOG.md'
$LoopSettings = Join-Path $PSScriptRoot 'loop.settings.json'
$Transcripts = Join-Path $env:LOCALAPPDATA 'NpcDemoUnity\loop'
$StatusRe = '^AUTO_STATUS: (TASK_COMPLETE|OWNER_RUN|HALT)\s*(.*)$'
$env:PATH = "$(Join-Path $env:LOCALAPPDATA 'Unity\bin');$env:PATH"
New-Item -ItemType Directory -Force $Transcripts | Out-Null
Set-Location $Root

function Get-Dirty { git status --porcelain -- . ':!planning/LOOP_LOG.md' }
function Add-LogRow([string[]]$cells) {
    if (-not (Test-Path $Log)) {
        Set-Content $Log "# Loop log`n`n| Time | # | Status | Detail | Gate | Tree | HEAD |`n|---|---|---|---|---|---|---|" -Encoding utf8
    }
    Add-Content $Log ('| ' + ($cells -join ' | ') + ' |') -Encoding utf8
}

if (Test-Path (Join-Path $Root 'Temp\UnityLockfile')) { Write-Host 'Close the Unity Editor first (batch gate).'; exit 2 }
if (Get-Dirty) { Write-Host 'Working tree is dirty; commit or stash first.'; exit 2 }

for ($i = 1; $i -le $MaxTasks; $i++) {
    $transcript = Join-Path $Transcripts "$(Get-Date -Format 'yyyyMMdd-HHmmss').log"
    Write-Host "== task $i of $MaxTasks ($transcript)"
    $out = claude -p '/demo-next --auto' --permission-mode default --settings $LoopSettings 2>&1 | Tee-Object -FilePath $transcript
    $last = "$($out | ForEach-Object { "$_" } | Where-Object { $_.Trim() } | Select-Object -Last 1)".Trim()
    if ($last -match $StatusRe) { $status = $Matches[1]; $detail = $Matches[2].Trim() }
    else { $status = 'HALT'; $detail = "no status line (last: $last)" }

    $gate = 'skipped'
    if ($status -eq 'TASK_COMPLETE') {
        powershell -NoProfile -File (Join-Path $PSScriptRoot 'check.ps1') *>> $transcript
        $gate = if ($LASTEXITCODE -eq 0) { 'green' } else { 'RED' }
    }
    $tree = if (Get-Dirty) { 'DIRTY' } else { 'clean' }
    $head = git rev-parse --short HEAD
    Add-LogRow @((Get-Date -Format 'yyyy-MM-dd HH:mm'), $i, $status, ($detail -replace '\|', '/'), $gate, $tree, $head)
    Write-Host "   $status $detail | gate $gate | tree $tree | $head"
    if ($status -ne 'TASK_COMPLETE' -or $gate -ne 'green' -or $tree -ne 'clean') { exit 1 }
}
Write-Host "Done: $MaxTasks task(s)."
