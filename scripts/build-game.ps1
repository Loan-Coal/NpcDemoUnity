<#
.SYNOPSIS
  Builds the Thornfield scene and writes Builds/Windows/Thornfield.exe (batchmode, project must be closed).
#>
[CmdletBinding()]
param([int]$TimeoutSec = 1800)

$ErrorActionPreference = 'Stop'
$Root = Split-Path -Parent $PSScriptRoot
$Exe = Join-Path $Root 'Builds/Windows/Thornfield.exe'
$Log = Join-Path $Root 'Logs/build-game.log'
New-Item -ItemType Directory -Force (Split-Path $Log) | Out-Null
if (Test-Path $Exe) { Remove-Item $Exe -Force }

unity run $Root --timeout $TimeoutSec --log-file $Log -- -buildTarget Win64 -executeMethod NpcDemo.Editor.Build.PlayerBuild.Build
if ($LASTEXITCODE -ne 0) { Write-Error "Unity build failed (exit $LASTEXITCODE), see $Log"; exit $LASTEXITCODE }
if (-not (Test-Path $Exe)) { Write-Error "Thornfield.exe was not written, see $Log"; exit 1 }
Write-Host "Built $Exe"
exit 0
