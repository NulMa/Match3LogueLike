param(
    [Parameter(Mandatory = $true)]
    [string]$Task,

    [string]$Branch = "",
    [string]$AgentsRoot = "C:\Unity\agents",
    [switch]$AllowMissingHandoff,
    [switch]$Merge
)

$ErrorActionPreference = "Stop"
Import-Module (Join-Path $PSScriptRoot "AgentOps.psm1") -Force

$mainRoot = git rev-parse --show-toplevel 2>$null
if (-not $mainRoot) {
    Write-Error "Run this script inside the main git repository."
    exit 1
}
Set-Location $mainRoot

$taskPath = Get-AgentTaskPath -Task $Task
$manifest = Get-Content -Raw -LiteralPath $taskPath | ConvertFrom-Json

if (-not $Branch) {
    $Branch = "agent/$($manifest.lane)/$($manifest.task)"
}

$repoName = Split-Path $mainRoot -Leaf
$worktreePath = Join-Path $AgentsRoot "$repoName-$($manifest.lane)-$($manifest.task)"

if (-not (Test-Path -LiteralPath $worktreePath)) {
    Write-Error "Worker worktree not found: $worktreePath"
    exit 1
}

Write-Output "== Worker validation =="
Push-Location $worktreePath
try {
    $validateArgs = @{
        Task = $Task
        WriteEvidence = $true
    }
    if ($AllowMissingHandoff) { $validateArgs.AllowMissingHandoff = $true }
    & (Join-Path $PSScriptRoot "validate-agent-branch.ps1") @validateArgs
}
finally {
    Pop-Location
}

Write-Output ""
Write-Output "== Main workspace status =="
$mainStatus = git status --short
if ($mainStatus) {
    $mainStatus
    Write-Error "Main workspace is dirty. Commit or stash before merging."
    exit 2
}
Write-Output "clean"

Write-Output ""
Write-Output "== Merge preview =="
git log --oneline --decorate "HEAD..$Branch"
Write-Output ""
Write-Output "Suggested command:"
Write-Output "  git merge --no-ff $Branch"

if (-not $Merge) {
    Write-Output ""
    Write-Output "Dry run complete. Pass -Merge to run the merge."
    exit 0
}

git merge --no-ff $Branch
