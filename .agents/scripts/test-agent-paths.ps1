param(
    [Parameter(Mandatory = $true)]
    [string]$Task
)

$ErrorActionPreference = "Stop"
Import-Module (Join-Path $PSScriptRoot "AgentOps.psm1") -Force

$taskPath = Get-AgentTaskPath -Task $Task
$manifest = Get-Content -Raw -LiteralPath $taskPath | ConvertFrom-Json
$baseRef = $manifest.base_ref
if (-not $baseRef) { $baseRef = "main" }

$changed = Get-AgentChangedFiles -BaseRef $baseRef
if (-not $changed -or $changed.Count -eq 0) {
    Write-Output "No changed files to validate."
    exit 0
}

$violations = New-Object System.Collections.Generic.List[string]

foreach ($file in $changed) {
    $blocked = $false
    foreach ($pattern in $manifest.blocked_paths) {
        if (Test-AgentPathPattern -Path $file -Pattern $pattern) {
            $blocked = $true
            $violations.Add("BLOCKED $file matches $pattern")
            break
        }
    }
    if ($blocked) { continue }

    $allowed = $false
    foreach ($pattern in $manifest.allowed_paths) {
        if (Test-AgentPathPattern -Path $file -Pattern $pattern) {
            $allowed = $true
            break
        }
    }

    if (-not $allowed) {
        $violations.Add("OUT_OF_LANE $file is not covered by allowed_paths")
    }
}

if ($violations.Count -gt 0) {
    Write-Output "Path guard failed for task $($manifest.id):"
    $violations | ForEach-Object { Write-Output "  $_" }
    exit 2
}

Write-Output "Path guard passed for task $($manifest.id)."
Write-Output "Changed files:"
$changed | Sort-Object | ForEach-Object { Write-Output "  $_" }
