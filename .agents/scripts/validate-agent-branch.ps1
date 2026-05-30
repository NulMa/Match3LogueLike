param(
    [Parameter(Mandatory = $true)]
    [string]$Task
)

$ErrorActionPreference = "Stop"

Write-Output "== Git status =="
git status --short

Write-Output ""
Write-Output "== Path guard =="
& (Join-Path $PSScriptRoot "test-agent-paths.ps1") -Task $Task

Write-Output ""
Write-Output "== Architecture scan =="
& (Join-Path $PSScriptRoot "../skills/match3-arch-review/scripts/check_arch.ps1")

Write-Output ""
Write-Output "== Handoff files =="
$handoffs = Get-ChildItem ".agents/handoffs" -Filter "*.md" -ErrorAction SilentlyContinue
if ($handoffs) {
    $handoffs | ForEach-Object {
        Write-Output "  $($_.FullName) ($($_.Length) bytes, $($_.LastWriteTime))"
    }
}
else {
    Write-Output "No handoff files found."
}
