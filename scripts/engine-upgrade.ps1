<#
.SYNOPSIS
  Move the demo to engine release X.Y.Z: worktree to the new tag, wipe the demo volume, rebuild, re-seed,
  regenerate the DTOs, run the gate. A breaking API change shows up as a compile error in the gate.
.EXAMPLE
  scripts\engine-upgrade.ps1 0.2.0
#>
param([Parameter(Mandatory)][ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version)
. "$PSScriptRoot\_engine.ps1"

$old = Get-EngineTag
$new = "engine-v$Version"
Get-TagSha $new | Out-Null

if (Test-Path $ReleaseWt) {
    Push-Location $ReleaseWt
    try { docker compose down -v } finally { Pop-Location }   # -v: the demo volume only (project-scoped)
    git -C $ReleaseWt checkout --detach $new
    if ($LASTEXITCODE -ne 0) { throw "checkout of $new failed" }
    Remove-Item -Recurse -Force (Join-Path $ReleaseWt '.venv') -ErrorAction SilentlyContinue
}
Set-Content -Path (Join-Path $RepoRoot 'ENGINE_VERSION') -Value $Version -NoNewline

& "$PSScriptRoot\engine-up.ps1"
& "$PSScriptRoot\gen-api.ps1"
Write-Host "API changes $old -> ${new}:"
git -C $EngineRepo diff --stat $old $new -- contracts/
& "$PSScriptRoot\check.ps1" -Full
exit $LASTEXITCODE
