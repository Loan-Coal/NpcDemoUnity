# Shared helpers for the engine scripts. Dot-source it: . "$PSScriptRoot\_engine.ps1"
$ErrorActionPreference = 'Stop'
$RepoRoot   = Split-Path $PSScriptRoot -Parent
# The sibling repos sit beside the main checkout, also when this runs from a worktree under _work.
$MainGitDir = git -C $RepoRoot rev-parse --path-format=absolute --git-common-dir
if ($LASTEXITCODE -ne 0 -or -not $MainGitDir) { throw "git cannot find the main checkout of $RepoRoot" }
$Siblings   = Split-Path (Split-Path $MainGitDir -Parent) -Parent
$EngineRepo = Join-Path $Siblings 'NPCSystem'
$ReleaseWt  = Join-Path $Siblings '_work\NPCSystem\npc-engine-release'
$HealthUrl  = 'http://127.0.0.1:8000/health'
$HealthTimeoutSec = 240

function Get-EngineTag {
    $v = (Get-Content (Join-Path $RepoRoot 'ENGINE_VERSION') -Raw).Trim()
    if ($v -notmatch '^\d+\.\d+\.\d+$') { throw "ENGINE_VERSION must be X.Y.Z, got '$v'" }
    return "engine-v$v"
}

function Get-TagSha([string]$tag) {
    $sha = git -C $EngineRepo rev-parse --short "$tag^{commit}" 2>$null
    if ($LASTEXITCODE -ne 0 -or -not $sha) {
        throw "Tag $tag does not exist in $EngineRepo. Cut it on a commit where 'make check' is green: git -C $EngineRepo tag $tag <sha>"
    }
    return $sha.Trim()
}

function Assert-PortFree {
    $owners = docker ps --filter 'publish=8000' --format '{{.Names}}'
    $foreign = @($owners | Where-Object { $_ -and $_ -notlike 'npc-engine-release*' })
    if ($foreign.Count -gt 0) {
        throw "Port 8000 is held by $($foreign -join ', '). Stop the dev/loop stack first: one stack at a time."
    }
}

function Wait-Health([string]$expectedSha) {
    $deadline = (Get-Date).AddSeconds($HealthTimeoutSec)
    while ((Get-Date) -lt $deadline) {
        try {
            $r = Invoke-RestMethod -Uri $HealthUrl -TimeoutSec 3
            $ver = if ($r.data) { $r.data.version } else { $r.version }
            if ($ver -eq $expectedSha) { return $r }
            throw "/health reports version '$ver', expected '$expectedSha' (another build is answering)"
        } catch [System.Net.WebException] {
            Start-Sleep -Seconds 3
        }
    }
    throw "/health did not answer within $HealthTimeoutSec s"
}
