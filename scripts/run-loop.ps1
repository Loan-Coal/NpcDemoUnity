<#
.SYNOPSIS
  Overnight task runner (D-002, D-012, D-017): one fresh `claude -p "/demo-next --auto"` session per task.
.DESCRIPTION
  Built to run unattended beside the NPCSystem loop. Per task: clear stale Unity/git locks, run one session
  (killed after -SessionMinutes), then prove it: TASK_COMPLETE counts only if HEAD moved, a commit names the
  id, the box is ticked and the gate is green (AssetLab's tests too when AssetLab changed).
  A failed task (HALT <id>, unproven, timeout) has its leftovers stashed and is skipped; the night goes on.
  A usage limit sleeps until the reset the message names, then retries.
  -Claude resolves to a runnable .exe/.cmd/.bat (never npm's extensionless sh shim) and is test-launched with
  --version before the night; a claude that cannot start ends the night with one HALT row, not -MaxFailures FAILs.
  The night ends at -MaxTasks, -StopAt, "no ready auto task", OWNER_RUN, a red HEAD, or -MaxFailures in a row.
  Rows go to planning/LOOP_LOG.md (uncommitted); full transcripts to %LOCALAPPDATA%\NpcDemoUnity\loop.
  Runs at BelowNormal priority (children inherit it) so the NPCSystem loop keeps its timing.
#>
param(
    [int]$MaxTasks = 20,
    [string]$StopAt = '07:30',
    [double]$SessionMinutes = 90,
    [int]$MaxFailures = 3,
    [int]$MaxUsageSleeps = 3,
    [int]$MaxUsageSleepSec = 21600,
    [string]$Claude = 'claude',
    [string]$Root = (Split-Path $PSScriptRoot -Parent),
    [string]$AssetLab = '',
    [string]$Gate = '',
    [switch]$SkipInitialGate
)
$ErrorActionPreference = 'Continue'
$AssetLab = if ($AssetLab) { $AssetLab } else { Join-Path (Split-Path $Root -Parent) 'AssetLab' }
$Gate = if ($Gate) { $Gate } else { Join-Path $Root 'scripts\check.ps1' }
$Log = Join-Path $Root 'planning\LOOP_LOG.md'
$LoopSettings = Join-Path $Root 'scripts\loop.settings.json'
$Transcripts = Join-Path $env:LOCALAPPDATA 'NpcDemoUnity\loop'
$LimitRe = 'hit your [a-z ]*limit|usage limit|resets (at )?\d'
$env:PATH = "$(Join-Path $env:LOCALAPPDATA 'Unity\bin');$env:PATH"
New-Item -ItemType Directory -Force $Transcripts | Out-Null
Set-Location $Root
try { (Get-Process -Id $PID).PriorityClass = 'BelowNormal' } catch { Write-Host "priority unchanged: $_" }

function Get-Deadline([string]$at) {
    $t = [datetime]::Today.Add([timespan]::Parse($at))
    if ($t -lt (Get-Date)) { $t = $t.AddDays(1) }
    return $t
}
function Get-Dirty([string]$repo) {
    if (-not (Test-Path (Join-Path $repo '.git'))) { return @() }
    @(git -C $repo status --porcelain -- . ':!planning/LOOP_LOG.md')
}
function Get-Head([string]$repo) { if (Test-Path (Join-Path $repo '.git')) { git -C $repo rev-parse HEAD } }
function Add-LogRow([string[]]$cells) {
    if (-not (Test-Path $Log)) {
        Set-Content $Log "# Loop log`n`n| Time | # | Status | Detail | Gate | Tree | HEAD |`n|---|---|---|---|---|---|---|" -Encoding utf8
    }
    Add-Content $Log ('| ' + (($cells | ForEach-Object { "$_" -replace '\|', '/' }) -join ' | ') + ' |') -Encoding utf8
}

function Clear-StaleLocks {
    # Returns $false when a real Editor has this project open (the night cannot run).
    $mine = @(Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" -ErrorAction SilentlyContinue |
        Where-Object { $_.CommandLine -and $_.CommandLine.Replace('/', '\').ToLower().Contains($Root.ToLower()) })
    foreach ($p in $mine) {
        if ($p.CommandLine -notmatch '-batchmode') { Write-Host "Unity Editor open on this project (pid $($p.ProcessId))."; return $false }
        Write-Host "killing orphan batch Unity $($p.ProcessId)"; taskkill /T /F /PID $p.ProcessId | Out-Null
    }
    $unityLock = Join-Path $Root 'Temp\UnityLockfile'
    if (Test-Path $unityLock) { Remove-Item -Force $unityLock -ErrorAction SilentlyContinue; Write-Host 'removed stale UnityLockfile' }
    if (-not (Get-Process git -ErrorAction SilentlyContinue)) {
        foreach ($repo in @($Root, $AssetLab)) {
            $gitLock = Join-Path $repo '.git\index.lock'
            if (Test-Path $gitLock) { Remove-Item -Force $gitLock; Write-Host "removed stale $gitLock" }
        }
    }
    return $true
}

function Invoke-Gates([bool]$withAssetLab) {
    powershell -NoProfile -File $Gate *>&1 | Out-Host
    if ($LASTEXITCODE -ne 0) { return 'RED' }
    if ($withAssetLab -and (Test-Path (Join-Path $AssetLab '.git'))) {
        python -m unittest discover -s $AssetLab -t $AssetLab *>&1 | Out-Host
        if ($LASTEXITCODE -ne 0) { return 'RED (AssetLab)' }
    }
    return 'green'
}

function Resolve-Claude([string]$name) {
    # Start-Process can run only a Win32 program. A bare `claude` resolves to npm's claude.ps1, and .NET then picks
    # the extensionless sh shim beside it ("%1 is not a valid Win32 application"): take the .exe/.cmd/.bat.
    if (Test-Path -LiteralPath $name -PathType Leaf) { return (Resolve-Path -LiteralPath $name).Path }
    $runnable = @(Get-Command $name -CommandType Application -All -ErrorAction SilentlyContinue |
        Where-Object { [IO.Path]::GetExtension($_.Source) -in @('.exe', '.cmd', '.bat') })
    if ($runnable.Count) { return $runnable[0].Source }
    return $null
}

function Test-ClaudeLaunch([string]$exe) {
    # Returns '' when `claude --version` runs the way a session will be started, else the reason.
    if (-not $exe) { return "'$Claude' resolves to no .exe/.cmd/.bat" }
    $out = Join-Path $Transcripts 'launch-check.txt'
    try {
        $p = Start-Process -FilePath $exe -ArgumentList '--version' -NoNewWindow -PassThru -ErrorAction Stop `
            -RedirectStandardOutput $out -RedirectStandardError "$out.err"
    } catch { return "$($_.Exception.Message)" }
    $null = $p.Handle  # without touching Handle before exit, a -PassThru process reports an empty ExitCode
    if (-not $p.WaitForExit(120000)) { taskkill /T /F /PID $p.Id | Out-Null; return "$exe --version hung" }
    if ($p.ExitCode -ne 0) { return "$exe --version exited $($p.ExitCode)" }
    return ''
}

function Invoke-Session([string]$transcript, [string[]]$skip) {
    $prompt = if ($skip.Count) { "/demo-next --auto --skip $($skip -join ',')" } else { '/demo-next --auto' }
    $argv = @('-p', "`"$prompt`"", '--output-format', 'stream-json', '--verbose', '--permission-mode', 'default',
              '--settings', "`"$LoopSettings`"", '--add-dir', "`"$AssetLab`"")
    try {
        $p = Start-Process -FilePath $ClaudeExe -ArgumentList $argv -WorkingDirectory $Root -NoNewWindow -PassThru `
            -ErrorAction Stop -RedirectStandardOutput $transcript -RedirectStandardError "$transcript.err"
    } catch { return @{ TimedOut = $false; LaunchError = "$($_.Exception.Message)" } }
    if (-not $p.WaitForExit([int]($SessionMinutes * 60000))) {
        taskkill /T /F /PID $p.Id | Out-Null
        return @{ TimedOut = $true }
    }
    return @{ TimedOut = $false }
}

function Read-Outcome([string]$transcript) {
    $lines = @(Get-Content $transcript -Encoding UTF8 -ErrorAction SilentlyContinue)
    $resLine = $lines | Where-Object { $_ -match '^\{"type":\s*"result"' } | Select-Object -Last 1
    $res = if ($resLine) { $resLine | ConvertFrom-Json } else { $null }
    $text = if ($res) { "$($res.result)" } else { ($lines + @(Get-Content "$transcript.err" -ErrorAction SilentlyContinue)) -join "`n" }
    $task = ([regex]::Matches(($lines -join "`n"), 'AUTO_TASK:\s*([A-Z]\d+(\.\d+[a-z]?)?)') | Select-Object -Last 1)
    $o = @{ Status = 'NONE'; Detail = ''; Task = $(if ($task) { $task.Groups[1].Value } else { '' }); Text = $text
            Denied = @($res.permission_denials | Where-Object { $_ } | ForEach-Object { $_.tool_name }); Subtype = "$($res.subtype)" }
    $tail = @($text -split "`n" | Where-Object { $_.Trim() } | Select-Object -Last 5)
    [array]::Reverse($tail)
    foreach ($l in $tail) {
        if ($l -match 'AUTO_STATUS:\s*(TASK_COMPLETE|OWNER_RUN|HALT)\b[ \t]*([^`*\r\n]*)') {
            $o.Status = $Matches[1]; $o.Detail = $Matches[2].Trim(); break
        }
    }
    if ($o.Status -eq 'TASK_COMPLETE' -and $o.Detail) { $o.Task = ($o.Detail -split '\s+')[0] }
    if ($o.Status -eq 'HALT' -and $o.Detail -match '^([A-Z]\d+(\.\d+[a-z]?)?)\b') { $o.Task = $Matches[1] }
    return $o
}

function Get-UsageSleepSec([string]$text) {
    $now = Get-Date
    if ($text -match 'resets (at )?(\d{1,2}(:\d{2})?\s*[ap]m)') {
        try {
            $t = [datetime]::Parse("$($now.ToString('yyyy-MM-dd')) $($Matches[2])")
            if ($t -le $now) { $t = $t.AddDays(1) }
            return [math]::Min($MaxUsageSleepSec, [int]($t - $now).TotalSeconds + 300)
        } catch { Write-Host "unparsed reset time '$($Matches[2])'" }
    }
    return [math]::Min($MaxUsageSleepSec, 18000)
}

function Test-Proof([string]$id, [string]$before) {
    # TASK_COMPLETE is believed only with a new commit naming the id and the box ticked.
    if (-not $id) { return 'no task id in the status line' }
    if ((Get-Head $Root) -eq $before) { return 'HEAD did not move' }
    $subjects = (git -C $Root log --format=%s "$before..HEAD") -join "`n"
    if ($subjects -notmatch [regex]::Escape("($id)")) { return "no commit names ($id)" }
    $roadmap = Get-Content (Join-Path $Root 'planning\ROADMAP.md') -Raw -Encoding UTF8
    if ($roadmap -notmatch [regex]::Escape("- [x] **$id**")) { return "$id not ticked" }
    return ''
}

function Stop-CannotLaunch([int]$session, [string]$why) {
    # Not a task failure: no task is skipped and the night ends at once instead of burning -MaxFailures.
    Add-LogRow @((Get-Date -Format 'yyyy-MM-dd HH:mm'), $session, 'HALT', "cannot launch claude: $why", 'skipped', 'clean', (git rev-parse --short HEAD))
    Write-Host "Cannot launch claude ($why); stopping."
    exit 1
}

function Save-Leftovers([string]$why) {
    foreach ($repo in @($Root, $AssetLab)) {
        if ((Get-Dirty $repo).Count) { git -C $repo stash push -u -m "loop $why $(Get-Date -Format s)" | Out-Null }
    }
}

# ---------------------------------------------------------------- preflight
$deadline = Get-Deadline $StopAt
if (-not (Clear-StaleLocks)) { Write-Host 'Close the Unity Editor first (the gate runs in batch).'; exit 2 }
if ((Get-Dirty $Root).Count -or (Get-Dirty $AssetLab).Count) { Write-Host 'A working tree is dirty (NpcDemoUnity or AssetLab); commit or stash first.'; exit 2 }
$ClaudeExe = Resolve-Claude $Claude
$launchError = Test-ClaudeLaunch $ClaudeExe
if ($launchError) { Stop-CannotLaunch 0 $launchError }
Write-Host "claude: $ClaudeExe"
if (-not $SkipInitialGate) {
    $g = Invoke-Gates $true
    if ($g -ne 'green') { Add-LogRow @((Get-Date -Format 'yyyy-MM-dd HH:mm'), 0, 'HALT', 'HEAD is red before the night', $g, 'clean', (git rev-parse --short HEAD)); exit 1 }
}

# ---------------------------------------------------------------- the night
$skip = @(); $failures = 0; $usageSleeps = 0; $done = 0; $i = 0
while ($done -lt $MaxTasks) {
    if ((Get-Date) -ge $deadline) { Write-Host "Stop time $StopAt reached."; break }
    if (-not (Clear-StaleLocks)) { Write-Host 'An Editor opened on this project; stopping.'; exit 1 }
    $i++
    $before = Get-Head $Root; $beforeLab = Get-Head $AssetLab
    $transcript = Join-Path $Transcripts "$(Get-Date -Format 'yyyyMMdd-HHmmss').jsonl"
    Write-Host "== session $i ($transcript)"
    $run = Invoke-Session $transcript $skip
    if ($run.LaunchError) { Stop-CannotLaunch $i $run.LaunchError }
    $o = Read-Outcome $transcript
    $detail = $o.Detail
    if ($o.Denied.Count) { $detail += "; denied: $($o.Denied -join ', ')" }
    $verdict = 'skipped'

    if ($run.TimedOut) { $o.Status = 'TIMEOUT'; $detail = "session killed after $SessionMinutes min" }
    elseif ($o.Status -eq 'NONE' -and $o.Text -match $LimitRe) {
        $usageSleeps++
        $secs = Get-UsageSleepSec $o.Text
        $wake = (Get-Date).AddSeconds($secs)
        Save-Leftovers 'usage-limit'
        Add-LogRow @((Get-Date -Format 'yyyy-MM-dd HH:mm'), $i, 'USAGE', "sleep ${secs}s until $($wake.ToString('HH:mm'))", 'skipped', 'stashed', (git rev-parse --short HEAD))
        if ($usageSleeps -gt $MaxUsageSleeps -or $wake -ge $deadline) { Write-Host 'Usage limit: no time left tonight.'; break }
        Start-Sleep -Seconds $secs
        continue
    }
    elseif ($o.Status -eq 'NONE') { $o.Status = 'FAIL'; $detail = "no status line ($($o.Subtype))" }

    if ($o.Status -eq 'TASK_COMPLETE') {
        $why = Test-Proof $o.Task $before
        if ($why) { $o.Status = 'FAIL'; $detail = "unproven: $why" }
        else {
            $verdict = Invoke-Gates ((Get-Head $AssetLab) -ne $beforeLab)
            if ($verdict -ne 'green') {
                Add-LogRow @((Get-Date -Format 'yyyy-MM-dd HH:mm'), $i, 'TASK_COMPLETE', "$detail; HEAD is red", $verdict, 'clean', (git rev-parse --short HEAD))
                Write-Host 'Gate red on the new HEAD; stopping (fix by hand before the next night).'; exit 1
            }
        }
    }
    $tree = if ((Get-Dirty $Root).Count -or (Get-Dirty $AssetLab).Count) { 'DIRTY' } else { 'clean' }
    if ($o.Status -ne 'TASK_COMPLETE' -and $tree -eq 'DIRTY') { Save-Leftovers "skip $($o.Task)"; $tree = 'stashed' }
    Add-LogRow @((Get-Date -Format 'yyyy-MM-dd HH:mm'), $i, $o.Status, "$($o.Task) $detail".Trim(), $verdict, $tree, (git rev-parse --short HEAD))
    Write-Host "   $($o.Status) $($o.Task) $detail | gate $verdict | tree $tree"

    switch ($o.Status) {
        'TASK_COMPLETE' {
            if ($tree -ne 'clean') { Write-Host 'Tree dirty after a completed task; stopping.'; exit 1 }
            $done++; $failures = 0; $usageSleeps = 0
        }
        'OWNER_RUN' { Write-Host "Only owner-run tasks are left: $detail"; exit 0 }
        'HALT' {
            if ($detail -match '^no ready auto task') { Write-Host 'Queue empty.'; exit 0 }
            if ($o.Task) { $skip += $o.Task }
            $failures++
        }
        default { if ($o.Task) { $skip += $o.Task }; $failures++ }
    }
    if ($failures -ge $MaxFailures) { Write-Host "$failures failed sessions in a row; stopping."; exit 1 }
}
Write-Host "Done: $done task(s) completed, skipped: $($skip -join ', ')."
exit 0
