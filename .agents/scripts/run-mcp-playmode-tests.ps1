param(
    [string[]]$TestNames = @(),
    [int]$TimeoutSeconds = 900,
    [string]$EvidenceDir = ".agents/evidence"
)

$ErrorActionPreference = "Stop"

if ($TestNames.Count -eq 0) {
    Write-Error "Pass at least one PlayMode test fixture or test name with -TestNames."
    exit 2
}

$normalizedTestNames = @()
foreach ($testName in $TestNames) {
    foreach ($part in ($testName -split ",")) {
        $trimmed = $part.Trim()
        if ($trimmed) {
            $normalizedTestNames += $trimmed
        }
    }
}
$TestNames = $normalizedTestNames

$helper = Join-Path $PSScriptRoot "unity_mcp_stdio.py"

function Invoke-McpToolJson {
    param(
        [string]$ToolName,
        [object]$Arguments,
        [int]$Timeout
    )

    $argumentsPath = [System.IO.Path]::GetTempFileName()
    try {
        $Arguments | ConvertTo-Json -Depth 30 | Set-Content -LiteralPath $argumentsPath -Encoding UTF8
        $jsonText = & py $helper --tool $ToolName --arguments-file $argumentsPath --timeout $Timeout
        if ($LASTEXITCODE -ne 0) {
            throw "unity_mcp_stdio.py failed for $ToolName with exit code $LASTEXITCODE."
        }
        return $jsonText | ConvertFrom-Json
    }
    finally {
        Remove-Item -LiteralPath $argumentsPath -ErrorAction SilentlyContinue
    }
}

function Write-Evidence {
    param(
        [string]$Status,
        [string]$Details,
        $Summary
    )

    New-Item -ItemType Directory -Force -Path $EvidenceDir | Out-Null
    $timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
    $evidencePath = Join-Path $EvidenceDir "$timestamp-unity-mcp-playmode.md"

    $evidence = @(
        "# Unity MCP PlayMode Evidence",
        "",
        "Generated: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss K')",
        "Status: $Status",
        "Tests: $($TestNames -join ', ')",
        "",
        "## Summary",
        "",
        '```json'
    )
    if ($Summary) {
        $evidence += ($Summary | ConvertTo-Json -Depth 30)
    }
    else {
        $evidence += "{}"
    }
    $evidence += @(
        '```',
        "",
        "## Details",
        "",
        $Details
    )

    Set-Content -LiteralPath $evidencePath -Value $evidence -Encoding UTF8
    Write-Output "Evidence written: $evidencePath"
}

try {
    $startResponse = Invoke-McpToolJson `
        -ToolName "run_tests" `
        -Arguments @{
            mode = "PlayMode"
            test_names = $TestNames
            include_failed_tests = $true
            include_details = $false
            init_timeout = 120000
        } `
        -Timeout 180

    $start = $startResponse.payload
    if (-not $start.success) {
        throw "run_tests failed to start: $($start.error)"
    }

    $jobId = $start.data.job_id
    if (-not $jobId) {
        throw "run_tests did not return a job_id."
    }

    Write-Output "Started PlayMode job: $jobId"

    $deadline = [DateTime]::UtcNow.AddSeconds($TimeoutSeconds)
    while ([DateTime]::UtcNow -lt $deadline) {
        $pollResponse = Invoke-McpToolJson `
            -ToolName "get_test_job" `
            -Arguments @{
                job_id = $jobId
                include_failed_tests = $true
                include_details = $false
                wait_timeout = 30
            } `
            -Timeout 90

        $poll = $pollResponse.payload
        if (-not $poll.success) {
            $message = if ($poll.error) { $poll.error } else { "get_test_job returned success=false without an error message." }
            throw "get_test_job failed: $message"
        }

        $data = $poll.data
        if (-not $data) {
            throw "get_test_job returned no data."
        }

        Write-Output "Status: $($data.status)"

        if ($data.status -in @("completed", "succeeded", "failed", "error")) {
            $summary = if ($data.result) { $data.result.summary } else { $null }
            if ($summary) {
                Write-Output "Summary: total=$($summary.total) passed=$($summary.passed) failed=$($summary.failed) skipped=$($summary.skipped) state=$($summary.resultState)"
            }
            else {
                Write-Output "Summary: unavailable; status=$($data.status), progress=$($data.progress.completed)/$($data.progress.total)"
            }

            $evidenceSummary = if ($data.result) { $data.result } else { $data }
            Write-Evidence -Status $data.status -Details "Unity MCP PlayMode test job $jobId finished." -Summary $evidenceSummary
            if ($data.status -in @("failed", "error") -or ($summary -and $summary.failed -gt 0)) {
                exit 1
            }
            exit 0
        }
    }

    throw "Timed out polling PlayMode job $jobId."
}
catch {
    Write-Output "MCP PlayMode run failed: $($_.Exception.Message)"
    Write-Evidence -Status "failed" -Details $_.Exception.Message -Summary $null
    exit 1
}
