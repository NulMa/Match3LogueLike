param(
    [Parameter(Mandatory = $true)]
    [string]$Task,

    [string]$AgentsRoot = "C:\Unity\agents",
    [switch]$Exec,
    [switch]$PrintOnly
)

$ErrorActionPreference = "Stop"
Import-Module (Join-Path $PSScriptRoot "AgentOps.psm1") -Force

$taskPath = Get-AgentTaskPath -Task $Task
$manifest = Get-Content -Raw -LiteralPath $taskPath | ConvertFrom-Json

$repoRoot = git rev-parse --show-toplevel 2>$null
if (-not $repoRoot) {
    Write-Error "Run this script inside a git repository."
    exit 1
}

$repoName = Split-Path $repoRoot -Leaf
$worktreePath = Join-Path $AgentsRoot "$repoName-$($manifest.lane)-$($manifest.task)"
if (-not (Test-Path -LiteralPath $worktreePath)) {
    Write-Error "Expected worktree not found: $worktreePath"
    exit 1
}

$laneSkills = @{
    ui     = "match3-ui-agent"
    scene  = "match3-scene-agent"
    verify = "match3-verify-agent"
}
$skills = @("match3-parallel-agent")
if ($laneSkills.ContainsKey($manifest.lane)) {
    $skills += $laneSkills[$manifest.lane]
}
$skillText = $skills -join " and "

$prompt = @"
Use the project-local skill(s): $skillText.

Task manifest: $taskPath
Lane: $($manifest.lane)
Goal: $($manifest.goal)

Allowed paths:
$($manifest.allowed_paths -join "`n")

Blocked paths:
$($manifest.blocked_paths -join "`n")

Work only inside the allowed lane. If the task requires a blocked path or unclear design decision, stop and record it as an open question in the handoff.
"@

$codex = (Get-Command codex -ErrorAction Stop).Source
$args = @("--cd", $worktreePath, "--sandbox", "danger-full-access", "--ask-for-approval", "never")
if ($Exec) {
    $args = @("exec") + $args + @($prompt)
}
else {
    $args = $args + @($prompt)
}

Write-Output "Codex worker command:"
Write-Output "$codex $($args -join ' ')"

if ($PrintOnly) {
    exit 0
}

& $codex @args
