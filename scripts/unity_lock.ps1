# unity_lock.ps1 - dot-sourced by check.ps1. Windows PowerShell 5.1.
# A running Unity Editor (interactive or batch) keeps Temp\UnityLockfile open. A lockfile nothing holds was left by a
# crashed or killed Editor: read as "open", it sent the gate looking for an Editor that was not there ("No Pipeline
# instance found", orchestrator night of 2026-12-09, G7.5). Tests: scripts/test_unity_lock.py.

$script:ProjectPathRe = '(?i)-projectpath\s+(?:"([^"]+)"|(\S+))'

function Get-NormalPath([string]$Path) { return ([IO.Path]::GetFullPath($Path)).TrimEnd('\', '/') }

function Test-UnityProcessOnProject {
    # $true when one of the Unity.exe command lines names this project in -projectPath.
    param([string]$Root, [object[]]$Processes)
    $want = Get-NormalPath $Root
    foreach ($p in @($Processes)) {
        if ("$($p.CommandLine)" -notmatch $script:ProjectPathRe) { continue }
        $path = if ($Matches[1]) { $Matches[1] } else { $Matches[2] }
        if ((Get-NormalPath $path) -ieq $want) { return $true }
    }
    return $false
}

function Test-UnityProjectOpen {
    # $true when an Editor has the project: a Unity.exe on it, or a lockfile some process holds. A lockfile neither
    # explains is removed, so the gate takes the batch path. -UnityProcesses replaces the process list (tests).
    param([Parameter(Mandatory = $true)][string]$Root, [object[]]$UnityProcesses)
    $lock = Join-Path $Root 'Temp\UnityLockfile'
    if (-not (Test-Path -LiteralPath $lock)) { return $false }
    if (-not $PSBoundParameters.ContainsKey('UnityProcesses')) {
        $UnityProcesses = @(Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" -ErrorAction SilentlyContinue)
    }
    if (Test-UnityProcessOnProject -Root $Root -Processes $UnityProcesses) { return $true }
    try {
        $fs = [IO.File]::Open($lock, 'Open', 'ReadWrite', 'None')
        $fs.Dispose()
        [IO.File]::Delete($lock)
    } catch [IO.IOException], [UnauthorizedAccessException] { return $true }   # held, or not deletable: treat as open
    Write-Host 'Removed a stale Temp\UnityLockfile (no Editor holds it): running the tests in batch mode.'
    return $false
}
