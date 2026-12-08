<#
.SYNOPSIS
  Add a git worktree under ..\_work and copy the main checkout's Library into it, so that the first Unity run
  there skips the full reimport (D-031).
.DESCRIPTION
  The folder is _work\<main checkout's name>\<Name>, beside the main checkout. An existing branch is checked out as it is; a new one starts from main.
  Lock, pid and temp files of the Library are left out. It refuses while an Editor has the main checkout open, because
  a Library copied while Unity writes it can be corrupt.
  When the work has landed: git worktree remove <folder>.
.EXAMPLE
  scripts\new-worktree.ps1 neckline fix/g73a-neckline
#>
param(
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9][A-Za-z0-9._-]*$')][string]$Name,
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9]')][string]$Branch
)
$ErrorActionPreference = 'Stop'
$BaseBranch = 'main'
$RobocopyFailure = 8   # robocopy: 0 to 7 are kinds of success

function Stop-Refused([string]$why) { Write-Host "new-worktree: $why" -ForegroundColor Red; exit 1 }

$first = @(git -C $PSScriptRoot worktree list --porcelain)[0]   # git lists the main checkout first
if ($LASTEXITCODE -ne 0 -or $first -notmatch '^worktree (.+)$') { Stop-Refused 'git cannot list the worktrees' }
$main = [IO.Path]::GetFullPath($Matches[1])
$target = Join-Path (Split-Path $main -Parent) "_work\$(Split-Path $main -Leaf)\$Name"
$library = Join-Path $main 'Library'

if (Test-Path -LiteralPath $target) { Stop-Refused "$target already exists" }
if (Test-Path -LiteralPath (Join-Path $main 'Temp\UnityLockfile')) { Stop-Refused "an Editor has $main open; close it first" }

git -C $main show-ref --verify --quiet "refs/heads/$Branch"
if ($LASTEXITCODE -eq 0) { git -C $main worktree add -q $target $Branch }
else { git -C $main worktree add -q -b $Branch $target $BaseBranch }
if ($LASTEXITCODE -ne 0) { Stop-Refused 'git worktree add failed' }

if (Test-Path -LiteralPath $library) {
    robocopy $library (Join-Path $target 'Library') /MIR /MT /R:1 /W:1 /NFL /NDL /NJH /NJS /NP `
        /XF '*-lock' '*.lock' '*.pid' /XD (Join-Path $library 'TempArtifacts') | Out-Host
    if ($LASTEXITCODE -ge $RobocopyFailure) { Stop-Refused "the Library copy failed (robocopy $LASTEXITCODE); delete $target\Library before Unity opens it" }
} else { Write-Host "No Library in ${main}: the first Unity run will import everything." }
Write-Host "Worktree ready: $target ($Branch)"
exit 0
