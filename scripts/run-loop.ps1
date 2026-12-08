<#
.SYNOPSIS
  Overnight task runner (D-002, D-017, D-018): one fresh, lean `claude -p` session per task.
.DESCRIPTION
  Built to run unattended beside the NPCSystem loop. The runner picks the task (roadmap_task.py --next) and sends
  scripts/loop_prompt.md plus that task's brief on stdin. Then it proves the result: TASK_COMPLETE counts only if
  HEAD moved, a commit names the id, the box is ticked, no protected file changed and the gate is green (AssetLab's
  tests too when AssetLab changed).
  A failed task (HALT, unproven, timeout) has its leftovers stashed and is remembered in halted.json: it is skipped on
  every launch until its text changes or you pass -Retry <id>[,<id>].
  A usage limit keeps the tree, waits for the reset and continues the same session. If the reset is past -StopAt, the
  next launch continues it (resume.json), as long as nobody committed in between.
  Sessions skip permission prompts; the deny rules in .claude/settings.json and loop.settings.json still apply.
  A claude that cannot start ends the night with one HALT row (-Claude must resolve to an .exe/.cmd/.bat).
  The night ends at -MaxTasks, -StopAt, nothing left to start, a red HEAD, or -MaxFailures in a row.
  A missing status line counts as TASK_COMPLETE when the work is proven (D-023). A task whose Done-when names docs/review/
  is logged REVIEW; it and everything after it wait until the owner ticks its planning/REVIEW.md line (scripts/review_hold.py).
  Rows go to planning/LOOP_LOG.md (uncommitted). Transcripts, usage.csv and the state files are in
  %LOCALAPPDATA%\NpcDemoUnity\loop. Runs at BelowNormal priority so the NPCSystem loop keeps its timing.
#>
param(
    [int]$MaxTasks = 20,
    [string]$StopAt = 'none',
    [double]$SessionMinutes = 90,
    [int]$MaxFailures = 3,
    [int]$MaxUsageSleepSec = 21600,
    [int]$ResetMarginSec = 300,
    [string]$Model = 'sonnet',
    [string]$Effort = 'medium',
    [string]$Retry = '',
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
$HaltedFile = Join-Path $Transcripts 'halted.json'
$ResumeFile = Join-Path $Transcripts 'resume.json'
$Roadmap = Join-Path $Root 'planning\ROADMAP.md'
$RoadmapTool = Join-Path $PSScriptRoot 'roadmap_task.py'
$SessionTools = 'Bash,Read,Edit,Write,Glob,Grep'
$MinSecBetweenLimits = 300
$ResumePrompt = 'The usage limit interrupted you and has now reset. Both working trees are as you left them. Continue the task and finish it as instructed, ending with the AUTO_STATUS line.'
# A shell command can get around an Edit deny rule, so the runner checks the commits too.
$ProtectedRe = '^(\.claude/|ProjectSettings/|Packages/|Assets/Game/EngineApi/Generated/|docs/FREE_ASSET_CANDIDATES\.md$|' +
    'scripts/(run-loop\.ps1|check\.ps1|loop\.settings\.json|loop_prompt\.md|loop_usage\.py|fake_claude\.py|' +
    'loop_stop_hook\.py|test_loop_stop_hook\.py|review_hold\.py|test_review_hold\.py|' +
    'roadmap_task\.py|check_roadmap\.py|test_run_loop\.py|test_roadmap_task\.py|test_check_roadmap\.py)$)'
$ReviewTool = Join-Path $PSScriptRoot 'review_hold.py'
$ReviewFile = 'planning/REVIEW.md'
$HeldFile = Join-Path $Transcripts 'halted-with-holds.json'
$LimitRe = 'hit your [a-z ]*limit|usage limit|resets (at )?\d'
$env:CLAUDE_CODE_DISABLE_AUTO_MEMORY = '1'  # D-019: 3k tokens a call; loop.settings.json drops the user's rules
$env:PATH = "$(Join-Path $env:LOCALAPPDATA 'Unity\bin');$env:PATH"
New-Item -ItemType Directory -Force $Transcripts | Out-Null
Set-Location $Root
try { (Get-Process -Id $PID).PriorityClass = 'BelowNormal' } catch { Write-Host "priority unchanged: $_" }

function Get-Deadline([string]$at) {
    if ($at -eq 'none') { return [datetime]::MaxValue }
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
    $cells = @((Get-Date -Format 'yyyy-MM-dd HH:mm')) + $cells + @(git -C $Root rev-parse --short HEAD)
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

function Invoke-AssetLabSuite {
    # Returns the suite's exit code. Its Blender and GPU tests must fail, not skip, so a green night proves them (D-023).
    # The previous values come back afterwards, on failure too, so nothing else in this process sees them.
    $AssetLabRequireVars = @('AL_REQUIRE_BLENDER', 'AL_REQUIRE_GPU')
    $saved = @{}
    foreach ($name in $AssetLabRequireVars) { $saved[$name] = [Environment]::GetEnvironmentVariable($name) }
    try {
        foreach ($name in $AssetLabRequireVars) { [Environment]::SetEnvironmentVariable($name, '1') }
        python -m unittest discover -s $AssetLab -t $AssetLab *>&1 | Out-Host
        return $LASTEXITCODE
    } finally {
        foreach ($name in $AssetLabRequireVars) { [Environment]::SetEnvironmentVariable($name, $saved[$name]) }
    }
}

function Invoke-Gates([bool]$withAssetLab) {
    powershell -NoProfile -File $Gate -Full *>&1 | Out-Host
    if ($LASTEXITCODE -ne 0) { return 'RED' }
    if ($withAssetLab -and (Test-Path (Join-Path $AssetLab '.git'))) {
        if ((Invoke-AssetLabSuite) -ne 0) { return 'RED (AssetLab)' }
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

function Write-Utf8([string]$path, [string]$text) {
    [IO.File]::WriteAllText($path, $text, (New-Object Text.UTF8Encoding $false))
}

function Invoke-Session([string]$transcript, [hashtable]$task, [bool]$resuming) {
    $promptFile = "$transcript.prompt.md"
    if ($resuming) { Write-Utf8 $promptFile $ResumePrompt; $sessionArgs = @('--resume', $task.Session) }
    else {
        py -3.12 $RoadmapTool --roadmap $Roadmap --brief $task.Id --contract (Join-Path $PSScriptRoot 'loop_prompt.md') --out $promptFile | Out-Host
        if ($LASTEXITCODE -ne 0) { return @{ TimedOut = $false; LaunchError = "no brief for $($task.Id)" } }
        $sessionArgs = @('--session-id', $task.Session)
    }
    $argv = @('-p') + $sessionArgs + @('--model', $Model, '--effort', $Effort, '--output-format', 'stream-json', '--verbose',
              '--setting-sources', '"project,local"', '--strict-mcp-config', '--tools', "`"$SessionTools`"",
              '--permission-mode', 'bypassPermissions', '--settings', "`"$LoopSettings`"", '--add-dir', "`"$AssetLab`"")
    try {
        # cmd does the stdin redirect: npm's claude.cmd gets an empty stdin from -RedirectStandardInput.
        $line = "/d /s /c `"`"$ClaudeExe`" $($argv -join ' ') < `"$promptFile`"`""
        $p = Start-Process -FilePath $env:ComSpec -ArgumentList $line -WorkingDirectory $Root -NoNewWindow -PassThru `
            -ErrorAction Stop -RedirectStandardOutput $transcript -RedirectStandardError "$transcript.err"
    } catch { return @{ TimedOut = $false; LaunchError = "$($_.Exception.Message)" } }
    $timedOut = -not $p.WaitForExit([int]($SessionMinutes * 60000))
    if ($timedOut) { taskkill /T /F /PID $p.Id | Out-Null }
    py -3.12 (Join-Path $PSScriptRoot 'loop_usage.py') $transcript $task.Id (Join-Path $Transcripts 'usage.csv') | Out-Host
    return @{ TimedOut = $timedOut }
}

function Read-Outcome([string]$transcript) {
    $lines = @(Get-Content $transcript -Encoding UTF8 -ErrorAction SilentlyContinue)
    $errText = @(Get-Content "$transcript.err" -ErrorAction SilentlyContinue) -join "`n"
    $resLine = $lines | Where-Object { $_ -match '^\{"type":\s*"result"' } | Select-Object -Last 1
    $res = if ($resLine) { $resLine | ConvertFrom-Json } else { $null }
    $text = if ($res) { "$($res.result)" } else { $errText }   # never the whole transcript: it quotes files
    $o = @{ Status = 'NONE'; Detail = ''; Text = "$text`n$errText"; Subtype = "$($res.subtype)"
            ApiError = [bool]$res.is_error; Lost = "$errText`n$text" -match 'No conversation found'
            Denied = @($res.permission_denials | Where-Object { $_ } | ForEach-Object { $_.tool_name }) }
    $tail = @($text -split "`n" | Where-Object { $_.Trim() } | Select-Object -Last 5)
    [array]::Reverse($tail)
    foreach ($l in $tail) {
        if ($l -match 'AUTO_STATUS:\s*(TASK_COMPLETE|HALT)\b[ \t]*([^`*\r\n]*)') {
            $o.Status = $Matches[1]; $o.Detail = $Matches[2].Trim(); break
        }
    }
    return $o
}

function Get-UsageSleepSec([string]$text) {
    $now = Get-Date
    if ($text -match 'resets (at )?(\d{1,2}(:\d{2})?\s*[ap]m)') {
        try {
            $t = [datetime]::Parse("$($now.ToString('yyyy-MM-dd')) $($Matches[2])", [Globalization.CultureInfo]::InvariantCulture)
            if ($t -le $now) { $t = $t.AddDays(1) }
            return [math]::Min($MaxUsageSleepSec, [int]($t - $now).TotalSeconds + $ResetMarginSec)
        } catch { Write-Host "unparsed reset time '$($Matches[2])'" }
    }
    return [math]::Min($MaxUsageSleepSec, 18000)
}

function Test-Proof([string]$id, [string]$before) {
    # TASK_COMPLETE is believed only with a new commit naming the id and the box ticked.
    if ((Get-Head $Root) -eq $before) { return 'HEAD did not move' }
    $subjects = (git -C $Root log --format=%s "$before..HEAD") -join "`n"
    if ($subjects -notmatch [regex]::Escape("($id)")) { return "no commit names ($id)" }
    $roadmap = Get-Content $Roadmap -Raw -Encoding UTF8
    if ($roadmap -notmatch [regex]::Escape("- [x] **$id**")) { return "$id not ticked" }
    return ''
}

function Get-ProtectedHit([string]$before) {
    "$(git -C $Root log --format= --name-only --no-renames "$before..HEAD" | Where-Object { $_ -match $ProtectedRe } | Select-Object -First 1)"
}
function Get-ReviewTick([string]$before) {
    # Only the owner ticks a REVIEW.md line. A commit that adds or changes a line to ticked is a self-approval.
    "$(git -C $Root log -p --format= --no-renames "$before..HEAD" -- $ReviewFile | Where-Object { $_ -match '^\+\s*[-*] \[[xX]\]' } | Select-Object -First 1)".Trim()
}
function Undo-Commits([string]$id, [string]$before, [string]$branch) {
    # A task that did not complete leaves no ungated commit (or ticked box) for the next one to build on. Its commits
    # go to a branch. AssetLab commits stay: that repo is committed first and has its own gate.
    if ((Get-Head $Root) -eq $before) { return '' }
    Save-Leftovers "skip $id"
    git -C $Root branch -f $branch HEAD | Out-Host
    if ($LASTEXITCODE -ne 0) { Write-Host 'Could not keep the commits on a branch; stopping.'; exit 1 }
    git -C $Root reset --hard -q $before | Out-Host
    return "; commits kept on $branch"
}

function Read-Halted {
    $map = @{}
    if (Test-Path $HaltedFile) {
        (Get-Content $HaltedFile -Raw -Encoding UTF8 | ConvertFrom-Json).PSObject.Properties | ForEach-Object { $map[$_.Name] = $_.Value }
    }
    return $map
}
function Save-Halted([hashtable]$map) { Write-Utf8 $HaltedFile ($map | ConvertTo-Json -Depth 4) }

function Get-ReviewHolds {
    # Tasks that wait for the owner's review (D-023) go to `--next` as a temporary copy of halted.json; the real one is
    # never written. `review` lists every task whose Done-when names docs/review/.
    $holds = py -3.12 $ReviewTool --roadmap $Roadmap --halted $HaltedFile --out $HeldFile | ConvertFrom-Json
    if (-not $holds) { Write-Host 'review_hold.py failed; stopping.'; exit 1 }
    foreach ($h in @($holds.held | Where-Object { $_ })) { Write-Host "   holding $($h.id): $($h.why)" }
    return $holds
}

function Get-NextTask {
    $holds = Get-ReviewHolds
    $next = py -3.12 $RoadmapTool --roadmap $Roadmap --next --halted $HeldFile | ConvertFrom-Json
    if (-not $next) { Write-Host 'roadmap_task.py --next failed; stopping.'; exit 1 }
    $held = @($holds.held | ForEach-Object { $_.id })
    foreach ($s in @($next.skipped | Where-Object { $_ -and $held -notcontains $_.id })) { Write-Host "   skipping $($s.id): $($s.why)" }
    if (-not $next.task) {
        Write-Host "Nothing left to start. Waiting for you: $($next.owner_run -join ', ')"
        return $null
    }
    return @{ Id = $next.task; Hash = $next.hash; Session = [guid]::NewGuid().ToString()
              Review = (@($holds.review) -contains $next.task); Before = (Get-Head $Root); BeforeLab = "$(Get-Head $AssetLab)" }
}

function Save-Resume([hashtable]$task) {
    Write-Utf8 $ResumeFile (($task + @{ Head = (Get-Head $Root); HeadLab = "$(Get-Head $AssetLab)" }) | ConvertTo-Json)
}
function Read-Resume {
    # The interrupted task, or $null when there is none or somebody committed since.
    if (-not (Test-Path $ResumeFile)) { return $null }
    $r = Get-Content $ResumeFile -Raw -Encoding UTF8 | ConvertFrom-Json
    if ($r.Head -ne (Get-Head $Root) -or $r.HeadLab -ne "$(Get-Head $AssetLab)") {
        Write-Host "HEAD moved since $($r.Id) was interrupted; it will start afresh."
        Remove-Item $ResumeFile; return $null
    }
    return @{ Id = $r.Id; Hash = $r.Hash; Session = $r.Session; Review = [bool]$r.Review; Before = $r.Before; BeforeLab = $r.BeforeLab }
}

function Stop-CannotLaunch([int]$session, [string]$why) {
    # Not a task failure: no task is skipped and the night ends at once instead of burning -MaxFailures.
    Add-LogRow @($session, 'HALT', "cannot launch claude: $why", 'skipped', 'clean')
    Write-Host "Cannot launch claude ($why); stopping."
    exit 1
}

function Save-Leftovers([string]$why) {
    foreach ($repo in @($Root, $AssetLab)) {
        if ((Get-Dirty $repo).Count) { git -C $repo stash push -u -m "loop $why $(Get-Date -Format s)" -- . ':!planning/LOOP_LOG.md' | Out-Null }
    }
}

# ---------------------------------------------------------------- preflight
$deadline = Get-Deadline $StopAt
if (-not (Clear-StaleLocks)) { Write-Host 'Close the Unity Editor first (the gate runs in batch).'; exit 2 }
$task = Read-Resume
$resuming = [bool]$task
if (-not $resuming -and ((Get-Dirty $Root).Count -or (Get-Dirty $AssetLab).Count)) { Write-Host 'A working tree is dirty (NpcDemoUnity or AssetLab); commit or stash first.'; exit 2 }
$ClaudeExe = Resolve-Claude $Claude
$launchError = Test-ClaudeLaunch $ClaudeExe
if ($launchError) { Stop-CannotLaunch 0 $launchError }
Write-Host "claude: $ClaudeExe"
if ($Retry) {
    $halted = Read-Halted
    $Retry -split '[,\s]+' | ForEach-Object { $halted.Remove($_) }
    Save-Halted $halted
}
if (-not $SkipInitialGate -and -not $resuming) {   # an interrupted task's tree is half done: its own gate decides
    $g = Invoke-Gates $true
    if ($g -ne 'green') { Add-LogRow @(0, 'HALT', 'HEAD is red before the night', $g, 'clean'); exit 1 }
}

# ---------------------------------------------------------------- the night
$failures = 0; $done = 0; $i = 0; $wokeAt = [datetime]::MinValue
while ($done -lt $MaxTasks) {
    if ((Get-Date) -ge $deadline) { Write-Host "Stop time $StopAt reached."; break }
    if (-not (Clear-StaleLocks)) { Write-Host 'An Editor opened on this project; stopping.'; exit 1 }
    if (-not $resuming) { $task = Get-NextTask }
    if (-not $task) { break }
    $i++
    $id = $task.Id
    $transcript = Join-Path $Transcripts "$(Get-Date -Format 'yyyyMMdd-HHmmss')-$i.jsonl"
    Write-Host "== session $i $id$(if ($resuming) { ' (resumed)' }) ($transcript)"
    $run = Invoke-Session $transcript $task $resuming
    if ($run.LaunchError) { Stop-CannotLaunch $i $run.LaunchError }
    $o = Read-Outcome $transcript
    $wasResumed = $resuming; $resuming = $false
    $detail = $o.Detail
    if ($o.Denied.Count) { $detail += "; denied: $($o.Denied -join ', ')" }
    $verdict = 'skipped'

    git -C $Root merge-base --is-ancestor $task.Before HEAD
    if ($LASTEXITCODE -ne 0) { Add-LogRow @($i, 'HALT', "$id rewrote history (was $($task.Before))", 'skipped', 'kept'); Write-Host 'History rewritten; stopping.'; exit 1 }

    if ($run.TimedOut) { $o.Status = 'TIMEOUT'; $detail = "session killed after $SessionMinutes min" }
    elseif ($o.Status -eq 'NONE' -and $o.Text -match $LimitRe) {
        Save-Resume $task
        $secs = Get-UsageSleepSec $o.Text
        $wake = (Get-Date).AddSeconds($secs)
        Add-LogRow @($i, 'USAGE', "$id waits ${secs}s until $($wake.ToString('yyyy-MM-dd HH:mm'))", 'skipped', 'kept')
        if (((Get-Date) - $wokeAt).TotalSeconds -lt $MinSecBetweenLimits) { Write-Host "Still limited right after waking; the next launch continues $id."; break }
        if ($wake -ge $deadline) { Write-Host "The limit resets after the stop time; the next launch continues $id."; break }
        Start-Sleep -Seconds $secs
        $wokeAt = Get-Date; $resuming = $true
        continue
    }
    elseif ($wasResumed -and $o.Lost) {
        if (Test-Proof $id $task.Before) {
            Save-Leftovers "lost session $id"; Remove-Item $ResumeFile -ErrorAction SilentlyContinue
            Add-LogRow @($i, 'LOST', "$id session is gone; starting it afresh", 'skipped', 'stashed')
            continue
        }
        $o.Status = 'TASK_COMPLETE'; $detail = 'committed before the limit'
    }
    elseif ($o.Status -eq 'NONE' -and -not $o.ApiError -and -not (Test-Proof $id $task.Before)) {
        # The work is proven (commit, ticked box); the gate below still decides. Only the closing line is missing.
        $o.Status = 'TASK_COMPLETE'; $detail = "status line was missing ($($o.Subtype)); accepted on proof"
    }
    elseif ($o.Status -eq 'NONE') {
        $o.Status = if ($o.ApiError) { 'ERROR' } else { 'FAIL' }
        $detail = "no status line ($($o.Subtype)) $(if ($o.ApiError) { ($o.Text -split "`n")[0] })".Trim()
    }
    Remove-Item $ResumeFile -ErrorAction SilentlyContinue

    $hit = Get-ProtectedHit $task.Before
    if ($hit) { $o.Status = 'FAIL'; $detail = "protected file: $hit" }
    else {
        $hit = Get-ReviewTick $task.Before
        if ($hit) { $o.Status = 'FAIL'; $detail = "ticked a REVIEW.md line (only the owner may): $hit" }
    }
    if ($o.Status -eq 'TASK_COMPLETE') {
        $why = Test-Proof $id $task.Before
        if ($why) { $o.Status = 'FAIL'; $detail = "unproven: $why" }
        else {
            $verdict = Invoke-Gates ("$(Get-Head $AssetLab)" -ne $task.BeforeLab)
            if ($verdict -ne 'green') {
                Add-LogRow @($i, 'TASK_COMPLETE', "$id $detail; HEAD is red", $verdict, 'clean')
                Write-Host 'Gate red on the new HEAD; stopping (fix by hand before the next night).'; exit 1
            }
        }
    }
    if ($o.Status -ne 'TASK_COMPLETE') {
        $detail += Undo-Commits $id $task.Before "loop-failed/$id$(if ($hit) { '-protected' })"
        if ("$(Get-Head $AssetLab)" -ne $task.BeforeLab) { $detail += '; its AssetLab commits stay' }
    }
    $tree = if ((Get-Dirty $Root).Count -or (Get-Dirty $AssetLab).Count) { 'DIRTY' } else { 'clean' }
    if ($o.Status -ne 'TASK_COMPLETE' -and $tree -eq 'DIRTY') { Save-Leftovers "skip $id"; $tree = 'stashed' }
    $logStatus = if ($o.Status -eq 'TASK_COMPLETE' -and $task.Review) { 'REVIEW' } else { $o.Status }
    Add-LogRow @($i, $logStatus, "$id $detail".Trim(), $verdict, $tree)
    Write-Host "   $logStatus $id $detail | gate $verdict | tree $tree"

    if ($o.Status -eq 'TASK_COMPLETE') {
        if ($tree -ne 'clean') { Write-Host 'Tree dirty after a completed task; stopping.'; exit 1 }
        $done++; $failures = 0
        continue
    }
    $failures++
    if ($o.Status -ne 'ERROR') {   # an API error says nothing about the task
        $halted = Read-Halted
        $halted[$id] = @{ hash = $task.Hash; reason = "$($o.Status) $detail".Trim(); time = (Get-Date -Format s) }
        Save-Halted $halted
    }
    if ($failures -ge $MaxFailures) { Write-Host "$failures failed sessions in a row; stopping."; exit 1 }
}
Write-Host "Done: $done task(s) completed. Halted tasks: $((Read-Halted).Keys -join ', ') ($HaltedFile)."
exit 0
