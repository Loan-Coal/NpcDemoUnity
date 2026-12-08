<#
.SYNOPSIS
  Bring up the demo engine stack at the tag pinned in ENGINE_VERSION, then seed it.
.DESCRIPTION
  Uses the worktree ..\_work\NPCSystem\npc-engine-release (created on first run). Compose names the project after that
  folder, so the containers and the Neo4j volume are separate from the dev, test and loop stacks.
  -NoSeed skips seeding (the seed is idempotent, so re-running is safe).
#>
param([switch]$NoSeed)
. "$PSScriptRoot\_engine.ps1"

$tag = Get-EngineTag
$sha = Get-TagSha $tag

if (-not (Test-Path $ReleaseWt)) {
    git -C $EngineRepo worktree add --detach $ReleaseWt $tag
    if ($LASTEXITCODE -ne 0) { throw "git worktree add failed" }
}
$head = (git -C $ReleaseWt rev-parse --short HEAD).Trim()
if ($head -ne $sha) { throw "$ReleaseWt is at $head, not $tag ($sha). Run scripts\engine-upgrade.ps1." }

$envFile = Join-Path $ReleaseWt '.env'
if (-not (Test-Path $envFile)) { Copy-Item (Join-Path $EngineRepo '.env') $envFile }

Assert-PortFree
Push-Location $ReleaseWt
try {
    $env:BUILD_SHA = $sha
    docker compose up -d --build
    if ($LASTEXITCODE -ne 0) { throw "docker compose up failed" }
} finally { Pop-Location }

Wait-Health $sha | Out-Null
Write-Host "engine $tag ($sha) healthy on 127.0.0.1:8000"

if (-not $NoSeed) {
    $py = Join-Path $ReleaseWt '.venv\Scripts\python.exe'
    if (-not (Test-Path $py)) {
        py -3.14 -m venv (Join-Path $ReleaseWt '.venv')
        & $py -m pip install --quiet -e $ReleaseWt
        if ($LASTEXITCODE -ne 0) { throw "pip install of the release worktree failed" }
    }
    $key = (Select-String -Path $envFile -Pattern '^API_KEY_SECRET=(.+)$').Matches[0].Groups[1].Value
    $env:NPC_BASE_URL = 'http://127.0.0.1:8000'
    $env:NPC_API_KEY = $key
    Push-Location $ReleaseWt
    try {
        & $py -m demo_game.seeds.seed
        if ($LASTEXITCODE -ne 0) { throw "seeding failed" }
    } finally { Pop-Location }
    Write-Host "seeded from $tag"
}
