<#
.SYNOPSIS
  The gate (this repo's `make check`): the helper scripts' tests, then compile + EditMode tests; -Full adds PlayMode and the Slow tests.
.DESCRIPTION
  Project closed  -> `unity test` starts its own batch Editor per mode (a compile error fails the run, exit 6).
  Project open    -> `unity recompile` against the open Editor, then the tests run inside it through the
                     Pipeline package. The open Editor must not be in Play mode.
  Reports and Unity logs go to Logs/gate/ (gitignored) so a headless session can read why a run failed;
  a batch failure also prints the failing tests.
  -Live adds the live tests (category "Live") of both modes against the running release stack, with or without -Full.
  No live test in a mode is not a failure; the run prints how many it found.
  The default is the quick inner-loop run, EditMode only (-Fast is its old name and changes nothing).
  -Full adds PlayMode and the slow EditMode tests (category "Slow", e.g. the asset builders' rebuild checks), which the
  quick run leaves out. A commit needs a green -Full gate (D-031). -Full fails if it finds no Slow test, so they cannot
  silently stop running.
  The loop runner's own tests take minutes, so they run only when a loop script has uncommitted changes (D-020), and
  gpu-run's, unity_lock's and new-worktree's only when they have; -LoopTests forces all four.
  Render tests rewrite their PNGs in docs/review on every run. A committed one that was unchanged before the gate is put
  back afterwards (D-021).
#>
param([switch]$Full, [switch]$Live, [switch]$Fast, [switch]$LoopTests)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'unity_lock.ps1')
$Root    = Split-Path $PSScriptRoot -Parent
$Reports = Join-Path $Root 'Logs/gate'
$TestTimeoutSec = 900
$LoopScripts = @('run-loop.ps1', 'check.ps1', 'loop.settings.json', 'loop_prompt.md', 'loop_usage.py', 'loop_stop_hook.py', 'test_loop_stop_hook.py',
                 'review_hold.py', 'test_review_hold.py', 'fake_claude.py', 'roadmap_task.py', 'check_roadmap.py', 'test_run_loop.py', 'engine-upgrade.ps1') | ForEach-Object { "scripts/$_" }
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

# The roadmap lint (check_roadmap.py) left the gate on 2026-12-09: planning/ROADMAP.md is retired; tasks are specs.
Invoke-Step 'loop hook tests' { py -3.14 -m unittest discover -q -s $PSScriptRoot -p 'test_loop_stop_hook.py' }
Invoke-Step 'review hold tests' { py -3.14 -m unittest discover -q -s $PSScriptRoot -p 'test_review_hold.py' }
if ($LoopTests -or (Test-ScriptsChanged $LoopScripts)) {
    Invoke-Step 'loop runner tests' { py -3.14 -m unittest discover -q -s $PSScriptRoot -p 'test_run_loop.py' }
}
if ($LoopTests -or (Test-ScriptsChanged 'scripts/gpu-run.ps1', 'scripts/test_gpu_run.py')) {
    Invoke-Step 'gpu-run tests' { py -3.14 -m unittest discover -q -s $PSScriptRoot -p 'test_gpu_run.py' }
}
if ($LoopTests -or (Test-ScriptsChanged 'scripts/unity_lock.ps1', 'scripts/test_unity_lock.py')) {
    Invoke-Step 'unity lock tests' { py -3.14 -m unittest discover -q -s $PSScriptRoot -p 'test_unity_lock.py' }
}
if ($LoopTests -or (Test-ScriptsChanged 'scripts/new-worktree.ps1', 'scripts/test_new_worktree.py')) {
    Invoke-Step 'new-worktree tests' { py -3.14 -m unittest discover -q -s $PSScriptRoot -p 'test_new_worktree.py' }
}

$editorOpen = Test-UnityProjectOpen -Root $Root   # only a lockfile an Editor holds counts (unity_lock.ps1)
$modes = if ($Full) { @('EditMode', 'PlayMode') } else { @('EditMode') }
# Live tests are [Explicit, Category("Live")]: a plain run skips them; -Live adds a run per mode selecting them.
$LiveReports = [ordered]@{ EditMode = 'live.xml'; PlayMode = 'live_playmode.xml' }
# Slow tests are [Explicit, Category("Slow")] EditMode tests: the quick run skips them; -Full adds a run selecting them.
$SlowReport = 'slow.xml'
$MissingTestsExit = 15

function Invoke-OpenEditorTests([string]$mode) {
    # EditMode runs synchronously (non-zero exit on a failure). PlayMode must run async: start, then poll.
    $ErrorActionPreference = 'Continue'   # PS 5.1 turns native stderr into terminating errors under 'Stop'
    if ($mode -eq 'EditMode') {
        unity command test run --mode editor --include-explicit false --timeout $TestTimeoutSec --project-path $Root
        return
    }
    Invoke-AsyncTests $mode @('--include-explicit', 'false')
}

function Invoke-AsyncTests([string]$mode, [string[]]$selection, [int]$minTotal = 0) {
    # Unlike a synchronous run, an async one that selects no test succeeds, unless $minTotal asks for at least that many.
    $ErrorActionPreference = 'Continue'
    $cliMode = if ($mode -eq 'EditMode') { 'editor' } else { 'playmode' }
    unity command test run --mode $cliMode --async-tests true @selection --project-path $Root | Out-Null
    if ($LASTEXITCODE -ne 0) { Write-Host "$mode run did not start"; return }   # the status would be the previous run's
    $deadline = (Get-Date).AddSeconds($TestTimeoutSec)
    do {
        Start-Sleep -Seconds 3
        $s = unity command test status --detail failures --project-path $Root --format json 2>$null | ConvertFrom-Json
    } while ($s.status -ne 'completed' -and (Get-Date) -lt $deadline)
    if ($s.status -ne 'completed') { Write-Host "$mode run timed out"; $global:LASTEXITCODE = 14; return }
    $s.results | ForEach-Object { Write-Host "FAIL $($_.fullName): $($_.message)" }
    Write-Host "${mode}: $($s.summary.passed) passed, $($s.summary.failed) failed of $($s.summary.total)"
    $global:LASTEXITCODE = if ($s.summary.failed -gt 0) { 8 } else { 0 }   # total 0 = no such tests yet
    if ($s.summary.total -lt $minTotal) { Write-Host "$mode ran $($s.summary.total) test(s), expected at least $minTotal"; $global:LASTEXITCODE = $MissingTestsExit }
}

function Show-Failures([string]$xml) {
    if (-not (Test-Path $xml)) { return }
    ([xml](Get-Content $xml -Raw)).SelectNodes("//test-case[@result='Failed']") |
        ForEach-Object { Write-Host "FAIL $($_.fullname): $($_.failure.message.'#cdata-section')" }
}

function Invoke-BatchCategoryTests([string]$mode, [string]$category, [string]$report, [int]$minTotal = 0) {
    $xml = Join-Path $Reports $report
    Remove-Item -LiteralPath $xml -ErrorAction SilentlyContinue   # never count a previous run's tests
    unity test $Root --mode $mode --timeout $TestTimeoutSec --output $xml -- -testCategory $category
    $code = $LASTEXITCODE
    Show-Failures $xml
    $total = if (Test-Path $xml) { [int]([xml](Get-Content $xml -Raw)).'test-run'.total } else { 0 }
    Write-Host "$category ${mode}: $total test(s) ran"
    if ($code -eq 0 -and $total -lt $minTotal) { Write-Host "expected at least $minTotal"; $code = $MissingTestsExit }
    $global:LASTEXITCODE = $code
}

if ($editorOpen) {
    Invoke-Step 'compile (open Editor)' { unity recompile --project-path $Root --strict }
    foreach ($m in $modes) { Invoke-Step "$m tests (open Editor)" { Invoke-OpenEditorTests $m } }
    if ($Full) {
        Invoke-Step 'Slow EditMode tests (open Editor)' {
            Invoke-AsyncTests 'EditMode' @('--filter', 'Slow', '--filter-type', 'Category', '--include-explicit', 'true') 1
        }
    }
    if ($Live) {
        foreach ($m in $LiveReports.Keys) {
            Invoke-Step "Live $m tests (open Editor)" {
                Invoke-AsyncTests $m @('--filter', 'Live', '--filter-type', 'Category', '--include-explicit', 'true')
            }
        }
    }
} else {
    foreach ($m in $modes) {
        Invoke-Step "$m tests (batch)" {
            unity test $Root --mode $m --timeout $TestTimeoutSec --output (Join-Path $Reports "$m.xml") -- -logFile (Join-Path $Reports "$m.log")
            $code = $LASTEXITCODE
            Show-Failures (Join-Path $Reports "$m.xml")
            $global:LASTEXITCODE = $code
        }
    }
    if ($Full) { Invoke-Step 'Slow EditMode tests (batch)' { Invoke-BatchCategoryTests 'EditMode' 'Slow' $SlowReport 1 } }
    if ($Live) {
        foreach ($m in $LiveReports.Keys) { Invoke-Step "Live $m tests (batch)" { Invoke-BatchCategoryTests $m 'Live' $LiveReports[$m] } }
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
