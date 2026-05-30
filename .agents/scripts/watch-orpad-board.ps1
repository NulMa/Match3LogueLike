param(
    [int]$IntervalSeconds = 10,
    [string]$OutputPath = ".agents/runtime/orpad-agent-board-live.md"
)

$ErrorActionPreference = "Stop"

$repoRoot = git rev-parse --show-toplevel 2>$null
if (-not $repoRoot) {
    Write-Error "Run this script inside a git repository."
    exit 1
}
Set-Location $repoRoot

while ($true) {
    try {
        powershell -NoProfile -ExecutionPolicy Bypass -File .agents/scripts/update-orpad-board.ps1 -OutputPath $OutputPath | Out-Null
    }
    catch {
        $timestamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss K"
        $message = "# Match3LogueLike Live Agent Board`n`nUpdated: $timestamp`n`nWatcher error: $($_.Exception.Message)"
        Set-Content -LiteralPath (Join-Path $repoRoot $OutputPath) -Value $message -Encoding UTF8
    }
    Start-Sleep -Seconds $IntervalSeconds
}
