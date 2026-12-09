<#
.SYNOPSIS
  Overnight task runner (D-002, D-017, D-018): one fresh, lean `claude -p` session per task.
.DESCRIPTION
  Built to run unattended beside the NPCSystem loop. The runner picks the task (roadmap_task.py --next) and sends
  scripts/loop_prompt.md plus that task's brief on stdin. Then it proves the result: TASK_COMPLETE counts only if
  HEAD moved, a commit names the id, the box is ticked, no protected file changed and the gate is green (the other
  repo's gate too when the task borrowed it and moved its HEAD).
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
  %LOCALAPPDATA%\<name>\loop (name: NpcDemoUnity, or the config's). Runs at BelowNormal priority so the NPCSystem loop keeps its timing.

  One runner per repo, all at once (L0.4). <Root>\scripts\loop.config.json, when it exists, says what that repo's loop uses:
    name       a plain folder name: the state folder under %LOCALAPPDATA%
    roadmap    the roadmap file, relative to Root           prompt     the session contract file, relative to Root
    protected  regexes on repo-relative paths a session must not change (replaces the built-in NpcDemoUnity list)
    gate       the repo's gate script, relative to Root; called with -Full, and with -Gpu after a task that has `GPU: yes`
    otherRepo  the other repo, relative to Root: the one a task may borrow
    otherGate  that repo's gate script, relative to it; called with -Full after a borrowed task moved its HEAD
  A malformed config, a missing field or a missing named file stops the run (exit 2) before any session.
  No config file: today's NpcDemoUnity values, with AssetLab (-AssetLab) and its unittest suite as the other repo.
  -Gate and -AssetLab (the other repo, whatever it is called) always win over the config.
  The helper tools (roadmap_task.py, review_hold.py, loop_usage.py) are the runner's own, whichever repo is Root.
  The loops of different repos run together. Each repo has two named system mutexes, named by a hash of its full path:
    loop  held for the whole run by the runner whose Root it is. Held already = a second launch: exit 2, nothing changed.
    tree  held by whoever may write that checkout: its own runner for the whole run, or the other runner while it borrows
          the checkout for one task. A runner that finds its Root's tree held waits (until -StopAt) before it touches anything.
  A task borrows the other repo when a path on its `Files:` line starts with `otherRepo` (default ../AssetLab). The runner takes
  the other tree's mutex without waiting; if it is held (that repo's own loop runs) the task is passed over for this pick, not
  halted. A borrow needs the other tree clean and its gate green first (the green HEAD is remembered for the night); if not,
  tasks that need it are skipped for the night and one row says why. Without a borrow the runner never writes, stashes, resets,
  gates, kills a Unity for, or even looks at the other repo's tree or HEAD. Whenever a borrow ends (Close-Borrow, by every
  way out of the script) the other repo is clean and on its HEAD from before the task, or on the task's commits when this run
  proved the gate green: a failed task's leftovers are stashed ("loop <name>: skip <id>") and its commits go to the branch
  loop-failed/<id> there, as in Root, but only while the tree mutex is held and the old HEAD is still an ancestor (if not,
  nothing is touched and the log row says so). A red gate after a borrowed task is a FAIL (set aside, remembered, the night
  goes on). A usage-limit wait inside the run keeps the borrow; a limit that ends the run undoes the borrowed task in both
  repos and discards its resume file (it starts afresh later). Only a killed runner cannot clean up: its borrowed repo stays as it was.
  A Unity process counts as open on a repo only when its -projectPath is exactly that repo's folder.
  A `GPU: yes` task is passed over (not halted) while the shared GPU lock (gpu-run.ps1, gpu_lock.py) is held; a TIMEOUT on
  one is not remembered in halted.json (it may only have been waiting for the lock) but counts towards -MaxFailures.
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

# ---------------------------------------------------------------- per-repo config and the mutexes
# $AssetLab is the OTHER repo whatever it is called (AssetLab beside NpcDemoUnity; NpcDemoUnity beside AssetLab).
$ConfigFields = @('name', 'roadmap', 'prompt', 'protected', 'gate', 'otherRepo', 'otherGate')

function Get-FullPath([string]$path) {
    [IO.Path]::GetFullPath($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($path))
}
function Resolve-RepoPath([string]$base, [string]$relative) { Get-FullPath ([IO.Path]::Combine((Get-FullPath $base), $relative)) }

function Get-ProtectedProblem($list) {
    # '' when $list is a non-empty list of valid regexes, else why not.
    if ($list -isnot [array] -or $list.Count -eq 0) { return "'protected' must be a non-empty list of regexes" }
    foreach ($pattern in $list) {
        if ($pattern -isnot [string] -or -not $pattern) { return "'protected' holds a non-text entry" }
        try { [void](New-Object Text.RegularExpressions.Regex $pattern) } catch { return "'protected' holds a bad regex: $pattern" }
    }
    return ''
}

function Get-ConfigProblem($cfg) {
    # '' when the config has every field in a usable shape, else the first problem.
    foreach ($field in $ConfigFields) {
        if (-not $cfg.PSObject.Properties[$field]) { return "missing field '$field'" }
    }
    foreach ($field in ($ConfigFields | Where-Object { $_ -ne 'protected' })) {
        if ($cfg.$field -isnot [string] -or -not $cfg.$field.Trim()) { return "'$field' must be a non-empty text" }
    }
    if ($cfg.name -notmatch '^[A-Za-z0-9][A-Za-z0-9_.-]*$' -or $cfg.name.EndsWith('.')) { return "'name' must be a plain folder name, not '$($cfg.name)'" }
    return (Get-ProtectedProblem $cfg.protected)
}

function Stop-BadConfig([string]$file, [string]$why) {
    Write-Host "Bad loop config $file : $why. Nothing was started or changed."
    exit 2
}

function Read-LoopConfig([string]$repo) {
    # $null when the repo has no loop.config.json; a bad one stops the run (exit 2).
    $file = Join-Path $repo 'scripts\loop.config.json'
    if (-not (Test-Path -LiteralPath $file)) { return $null }
    try { $cfg = Get-Content -LiteralPath $file -Raw -Encoding UTF8 | ConvertFrom-Json } catch { Stop-BadConfig $file "not valid JSON ($($_.Exception.Message))" }
    if ($cfg -isnot [pscustomobject]) { Stop-BadConfig $file 'not a JSON object' }
    $problem = Get-ConfigProblem $cfg
    if ($problem) { Stop-BadConfig $file $problem }
    return $cfg
}

function Join-ProtectedRe($patterns) { (@($patterns) | ForEach-Object { "(?:$_)" }) -join '|' }

function Get-OtherProtectedRe {
    # The other repo's own protected list. A repo without a config is the unconfigured NpcDemoUnity when this one is
    # configured (its built-in list applies); two unconfigured repos are today's setup, which guards no other repo.
    $file = Join-Path $AssetLab 'scripts\loop.config.json'
    if (Test-Path -LiteralPath $file) {
        try { $cfg = Get-Content -LiteralPath $file -Raw -Encoding UTF8 | ConvertFrom-Json } catch { Stop-BadConfig $file "not valid JSON ($($_.Exception.Message))" }
        $problem = Get-ProtectedProblem $cfg.protected
        if ($problem) { Stop-BadConfig $file $problem }
        return (Join-ProtectedRe $cfg.protected)
    }
    if ($Config) { return $DefaultProtectedRe }
    return $null
}

function Test-ConfigFiles {
    # The files and folders the effective settings name must exist before anything starts.
    $named = @(@('roadmap', $Roadmap), @('prompt', $Prompt), @('gate', $Gate), @('loop.settings.json', $LoopSettings), @('otherGate', $OtherGate))
    foreach ($pair in $named) {
        if (-not (Test-Path -LiteralPath $pair[1] -PathType Leaf)) { Stop-BadConfig (Join-Path $Root 'scripts\loop.config.json') "$($pair[0]) file not found: $($pair[1])" }
    }
    if (-not (Test-Path -LiteralPath $AssetLab -PathType Container)) { Stop-BadConfig (Join-Path $Root 'scripts\loop.config.json') "otherRepo not found: $AssetLab" }
}

function Get-NormalPath([string]$path) { (Get-FullPath $path).Replace('/', '\').TrimEnd('\').ToLowerInvariant() }

function Get-RepoMutexName([string]$repo, [string]$kind) {
    # `loop` and `tree` mutexes of one checkout: named by a hash of its normalised full path (case, slashes, trailing slash).
    $hash = [Security.Cryptography.SHA256]::Create().ComputeHash([Text.Encoding]::UTF8.GetBytes((Get-NormalPath $repo)))
    return "Global\NpcLoop-$kind-" + [BitConverter]::ToString($hash).Replace('-', '').Substring(0, 32)
}

function Enter-Mutex([string]$name, [int]$waitMs = 0) {
    # $true when this process holds the named mutex afterwards (an abandoned one, left by a dead holder, counts as taken).
    # Windows mutexes belong to a thread and are re-entrant: the script runs on one thread, so a name already held here
    # is answered at once instead of being taken a second time.
    if (-not $script:HeldMutexes) { $script:HeldMutexes = @{} }
    if ($script:HeldMutexes.ContainsKey($name)) { return $true }
    $mutex = New-Object Threading.Mutex($false, $name)
    $got = $false
    try { $got = $mutex.WaitOne($waitMs) }
    catch { $got = ($_.Exception -is [Threading.AbandonedMutexException]) -or ($_.Exception.InnerException -is [Threading.AbandonedMutexException]) }
    if ($got) { $script:HeldMutexes[$name] = $mutex } else { $mutex.Dispose() }
    return $got
}

function Exit-Mutex([string]$name) {
    if (-not $script:HeldMutexes -or -not $script:HeldMutexes.ContainsKey($name)) { return }
    $mutex = $script:HeldMutexes[$name]
    $script:HeldMutexes.Remove($name)
    $mutex.ReleaseMutex()
    $mutex.Dispose()
}

function Wait-Mutex([string]$name, [string]$message, [datetime]$until) {
    # Waits for the mutex, saying why once; $false when $until comes first.
    $said = $false
    while (-not (Enter-Mutex $name 1000)) {
        if ((Get-Date) -ge $until) { return $false }
        if (-not $said) { Write-Host $message; $said = $true }
    }
    return $true
}

$Root = Get-FullPath $Root
$Config = Read-LoopConfig $Root
$Name = if ($Config) { $Config.name } else { 'NpcDemoUnity' }
$AssetLab = if ($AssetLab) { Get-FullPath $AssetLab } elseif ($Config) { Resolve-RepoPath $Root $Config.otherRepo } else { Join-Path (Split-Path $Root -Parent) 'AssetLab' }
$OtherName = Split-Path $AssetLab.TrimEnd('\', '/') -Leaf
$Gate = if ($Gate) { $Gate } elseif ($Config) { Resolve-RepoPath $Root $Config.gate } else { Join-Path $Root 'scripts\check.ps1' }
$OtherGate = if ($Config) { Resolve-RepoPath $AssetLab $Config.otherGate }   # $null: the other repo's unittest suite
$Roadmap = if ($Config) { Resolve-RepoPath $Root $Config.roadmap } else { Join-Path $Root 'planning\ROADMAP.md' }
$Prompt = if ($Config) { Resolve-RepoPath $Root $Config.prompt } else { Join-Path $PSScriptRoot 'loop_prompt.md' }
$LoopSettings = Join-Path $Root 'scripts\loop.settings.json'
# A shell command can get around an Edit deny rule, so the runner checks the commits too.
$DefaultProtectedRe = '^(\.claude/|ProjectSettings/|Packages/|Assets/Game/EngineApi/Generated/|docs/FREE_ASSET_CANDIDATES\.md$|' +
    'scripts/(run-loop\.ps1|check\.ps1|loop\.settings\.json|loop_prompt\.md|loop_usage\.py|fake_claude\.py|' +
    'loop_stop_hook\.py|test_loop_stop_hook\.py|review_hold\.py|test_review_hold\.py|' +
    'roadmap_task\.py|check_roadmap\.py|test_run_loop\.py|test_roadmap_task\.py|test_check_roadmap\.py)$)'
$ProtectedRe = if ($Config) { Join-ProtectedRe $Config.protected } else { $DefaultProtectedRe }
$OtherProtectedRe = Get-OtherProtectedRe
if ($Config) { Test-ConfigFiles }
$OtherRel = if ($Config) { $Config.otherRepo } else { "../$OtherName" }   # as a roadmap's `Files:` line writes it
$LoopMutex = Get-RepoMutexName $Root 'loop'
$TreeMutex = Get-RepoMutexName $Root 'tree'
$OtherTreeMutex = Get-RepoMutexName $AssetLab 'tree'
$Borrowed = $false          # true while this runner holds the other repo's tree mutex
$OtherBlocked = ''          # why tasks that write the other repo are skipped for the night ('' = none)
$OtherGreenHead = ''        # the other repo's HEAD whose gate was green this night
$Log = Join-Path $Root 'planning\LOOP_LOG.md'
$Transcripts = Join-Path $env:LOCALAPPDATA "$Name\loop"
$HaltedFile = Join-Path $Transcripts 'halted.json'
$ResumeFile = Join-Path $Transcripts 'resume.json'
$RoadmapTool = Join-Path $PSScriptRoot 'roadmap_task.py'
$SessionTools = 'Bash,Read,Edit,Write,Glob,Grep'
$MinSecBetweenLimits = 300
$ResumePrompt = 'The usage limit interrupted you and has now reset. Both working trees are as you left them. Continue the task and finish it as instructed, ending with the AUTO_STATUS line.'
$ReviewTool = Join-Path $PSScriptRoot 'review_hold.py'
$ReviewFile = 'planning/REVIEW.md'
$HeldFile = Join-Path $Transcripts 'halted-with-holds.json'
$LimitRe = 'hit your [a-z ]*limit|usage limit|resets (at )?\d'
$env:CLAUDE_CODE_DISABLE_AUTO_MEMORY = '1'  # D-019: 3k tokens a call; loop.settings.json drops the user's rules
$env:PATH = "$(Join-Path $env:LOCALAPPDATA 'Unity\bin');$env:PATH"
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

function Get-ProjectPath([string]$commandLine) {
    # The -projectPath a Unity process was started with, normalised; '' when it has none.
    if ($commandLine -notmatch '(?i)--?project-?path(?:\s+|=)(?:"([^"]+)"|([^\s"]+))') { return '' }
    try { return (Get-NormalPath ($(if ($Matches[1]) { $Matches[1] } else { $Matches[2] }))) } catch { return '' }
}

function Select-EditorsOn($processes, [string]$repo) {
    # Exactly this folder: `...\NpcDemoUnity2` or a worktree inside it is another project.
    $want = Get-NormalPath $repo
    @($processes | Where-Object { $_.CommandLine -and (Get-ProjectPath $_.CommandLine) -eq $want })
}

function Get-Watched { if ($Borrowed) { @($Root, $AssetLab) } else { @($Root) } }

function Clear-StaleLocks {
    # Returns $false when a real Editor has a project of this runner open (the night cannot run). Acts on Root, and on the
    # other repo only while it is borrowed.
    $editors = @(Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" -ErrorAction SilentlyContinue)
    foreach ($repo in @(Get-Watched)) {
        foreach ($p in (Select-EditorsOn $editors $repo)) {
            if ($p.CommandLine -notmatch '-batchmode') { Write-Host "Unity Editor open on $repo (pid $($p.ProcessId))."; return $false }
            Write-Host "killing orphan batch Unity $($p.ProcessId)"; taskkill /T /F /PID $p.ProcessId | Out-Null
        }
        $unityLock = Join-Path $repo 'Temp\UnityLockfile'
        if (Test-Path $unityLock) { Remove-Item -Force $unityLock -ErrorAction SilentlyContinue; Write-Host "removed stale $unityLock" }
    }
    if (-not (Get-Process git -ErrorAction SilentlyContinue)) {
        foreach ($repo in @(Get-Watched)) {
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

function Invoke-OtherGate {
    # Returns the other repo's gate exit code: its own gate script, or (unconfigured) AssetLab's unittest suite.
    if (-not $OtherGate) { return (Invoke-AssetLabSuite) }
    powershell -NoProfile -File $OtherGate -Full *>&1 | Out-Host
    return $LASTEXITCODE
}

function Invoke-Gates([bool]$withOther, [bool]$gpu = $false) {
    # $gpu adds -Gpu to this repo's own gate (a configured repo after a `GPU: yes` task); the other gate never gets it.
    [string[]]$gateArgs = if ($gpu) { '-Full', '-Gpu' } else { '-Full' }   # an array: a lone string would not splat
    powershell -NoProfile -File $Gate @gateArgs *>&1 | Out-Host
    if ($LASTEXITCODE -ne 0) { return 'RED' }
    if ($withOther -and (Test-Path (Join-Path $AssetLab '.git'))) {
        if ((Invoke-OtherGate) -ne 0) { return "RED ($(Split-Path $AssetLab -Leaf))" }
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
        py -3.14 $RoadmapTool --roadmap $Roadmap --brief $task.Id --contract $Prompt --out $promptFile | Out-Host
        if ($LASTEXITCODE -ne 0) { return @{ TimedOut = $false; LaunchError = "no brief for $($task.Id)" } }
        $sessionArgs = @('--session-id', $task.Session)
    }
    $argv = @('-p') + $sessionArgs + @('--model', $Model, '--effort', $Effort, '--output-format', 'stream-json', '--verbose',
              '--setting-sources', '"project,local"', '--strict-mcp-config', '--tools', "`"$SessionTools`"",
              '--permission-mode', 'bypassPermissions', '--settings', "`"$LoopSettings`"")
    if ($task.Borrow) { $argv += @('--add-dir', "`"$AssetLab`"") }   # only a task that may write the other repo is given it
    try {
        # cmd does the stdin redirect: npm's claude.cmd gets an empty stdin from -RedirectStandardInput.
        $line = "/d /s /c `"`"$ClaudeExe`" $($argv -join ' ') < `"$promptFile`"`""
        $p = Start-Process -FilePath $env:ComSpec -ArgumentList $line -WorkingDirectory $Root -NoNewWindow -PassThru `
            -ErrorAction Stop -RedirectStandardOutput $transcript -RedirectStandardError "$transcript.err"
    } catch { return @{ TimedOut = $false; LaunchError = "$($_.Exception.Message)" } }
    $timedOut = -not $p.WaitForExit([int]($SessionMinutes * 60000))
    if ($timedOut) { taskkill /T /F /PID $p.Id | Out-Null }
    py -3.14 (Join-Path $PSScriptRoot 'loop_usage.py') $transcript $task.Id (Join-Path $Transcripts 'usage.csv') | Out-Host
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
function Get-OtherProtectedHit([string]$before) {
    # The other repo's new commits, against that repo's own protected list.
    if (-not $OtherProtectedRe -or -not $before -or -not (Test-Path (Join-Path $AssetLab '.git'))) { return '' }
    "$(git -C $AssetLab log --format= --name-only --no-renames "$before..HEAD" | Where-Object { $_ -match $OtherProtectedRe } | Select-Object -First 1)"
}
function Get-Violation([hashtable]$task) {
    # '' when the task's commits break no rule, else the FAIL detail.
    $hit = Get-ProtectedHit $task.Before
    if ($hit) { return "protected file: $hit" }
    $hit = Get-OtherProtectedHit $task.BeforeLab
    if ($hit) { return "protected file in ${OtherName}: $hit" }
    $hit = Get-ReviewTick $task.Before
    if ($hit) { return "ticked a REVIEW.md line (only the owner may): $hit" }
    return ''
}
function Get-ReviewTick([string]$before) {
    # Only the owner ticks a REVIEW.md line. A commit that adds or changes a line to ticked is a self-approval.
    "$(git -C $Root log -p --format= --no-renames "$before..HEAD" -- $ReviewFile | Where-Object { $_ -match '^\+\s*[-*] \[[xX]\]' } | Select-Object -First 1)".Trim()
}
function Undo-Commits([string]$id, [string]$before, [string]$branch) {
    # A task that did not complete leaves no ungated commit (or ticked box) for the next one to build on. Its commits
    # go to a branch. The borrowed repo is undone the same way by Close-Borrow.
    if ((Get-Head $Root) -eq $before) { return '' }
    Save-Leftovers "skip $id" $false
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
    $holds = py -3.14 $ReviewTool --roadmap $Roadmap --halted $HaltedFile --out $HeldFile | ConvertFrom-Json
    if (-not $holds) { Write-Host 'review_hold.py failed; stopping.'; exit 1 }
    foreach ($h in @($holds.held | Where-Object { $_ })) { Write-Host "   holding $($h.id): $($h.why)" }
    return $holds
}

function Invoke-Pick([string]$excludeOther) {
    $pickArgs = @('--roadmap', $Roadmap, '--next', '--halted', $HeldFile, '--other-repo', $OtherRel)
    if ($excludeOther) { $pickArgs += @('--exclude-other', $excludeOther) }
    $next = py -3.14 $RoadmapTool @pickArgs | ConvertFrom-Json
    if (-not $next) { Write-Host 'roadmap_task.py --next failed; stopping.'; exit 1 }
    return $next
}

function Enter-Borrow([string]$id) {
    # Takes the other repo's tree mutex without waiting: $false when its own loop (or another borrower) holds it.
    # Remembers the task and the other repo's HEAD, which Close-Borrow restores.
    if (-not (Enter-Mutex $OtherTreeMutex 0)) { return $false }
    $script:Borrowed = $true; $script:BorrowId = $id; $script:BorrowBefore = "$(Get-Head $AssetLab)"
    return $true
}
function Exit-Borrow {
    if ($Borrowed) { Exit-Mutex $OtherTreeMutex; $script:Borrowed = $false }
}
function Stop-OtherUntouched([string]$id, [string]$before) {
    # The other repo's HEAD no longer descends from the one before the task (history rewritten): nothing there is touched.
    Add-LogRow @($i, 'HALT', "$id left $OtherName ($AssetLab) UNTOUCHED: its HEAD is not a descendant of $before; fix it by hand", 'skipped', 'kept')
    Write-Host "ALERT: $OtherName HEAD is not a descendant of $before; its tree, stash and HEAD were left untouched. Stopping."
    Exit-Borrow
    exit 1
}
function Undo-OtherCommits([string]$before, [string]$branch) {
    git -C $AssetLab branch -f $branch HEAD | Out-Host
    if ($LASTEXITCODE -ne 0) { Write-Host "Could not keep the $OtherName commits on a branch; stopping."; exit 1 }
    git -C $AssetLab reset --hard -q $before | Out-Host
    return "; its $OtherName commits kept on $branch"
}
function Close-Borrow([bool]$keep, [string]$branch = '') {
    # The one way out of a borrow, for every path (the night's finally block included). The other repo is left clean, on the
    # HEAD from before the task, or, when $keep (this run proved its gate green), on the task's commits. Only while the tree
    # mutex is held, and only when that HEAD descends from the old one; if not, nothing is touched. Returns a log suffix.
    if (-not $Borrowed -or $script:Closing) { return '' }
    $script:Closing = $true   # an exit below runs the finally block, which must not start over
    $id = $BorrowId; $before = $BorrowBefore; $note = ''
    if (-not $branch) { $branch = "loop-failed/$id" }
    $undo = -not $keep -and $before -and ("$(Get-Head $AssetLab)" -ne $before)
    if ($undo) {
        git -C $AssetLab merge-base --is-ancestor $before HEAD
        if ($LASTEXITCODE -ne 0) { Stop-OtherUntouched $id $before }
    }
    Save-Stash $AssetLab "loop $Name`: skip $id"
    if ($undo) { $note = Undo-OtherCommits $before $branch }
    Exit-Borrow
    $script:Closing = $false
    return $note
}
function Abandon-Task($task) {
    # A borrowed task a usage limit ends the run for is not resumed in a later launch: both repos go back, nothing is remembered.
    $note = Undo-Commits $task.Id $task.Before "loop-failed/$($task.Id)"
    Save-Leftovers "skip $($task.Id)" $false
    $note += Close-Borrow $false
    Remove-Item $ResumeFile -ErrorAction SilentlyContinue
    return "$note; borrowed task undone, it starts afresh next launch"
}

function Test-BorrowReady {
    # '' when the borrowed repo may be worked in: no Editor open, a clean tree, a green gate (cached by HEAD for the night).
    if (-not (Test-Path (Join-Path $AssetLab '.git'))) { return "$AssetLab is not a git repository" }
    if (-not (Clear-StaleLocks)) { return 'a Unity Editor is open on it' }
    if ((Get-Dirty $AssetLab).Count) { return 'its working tree is dirty' }
    $head = "$(Get-Head $AssetLab)"
    if ($head -eq $OtherGreenHead) { return '' }
    if ((Invoke-OtherGate) -ne 0) { return 'its gate is red' }
    $script:OtherGreenHead = $head
    return ''
}

function Get-NextTask {
    # Picks, then borrows the other repo when the pick writes there. A refused or unfit borrow passes over every task that
    # needs that repo (never halts them) and picks again.
    $holds = Get-ReviewHolds
    $why = $OtherBlocked
    for ($attempt = 0; $attempt -lt 2; $attempt++) {
        $next = Invoke-Pick $why
        if (-not $next.task -or -not $next.borrow) { break }
        if (-not (Enter-Borrow $next.task)) { $why = "$OtherName is in use by its own loop"; continue }
        $unfit = Test-BorrowReady
        if (-not $unfit) { break }
        Exit-Borrow
        $why = $script:OtherBlocked = "$OtherName is not fit to borrow: $unfit"
        Add-LogRow @($i, 'SKIP', "tasks that write $OtherName are skipped tonight: $unfit", 'skipped', 'clean')
    }
    $held = @($holds.held | ForEach-Object { $_.id })
    foreach ($s in @($next.skipped | Where-Object { $_ -and $held -notcontains $_.id })) { Write-Host "   skipping $($s.id): $($s.why)" }
    if (-not $next.task) {
        Write-Host "Nothing left to start. Waiting for you: $($next.owner_run -join ', ')"
        return $null
    }
    return @{ Id = $next.task; Hash = $next.hash; Gpu = [bool]$next.gpu; Borrow = $Borrowed; Session = [guid]::NewGuid().ToString()
              Review = (@($holds.review) -contains $next.task); Before = (Get-Head $Root)
              BeforeLab = $(if ($Borrowed) { "$(Get-Head $AssetLab)" } else { '' }) }
}

function Save-Resume([hashtable]$task) {
    Write-Utf8 $ResumeFile (($task + @{ Head = (Get-Head $Root) }) | ConvertTo-Json)
}
function Read-Resume {
    # The task a usage limit interrupted in an earlier launch, or $null: there is none, somebody committed since, or it
    # borrowed the other repo. A task that borrows is never resumed across launches (a file that says Borrow, or an
    # old-format one without the field, is discarded; neither repo is touched, the owner sees any leftover in Root).
    if (-not (Test-Path $ResumeFile)) { return $null }
    $r = Get-Content $ResumeFile -Raw -Encoding UTF8 | ConvertFrom-Json
    if ($null -eq $r.PSObject.Properties['Borrow'] -or $r.Borrow) {
        Write-Host "Discarding the resume file of $($r.Id): a task that may write $OtherName is not resumed in a later launch. Nothing was touched."
        Remove-Item $ResumeFile; return $null
    }
    if ($r.Head -ne (Get-Head $Root)) {
        Write-Host "HEAD moved since $($r.Id) was interrupted; it will start afresh."
        Remove-Item $ResumeFile; return $null
    }
    return @{ Id = $r.Id; Hash = $r.Hash; Gpu = [bool]$r.Gpu; Borrow = $false; Session = $r.Session; Review = [bool]$r.Review
              Before = $r.Before; BeforeLab = '' }
}

function Stop-CannotLaunch([int]$session, [string]$why) {
    # Not a task failure: no task is skipped and the night ends at once instead of burning -MaxFailures.
    Add-LogRow @($session, 'HALT', "cannot launch claude: $why", 'skipped', 'clean')
    Write-Host "Cannot launch claude ($why); stopping."
    exit 1
}

function Save-Stash([string]$repo, [string]$message) {
    if ((Get-Dirty $repo).Count) { git -C $repo stash push -u -m "$message $(Get-Date -Format s)" -- . ':!planning/LOOP_LOG.md' | Out-Null }
}
function Save-Leftovers([string]$why, [bool]$withOther = $true) {
    Save-Stash $Root "loop $why"
    if ($withOther -and $Borrowed) { Save-Stash $AssetLab "loop $Name`: $why" }
}

function Start-Instance {
    # One runner per Root, and nothing is touched until nobody else is borrowing Root's checkout.
    if (-not (Enter-Mutex $LoopMutex)) { Write-Host "A loop already runs on $Root. Nothing was changed."; exit 2 }
    $busy = "$Name's checkout $Root is borrowed by another loop for one task; waiting for it (until the stop time)."
    if (-not (Wait-Mutex $TreeMutex $busy $deadline)) { Write-Host "Still borrowed at the stop time; nothing was changed."; exit 2 }
    New-Item -ItemType Directory -Force $Transcripts | Out-Null
}

# ---------------------------------------------------------------- preflight
$deadline = Get-Deadline $StopAt
Start-Instance
if (-not (Clear-StaleLocks)) { Write-Host 'Close the Unity Editor first (the gate runs in batch).'; exit 2 }
$task = Read-Resume
$resuming = [bool]$task
if (-not $resuming -and (Get-Dirty $Root).Count) { Write-Host "The working tree of $Name is dirty; commit or stash first."; exit 2 }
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
    $g = Invoke-Gates $false   # this repo only: the other one is gated when a task borrows it
    if ($g -ne 'green') { Add-LogRow @(0, 'HALT', 'HEAD is red before the night', $g, 'clean'); exit 1 }
}

# ---------------------------------------------------------------- the night
$failures = 0; $done = 0; $i = 0; $wokeAt = [datetime]::MinValue; $Closing = $false
try {   # whatever ends the night, a borrow is closed on the way out (Close-Borrow)
while ($done -lt $MaxTasks) {
    if (-not $resuming) { $null = Close-Borrow $false }   # normally closed already
    if ((Get-Date) -ge $deadline) {
        if ($Borrowed) { Add-LogRow @($i, 'USAGE', "$($task.Id) stop time reached$(Abandon-Task $task)", 'skipped', 'clean') }
        Write-Host "Stop time $StopAt reached."; break
    }
    if (-not (Clear-StaleLocks)) { Write-Host 'An Editor opened on a project of this loop; stopping.'; exit 1 }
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
        $secs = Get-UsageSleepSec $o.Text
        $wake = (Get-Date).AddSeconds($secs)
        $tooSoon = ((Get-Date) - $wokeAt).TotalSeconds -lt $MinSecBetweenLimits
        $ends = $tooSoon -or $wake -ge $deadline
        $note = ''; $next = if ($Borrowed) { '' } else { "; the next launch continues $id" }
        if (-not $Borrowed) { Save-Resume $task } elseif ($ends) { $note = Abandon-Task $task }
        Add-LogRow @($i, 'USAGE', "$id waits ${secs}s until $($wake.ToString('yyyy-MM-dd HH:mm'))$note", 'skipped', 'kept')
        if ($tooSoon) { Write-Host "Still limited right after waking$next."; break }
        if ($wake -ge $deadline) { Write-Host "The limit resets after the stop time$next."; break }
        Start-Sleep -Seconds $secs
        $wokeAt = Get-Date; $resuming = $true
        continue
    }
    elseif ($wasResumed -and $o.Lost) {
        if (Test-Proof $id $task.Before) {
            Save-Leftovers "lost session $id" $false; Remove-Item $ResumeFile -ErrorAction SilentlyContinue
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

    $violation = Get-Violation $task
    if ($violation) { $o.Status = 'FAIL'; $detail = $violation }
    if ($o.Status -eq 'TASK_COMPLETE') {
        $why = Test-Proof $id $task.Before
        if ($why) { $o.Status = 'FAIL'; $detail = "unproven: $why" }
        else {
            $moved = $Borrowed -and ("$(Get-Head $AssetLab)" -ne $task.BeforeLab)
            $verdict = Invoke-Gates $moved ([bool]$Config -and [bool]$task.Gpu)
            if ($moved -and $verdict -eq 'green') { $OtherGreenHead = "$(Get-Head $AssetLab)" }
            if ($verdict -ne 'green' -and $Borrowed) { $o.Status = 'FAIL'; $detail = "gate $verdict after a task that wrote $OtherName" }   # set aside, the night goes on
            elseif ($verdict -ne 'green') {
                Add-LogRow @($i, 'TASK_COMPLETE', "$id $detail; HEAD is red", $verdict, 'clean')
                Write-Host 'Gate red on the new HEAD; stopping (fix by hand before the next night).'; exit 1
            }
        }
    }
    $branch = "loop-failed/$id$(if ($violation) { '-protected' })"
    if ($o.Status -ne 'TASK_COMPLETE') { $detail += Undo-Commits $id $task.Before $branch }
    $detail += Close-Borrow ($o.Status -eq 'TASK_COMPLETE') $branch   # the other repo: undone, or kept because its gate was green
    $tree = if (@(Get-Watched | ForEach-Object { Get-Dirty $_ }).Count) { 'DIRTY' } else { 'clean' }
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
    # An API error says nothing about the task. Nor does a timeout on a GPU task: it was probably waiting for the lock.
    if ($o.Status -ne 'ERROR' -and -not ($o.Status -eq 'TIMEOUT' -and $task.Gpu)) {
        $halted = Read-Halted
        $halted[$id] = @{ hash = $task.Hash; reason = "$($o.Status) $detail".Trim(); time = (Get-Date -Format s) }
        Save-Halted $halted
    }
    if ($failures -ge $MaxFailures) { Write-Host "$failures failed sessions in a row; stopping."; exit 1 }
}
} finally { $null = Close-Borrow $false }
Write-Host "Done: $done task(s) completed. Halted tasks: $((Read-Halted).Keys -join ', ') ($HaltedFile)."
exit 0
