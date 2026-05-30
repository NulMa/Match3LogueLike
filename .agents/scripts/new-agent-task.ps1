param(
    [Parameter(Mandatory = $true)]
    [ValidateSet("board", "combat", "roguelike", "ui", "scene", "data", "tests", "docs", "review", "verify")]
    [string]$Lane,

    [Parameter(Mandatory = $true)]
    [ValidatePattern("^[a-z0-9][a-z0-9-]*$")]
    [string]$Task,

    [Parameter(Mandatory = $true)]
    [string]$Goal,

    [string]$BaseRef = "main",
    [string]$OutputDir = ".agents/tasks",
    [switch]$Force
)

$ErrorActionPreference = "Stop"
Import-Module (Join-Path $PSScriptRoot "AgentOps.psm1") -Force

$repoRoot = git rev-parse --show-toplevel 2>$null
if (-not $repoRoot) {
    Write-Error "Run this script inside a git repository."
    exit 1
}
Set-Location $repoRoot

$policy = Get-AgentLanePolicy -Lane $Lane
$taskId = "$Lane-$Task"
$outputPath = Join-Path $OutputDir "$taskId.json"

if ((Test-Path -LiteralPath $outputPath) -and -not $Force) {
    Write-Error "Task manifest already exists: $outputPath"
    exit 1
}

New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null

$manifest = [ordered]@{
    id = $taskId
    lane = $Lane
    task = $Task
    goal = $Goal
    base_ref = $BaseRef
    allowed_paths = $policy.Allowed
    blocked_paths = $policy.Blocked
    verification = @(
        "git status --short",
        "powershell -ExecutionPolicy Bypass -File .agents/scripts/test-agent-paths.ps1 -Task $taskId",
        "powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1"
    )
    handoff = ".agents/handoffs/<timestamp>-$Lane-$Task.md"
    open_questions = @()
}

$json = $manifest | ConvertTo-Json -Depth 8
Set-Content -LiteralPath $outputPath -Value $json -Encoding UTF8

Write-Output "Created task manifest: $outputPath"
Write-Output "Task id: $taskId"
Write-Output "Lane: $Lane"
Write-Output "Allowed paths:"
$policy.Allowed | ForEach-Object { Write-Output "  $_" }
Write-Output "Blocked paths:"
$policy.Blocked | ForEach-Object { Write-Output "  $_" }
