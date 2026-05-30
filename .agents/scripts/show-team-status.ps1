param(
    [string]$AgentsRoot = "C:\Unity\agents"
)

$ErrorActionPreference = "Stop"

$repoRoot = (git rev-parse --show-toplevel 2>$null)
if (-not $repoRoot) {
    Write-Error "Run this script inside a git repository."
    exit 1
}

Set-Location $repoRoot

Write-Output "Main workspace:"
Write-Output "  Path: $repoRoot"
Write-Output "  Branch: $(git branch --show-current)"
Write-Output "  Status:"
$mainStatus = git status --short
if ($mainStatus) { $mainStatus } else { "    clean" }

Write-Output ""
Write-Output "Worktrees:"
git worktree list

if (Test-Path -LiteralPath $AgentsRoot) {
    Write-Output ""
    Write-Output "Agent worktree statuses:"
    Get-ChildItem -LiteralPath $AgentsRoot -Directory | ForEach-Object {
        $path = $_.FullName
        if (Test-Path -LiteralPath (Join-Path $path ".git")) {
            Push-Location $path
            try {
                Write-Output ""
                Write-Output "[$($_.Name)]"
                Write-Output "  Branch: $(git branch --show-current)"
                $status = git status --short
                if ($status) { $status } else { "  clean" }
            }
            finally {
                Pop-Location
            }
        }
    }
}
