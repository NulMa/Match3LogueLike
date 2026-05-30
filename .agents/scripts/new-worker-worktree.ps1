param(
    [Parameter(Mandatory = $true)]
    [ValidateSet("board", "combat", "roguelike", "ui", "scene", "data", "tests", "docs", "review", "verify")]
    [string]$Lane,

    [Parameter(Mandatory = $true)]
    [ValidatePattern("^[a-z0-9][a-z0-9-]*$")]
    [string]$Task,

    [string]$AgentsRoot = "C:\Unity\agents",
    [string]$BaseBranch = "",
    [switch]$Force,
    [switch]$DryRun
)

$ErrorActionPreference = "Stop"

function Fail($Message) {
    Write-Error $Message
    exit 1
}

$repoRoot = (git rev-parse --show-toplevel 2>$null)
if (-not $repoRoot) {
    Fail "Run this script inside a git repository."
}

Set-Location $repoRoot

if (-not $BaseBranch) {
    $BaseBranch = (git branch --show-current)
}
if (-not $BaseBranch) {
    Fail "Could not determine base branch. Pass -BaseBranch explicitly."
}

$repoName = Split-Path $repoRoot -Leaf
$branchName = "agent/$Lane/$Task"
$worktreePath = Join-Path $AgentsRoot "$repoName-$Lane-$Task"

if (Test-Path -LiteralPath $worktreePath) {
    Fail "Worktree path already exists: $worktreePath"
}

$dirty = git status --porcelain
if ($dirty -and -not $Force) {
    Write-Output "Current worktree is dirty:"
    $dirty
    if ($DryRun) {
        Write-Output ""
        Write-Output "Dry run only. Commit or stash before creating the worktree."
    }
    else {
        Fail "Current worktree is dirty. Commit or stash first, or pass -Force if you intentionally accept the risk."
    }
}

Write-Output "Worker worktree plan:"
Write-Output "  Repo: $repoRoot"
Write-Output "  Base branch/ref: $BaseBranch"
Write-Output "  Lane: $Lane"
Write-Output "  Task: $Task"
Write-Output "  Branch: $branchName"
Write-Output "  Path: $worktreePath"

if ($DryRun) {
    Write-Output ""
    Write-Output "Dry run complete. No worktree was created."
    exit 0
}

New-Item -ItemType Directory -Force -Path $AgentsRoot | Out-Null

git worktree add -b $branchName $worktreePath $BaseBranch

Write-Output ""
Write-Output "Worker ready:"
Write-Output "  Lane: $Lane"
Write-Output "  Branch: $branchName"
Write-Output "  Path: $worktreePath"
Write-Output ""
Write-Output "Start worker from that path and use skill: match3-parallel-agent"
