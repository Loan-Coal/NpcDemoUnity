<#
.SYNOPSIS
  The gate (this repo's `make check`): roadmap lint, then compile + EditMode tests; -Full adds the PlayMode tests.
.DESCRIPTION
  Project closed  -> `unity test` starts its own batch Editor per mode (a compile error fails the run, exit 6).
  Project open    -> `unity recompile` against the open Editor, then the tests run inside it through the
                     Pipeline package. The open Editor must not be in Play mode.
  Reports and Unity logs go to Logs/gate/ (gitignored) so a headless session can read why a run failed;
  a batch failure also prints the failing tests.
  -Live adds the live smoke tests (category "Live") against the running release stack.
  The default is the quick inner-loop run, EditMode only (-Fast is its old name and changes nothing).
  -Full adds PlayMode. A commit needs a green -Full gate (D-031).
  The loop runner's own tests take minutes, so they run only when a loop script has uncommitted changes (D-020), and
  gpu-run's and new-worktree's only when they have; -LoopTests forces all three.
  Render tests rewrite their PNGs in docs/review on every run. A committed one that was unchanged before the gate is put
  back afterwards (D-021).
#>
param([switch]$Full, [switch]$Live, [switch]$Fast, [switch]$LoopTests)
$ErrorActionPreference = 'Stop'
$Root    = Split-Path $PSScriptRoot -Parent
$Reports = Join-Path $Root 'Logs/gate'
$TestTimeoutSec = 900
$LoopScripts = @('run-loop.ps1', 'check.ps1', 'loop.settings.json', 'loop_prompt.md', 'loop_usage.py', 'loop_stop_hook.py', 'test_loop_stop_hook.py',
                 'review_hold.py', 'test_review_hold.py', 'fake_claude.py', 'roadmap_task.py', 'check_roadmap.py', 'test_run_loop.py') | ForEach-Object { "scripts/$_" }
New-Item -ItemType Directory -Force $Reports | Out-Null
$failures = @()

function Invoke-Step([string]$name, [scriptblock]$body) {
    Write-Host "== $name"
    & $body
    if ($LASTEXITCODE -ne 0) { $script:failures += "$name (exit $LASTEXITCODE)" }
}

function Test-ScriptsChanged([string[]]$paths) {
    # $true when one of them differs from HEAD, or when git cannot say.
    $changed = @(git -C $Root status --porcelain -- $paths)
    return ($LASTEXITCODE -ne 0) -or ($changed.Count -gt 0)
}

function Get-ChangedRenders { @(git -C $Root -c core.quotepath=off diff --name-only -- docs/review) }
$rendersBefore = Get-ChangedRenders

Invoke-Step 'roadmap lint' { py -3.12 (Join-Path $PSScriptRoot 'check_roadmap.py') }
Invoke-Step 'roadmap lint tests' { py -3.12 -m unittest discover -q -s $PSScriptRoot -p 'test_*roadmap*.py' }
Invoke-Step 'loop hook tests' { py -3.12 -m unittest discover -q -s $PSScriptRoot -p 'test_loop_stop_hook.py' }
Invoke-Step 'review hold tests' { py -3.12 -m unittest discover -q -s $PSScriptRoot -p 'test_review_hold.py' }
if ($LoopTests -or (Test-ScriptsChanged $LoopScripts)) {
    Invoke-Step 'loop runner tests' { py -3.12 -m unittest discover -q -s $PSScriptRoot -p 'test_run_loop.py' }
}
if ($LoopTests -or (Test-ScriptsChanged 'scripts/gpu-run.ps1', 'scripts/test_gpu_run.py')) {
    Invoke-Step 'gpu-run tests' { py -3.12 -m unittest discover -q -s $PSScriptRoot -p 'test_gpu_run.py' }
}
if ($LoopTests -or (Test-ScriptsChanged 'scripts/new-worktree.ps1', 'scripts/test_new_worktree.py')) {
    Invoke-Step 'new-worktree tests' { py -3.12 -m unittest discover -q -s $PSScriptRoot -p 'test_new_worktree.py' }
}

$editorOpen = Test-Path (Join-Path $Root 'Temp\UnityLockfile')
$modes = if ($Full) { @('EditMode', 'PlayMode') } else { @('EditMode') }
# Live smoke tests are [Explicit, Category("Live")]: a plain run skips them; -Live adds a run selecting them.

function Invoke-OpenEditorTests([string]$mode) {
    # EditMode runs synchronously (non-zero exit on a failure). PlayMode must run async: start, then poll.
    $ErrorActionPreference = 'Continue'   # PS 5.1 turns native stderr into terminating errors under 'Stop'
    $explicit = if ($Live) { 'true' } else { 'false' }
    if ($mode -eq 'EditMode') {
        unity command test run --mode editor --include-explicit $explicit --timeout $TestTimeoutSec --project-path $Root
        return
    }
    unity command test run --mode playmode --async-tests true --include-explicit $explicit --project-path $Root | Out-Null
    $deadline = (Get-Date).AddSeconds($TestTimeoutSec)
    do {
        Start-Sleep -Seconds 3
        $s = unity command test status --detail failures --project-path $Root --format json 2>$null | ConvertFrom-Json
    } while ($s.status -ne 'completed' -and (Get-Date) -lt $deadline)
    if ($s.status -ne 'completed') { Write-Host 'PlayMode run timed out'; $global:LASTEXITCODE = 14; return }
    $s.results | ForEach-Object { Write-Host "FAIL $($_.fullName): $($_.message)" }
    Write-Host "PlayMode: $($s.summary.passed) passed, $($s.summary.failed) failed of $($s.summary.total)"
    $global:LASTEXITCODE = if ($s.summary.failed -gt 0) { 8 } else { 0 }   # total 0 = no PlayMode tests yet
}

function Show-Failures([string]$xml) {
    if (-not (Test-Path $xml)) { return }
    ([xml](Get-Content $xml -Raw)).SelectNodes("//test-case[@result='Failed']") |
        ForEach-Object { Write-Host "FAIL $($_.fullname): $($_.failure.message.'#cdata-section')" }
}

if ($editorOpen) {
    Invoke-Step 'compile (open Editor)' { unity recompile --project-path $Root --strict }
    foreach ($m in $modes) { Invoke-Step "$m tests (open Editor)" { Invoke-OpenEditorTests $m } }
} else {
    foreach ($m in $modes) {
        Invoke-Step "$m tests (batch)" {
            unity test $Root --mode $m --timeout $TestTimeoutSec --output (Join-Path $Reports "$m.xml") -- -logFile (Join-Path $Reports "$m.log")
            $code = $LASTEXITCODE
            Show-Failures (Join-Path $Reports "$m.xml")
            $global:LASTEXITCODE = $code
        }
    }
    if ($Live) {
        Invoke-Step 'Live smoke (batch)' {
            unity test $Root --mode EditMode --timeout $TestTimeoutSec --output (Join-Path $Reports 'live.xml') -- -testCategory Live
        }
    }
}

$rewritten = @(Get-ChangedRenders | Where-Object { $rendersBefore -notcontains $_ })
if ($rewritten.Count) {
    git -C $Root checkout -q -- $rewritten
    if ($LASTEXITCODE -ne 0) { $failures += "restore rewritten renders (exit $LASTEXITCODE)" }
    else { Write-Host "put back $($rewritten.Count) committed render(s) the tests rewrote" }
}

if ($failures.Count -gt 0) {
    Write-Host "GATE RED:`n  $($failures -join "`n  ")" -ForegroundColor Red
    Write-Host "Reports: $Reports"
    exit 1
}
Write-Host $(if ($Full) { 'GATE GREEN' } else { 'GATE GREEN (quick, EditMode only; a commit needs -Full)' }) -ForegroundColor Green
