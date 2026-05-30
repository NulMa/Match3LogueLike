param(
    [string]$AgentsRoot = "C:\Unity\agents"
)

$ErrorActionPreference = "Stop"

$repoRoot = git rev-parse --show-toplevel 2>$null
if (-not $repoRoot) {
    Write-Error "Run this script inside a git repository."
    exit 1
}
Set-Location $repoRoot

Write-Output "# Agent Board"
Write-Output ""
Write-Output "Main: $repoRoot"
Write-Output "Branch: $(git branch --show-current)"
Write-Output "Commit: $(git rev-parse --short HEAD)"

Write-Output ""
Write-Output "## Tasks"
$tasks = Get-ChildItem ".agents/tasks" -Filter "*.json" -ErrorAction SilentlyContinue
if ($tasks) {
    foreach ($task in $tasks | Sort-Object Name) {
        $manifest = Get-Content -Raw -LiteralPath $task.FullName | ConvertFrom-Json
        Write-Output "- $($manifest.id) [$($manifest.lane)] $($manifest.goal)"
    }
}
else {
    Write-Output "- No task manifests."
}

Write-Output ""
Write-Output "## Worktrees"
git worktree list | ForEach-Object { Write-Output "- $_" }

Write-Output ""
Write-Output "## Worker Status"
if (Test-Path -LiteralPath $AgentsRoot) {
    Get-ChildItem -LiteralPath $AgentsRoot -Directory | Sort-Object Name | ForEach-Object {
        $path = $_.FullName
        if (-not (Test-Path -LiteralPath (Join-Path $path ".git"))) { return }
        Push-Location $path
        try {
            $branch = git branch --show-current
            $commit = git rev-parse --short HEAD
            $status = git status --short
            $state = if ($status) { "dirty" } else { "clean" }
            Write-Output "- $($_.Name): $branch @ $commit ($state)"
        }
        finally {
            Pop-Location
        }
    }
}
else {
    Write-Output "- No agents root found at $AgentsRoot."
}

Write-Output ""
Write-Output "## Handoffs"
$handoffFiles = New-Object System.Collections.Generic.List[object]

Get-ChildItem ".agents/handoffs" -Filter "*.md" -ErrorAction SilentlyContinue | ForEach-Object {
    $handoffFiles.Add($_)
}

if (Test-Path -LiteralPath $AgentsRoot) {
    Get-ChildItem -LiteralPath $AgentsRoot -Directory | ForEach-Object {
        Get-ChildItem -LiteralPath (Join-Path $_.FullName ".agents/handoffs") -Filter "*.md" -ErrorAction SilentlyContinue | ForEach-Object {
            $handoffFiles.Add($_)
        }
    }
}

if ($handoffFiles.Count -eq 0) {
    Write-Output "- No handoffs."
}
else {
    $handoffFiles | Sort-Object LastWriteTime -Descending | ForEach-Object {
        Write-Output "- $($_.LastWriteTime.ToString('yyyy-MM-dd HH:mm')) $($_.FullName)"
    }
}

Write-Output ""
Write-Output "## Evidence"
$evidenceFiles = New-Object System.Collections.Generic.List[object]

Get-ChildItem ".agents/evidence" -Filter "*.md" -ErrorAction SilentlyContinue | ForEach-Object {
    $evidenceFiles.Add($_)
}

if (Test-Path -LiteralPath $AgentsRoot) {
    Get-ChildItem -LiteralPath $AgentsRoot -Directory | ForEach-Object {
        Get-ChildItem -LiteralPath (Join-Path $_.FullName ".agents/evidence") -Filter "*.md" -ErrorAction SilentlyContinue | ForEach-Object {
            $evidenceFiles.Add($_)
        }
    }
}

if ($evidenceFiles.Count -eq 0) {
    Write-Output "- No evidence."
}
else {
    $evidenceFiles | Sort-Object LastWriteTime -Descending | Select-Object -First 20 | ForEach-Object {
        Write-Output "- $($_.LastWriteTime.ToString('yyyy-MM-dd HH:mm')) $($_.FullName)"
    }
}
