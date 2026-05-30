param(
    [Parameter(Mandatory = $true)]
    [string]$Task,

    [switch]$AllowMissingHandoff,
    [switch]$WriteEvidence,
    [string]$EvidenceDir = ".agents/evidence"
)

$ErrorActionPreference = "Stop"
Import-Module (Join-Path $PSScriptRoot "AgentOps.psm1") -Force

$taskPath = Get-AgentTaskPath -Task $Task
$manifest = Get-Content -Raw -LiteralPath $taskPath | ConvertFrom-Json
$taskId = [string]$manifest.id
$lane = [string]$manifest.lane
$taskName = [string]$manifest.task

$evidence = New-Object System.Collections.Generic.List[string]
$failed = $false

function Add-EvidenceLine {
    param([string]$Line = "")
    $script:evidence.Add($Line)
}

function Invoke-ValidationBlock {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Title,

        [Parameter(Mandatory = $true)]
        [scriptblock]$Command
    )

    Write-Output ""
    Write-Output "== $Title =="
    Add-EvidenceLine ""
    Add-EvidenceLine "## $Title"
    Add-EvidenceLine ""
    Add-EvidenceLine '```text'

    try {
        $output = & $Command 2>&1
        $exitCode = $LASTEXITCODE
        if ($output) {
            $output | ForEach-Object {
                Write-Output $_
                Add-EvidenceLine ([string]$_)
            }
        }
        if ($exitCode -ne $null -and $exitCode -ne 0) {
            $script:failed = $true
            Add-EvidenceLine "EXIT_CODE=$exitCode"
            Write-Error "$Title failed with exit code $exitCode"
        }
    }
    catch {
        $script:failed = $true
        Add-EvidenceLine "ERROR: $($_.Exception.Message)"
        throw
    }
    finally {
        Add-EvidenceLine '```'
    }
}

Add-EvidenceLine "# Agent Evidence: $taskId"
Add-EvidenceLine ""
Add-EvidenceLine "Task: $taskId"
Add-EvidenceLine "Lane: $lane"
Add-EvidenceLine "Branch: $(git branch --show-current)"
Add-EvidenceLine "Commit: $(git rev-parse --short HEAD)"
Add-EvidenceLine "Generated: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss K')"

Invoke-ValidationBlock -Title "Git status" -Command {
    git status --short
}

Invoke-ValidationBlock -Title "Path guard" -Command {
    & (Join-Path $PSScriptRoot "test-agent-paths.ps1") -Task $Task
}

Invoke-ValidationBlock -Title "Architecture scan" -Command {
    & (Join-Path $PSScriptRoot "../skills/match3-arch-review/scripts/check_arch.ps1")
}

Write-Output ""
Write-Output "== Handoff files =="
$handoffPattern = "*-$lane-$taskName.md"
$handoffs = Get-ChildItem ".agents/handoffs" -Filter $handoffPattern -ErrorAction SilentlyContinue
Add-EvidenceLine ""
Add-EvidenceLine "## Handoff files"
Add-EvidenceLine ""
if ($handoffs) {
    $handoffs | ForEach-Object {
        Write-Output "  $($_.FullName) ($($_.Length) bytes, $($_.LastWriteTime))"
        Add-EvidenceLine "- $($_.FullName) ($($_.Length) bytes, $($_.LastWriteTime))"
    }
}
else {
    $message = "No matching handoff files found for $taskId. Expected pattern: .agents/handoffs/$handoffPattern"
    Write-Output $message
    Add-EvidenceLine $message
    if (-not $AllowMissingHandoff) {
        $failed = $true
        Write-Output "Missing required handoff for task $taskId. Run new-handoff.ps1 and complete it before merge validation."
    }
}

if ($WriteEvidence) {
    New-Item -ItemType Directory -Force -Path $EvidenceDir | Out-Null
    $timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
    $evidencePath = Join-Path $EvidenceDir "$timestamp-$taskId.md"
    Set-Content -LiteralPath $evidencePath -Value $evidence -Encoding UTF8
    Write-Output ""
    Write-Output "Evidence written: $evidencePath"
}

if ($failed) {
    exit 1
}
