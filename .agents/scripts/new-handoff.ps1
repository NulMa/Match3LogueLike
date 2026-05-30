param(
    [Parameter(Mandatory = $true)]
    [ValidateSet("board", "combat", "roguelike", "ui", "data", "tests", "docs", "review")]
    [string]$Lane,

    [Parameter(Mandatory = $true)]
    [ValidatePattern("^[a-z0-9][a-z0-9-]*$")]
    [string]$Task,

    [string]$OutputDir = ".agents/handoffs"
)

$ErrorActionPreference = "Stop"

$repoRoot = (git rev-parse --show-toplevel 2>$null)
if (-not $repoRoot) {
    Write-Error "Run this script inside a git repository."
    exit 1
}

Set-Location $repoRoot

$branch = git branch --show-current
$date = Get-Date -Format "yyyyMMdd-HHmmss"
$fileName = "$date-$Lane-$Task.md"
$outputPath = Join-Path $OutputDir $fileName

New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null

$content = @"
# Agent Handoff: $Lane / $Task

Lane: $Lane
Branch/worktree: $branch / $repoRoot
Files changed:
- 

Behavior changed:
- 

Verification:
- [ ] git status checked
- [ ] architecture scan run
- [ ] Unity MCP read_console checked, if relevant
- [ ] Unity tests run, if relevant

Known risks:
- 

Required follow-up:
- 

Open questions:
- 

Suggested next owner:
- 
"@

Set-Content -LiteralPath $outputPath -Value $content -Encoding UTF8
Write-Output "Created handoff: $outputPath"
