param(
    [string[]]$TestNames = @(),
    [int]$TimeoutSeconds = 900,
    [string]$EvidenceDir = ".agents/evidence"
)

$ErrorActionPreference = "Stop"
Import-Module (Join-Path $PSScriptRoot "AgentOps.psm1") -Force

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

$uv = Get-UvExecutable
$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = $uv
$psi.Arguments = "tool run --from mcpforunityserver mcp-for-unity --transport stdio --default-instance Match3LogueLike"
$psi.RedirectStandardInput = $true
$psi.RedirectStandardOutput = $true
$psi.RedirectStandardError = $true
$psi.UseShellExecute = $false
$psi.CreateNoWindow = $true

$process = New-Object System.Diagnostics.Process
$process.StartInfo = $psi
[void]$process.Start()

$script:readTask = $null
$script:transcript = New-Object System.Collections.Generic.List[string]

function Send-JsonLine {
    param([hashtable]$Message)
    $json = $Message | ConvertTo-Json -Depth 30 -Compress
    $script:transcript.Add("SEND $json")
    $process.StandardInput.WriteLine($json)
    $process.StandardInput.Flush()
}

function Read-StdoutLine {
    param([int]$TimeoutMilliseconds)

    if ($null -eq $script:readTask) {
        $script:readTask = $process.StandardOutput.ReadLineAsync()
    }

    if (-not $script:readTask.Wait($TimeoutMilliseconds)) {
        return $null
    }

    $line = $script:readTask.Result
    $script:readTask = $null
    return $line
}

function Wait-McpResponse {
    param(
        [Parameter(Mandatory = $true)]
        [int]$Id,
        [Parameter(Mandatory = $true)]
        [int]$TimeoutSeconds
    )

    $deadline = [DateTime]::UtcNow.AddSeconds($TimeoutSeconds)
    while ([DateTime]::UtcNow -lt $deadline) {
        if ($process.HasExited) {
            throw "MCP server exited early with code $($process.ExitCode): $($process.StandardError.ReadToEnd())"
        }

        $line = Read-StdoutLine -TimeoutMilliseconds 500
        if (-not $line) {
            continue
        }

        $script:transcript.Add("OUT $line")
        try {
            $message = $line | ConvertFrom-Json -ErrorAction Stop
        }
        catch {
            continue
        }

        if ($message.id -eq $Id) {
            return $message
        }
    }

    throw "Timed out waiting for MCP response id $Id."
}

function Get-StructuredResult {
    param($Message)

    if ($Message.error) {
        throw "MCP error: $($Message.error.message)"
    }

    if ($Message.result.structuredContent) {
        return $Message.result.structuredContent
    }

    $text = @($Message.result.content | ForEach-Object { $_.text }) -join "`n"
    if (-not $text) {
        throw "MCP response did not include structured content."
    }

    return $text | ConvertFrom-Json -ErrorAction Stop
}

function Get-McpPayload {
    param($StructuredResult)

    if ($StructuredResult.PSObject.Properties.Name -contains "result") {
        return $StructuredResult.result
    }

    return $StructuredResult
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
        $Details,
        "",
        "## Transcript",
        ""
    ) + $script:transcript

    Set-Content -LiteralPath $evidencePath -Value $evidence -Encoding UTF8
    Write-Output "Evidence written: $evidencePath"
}

try {
    Send-JsonLine @{
        jsonrpc = "2.0"
        id = 1
        method = "initialize"
        params = @{
            protocolVersion = "2024-11-05"
            capabilities = @{}
            clientInfo = @{
                name = "match3-mcp-playmode-runner"
                version = "1"
            }
        }
    }
    [void](Wait-McpResponse -Id 1 -TimeoutSeconds 30)

    Send-JsonLine @{
        jsonrpc = "2.0"
        method = "notifications/initialized"
    }

    Send-JsonLine @{
        jsonrpc = "2.0"
        id = 2
        method = "tools/call"
        params = @{
            name = "run_tests"
            arguments = @{
                mode = "PlayMode"
                test_names = $TestNames
                include_failed_tests = $true
                include_details = $false
                init_timeout = 120000
            }
        }
    }

    $start = Get-McpPayload (Get-StructuredResult (Wait-McpResponse -Id 2 -TimeoutSeconds 180))
    if (-not $start.success) {
        throw "run_tests failed to start: $($start.error)"
    }

    $jobId = $start.data.job_id
    if (-not $jobId) {
        throw "run_tests did not return a job_id."
    }

    Write-Output "Started PlayMode job: $jobId"

    $deadline = [DateTime]::UtcNow.AddSeconds($TimeoutSeconds)
    $pollId = 100
    while ([DateTime]::UtcNow -lt $deadline) {
        Send-JsonLine @{
            jsonrpc = "2.0"
            id = $pollId
            method = "tools/call"
            params = @{
                name = "get_test_job"
                arguments = @{
                    job_id = $jobId
                    include_failed_tests = $true
                    include_details = $false
                    wait_timeout = 30
                }
            }
        }

        $poll = Get-McpPayload (Get-StructuredResult (Wait-McpResponse -Id $pollId -TimeoutSeconds 45))
        $pollId++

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
finally {
    if (-not $process.HasExited) {
        $process.Kill()
    }
}
