param(
    [int]$TimeoutSeconds = 30,
    [string]$EvidenceDir = ".agents/evidence"
)

$ErrorActionPreference = "Stop"
Import-Module (Join-Path $PSScriptRoot "AgentOps.psm1") -Force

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
$script:status = "started"
$script:serverName = ""
$script:serverVersion = ""
$script:toolCount = 0
$script:consoleSummary = ""

function Send-JsonLine {
    param([hashtable]$Message)
    $json = $Message | ConvertTo-Json -Depth 20 -Compress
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
            throw "MCP server exited early with code $($process.ExitCode)."
        }

        $remainingMs = [Math]::Max(100, [int]($deadline - [DateTime]::UtcNow).TotalMilliseconds)
        $line = Read-StdoutLine -TimeoutMilliseconds ([Math]::Min(250, $remainingMs))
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

function Write-Evidence {
    param(
        [string]$Status,
        [string]$Details
    )

    New-Item -ItemType Directory -Force -Path $EvidenceDir | Out-Null
    $timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
    $evidencePath = Join-Path $EvidenceDir "$timestamp-unity-mcp-tools.md"
    $stderr = ""
    if ($process.HasExited) {
        $stderr = $process.StandardError.ReadToEnd()
    }

    $evidence = @(
        "# Unity MCP Tools Evidence",
        "",
        "Generated: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss K')",
        "Status: $Status",
        "Transport: stdio",
        "Server: $script:serverName $script:serverVersion",
        "Tools: $script:toolCount",
        "Console: $script:consoleSummary",
        "",
        "## Details",
        "",
        $Details,
        "",
        "## Transcript",
        ""
    ) + $script:transcript + @(
        "",
        "## Stderr",
        "",
        $stderr
    )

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
                name = "match3-agent-validation"
                version = "1"
            }
        }
    }

    $init = Wait-McpResponse -Id 1 -TimeoutSeconds $TimeoutSeconds
    if (-not $init.result) {
        throw "Initialize response did not include a result."
    }

    $script:serverName = $init.result.serverInfo.name
    $script:serverVersion = $init.result.serverInfo.version
    Write-Output "MCP stdio initialized."
    Write-Output "Server: $script:serverName $script:serverVersion"

    Send-JsonLine @{
        jsonrpc = "2.0"
        method = "notifications/initialized"
    }

    Send-JsonLine @{
        jsonrpc = "2.0"
        id = 2
        method = "tools/list"
        params = @{}
    }

    $tools = Wait-McpResponse -Id 2 -TimeoutSeconds $TimeoutSeconds
    if (-not $tools.result.tools) {
        throw "Tools list response did not include tools."
    }

    $script:toolCount = $tools.result.tools.Count
    Write-Output "Tools listed: $script:toolCount"

    $hasReadConsole = @($tools.result.tools | Where-Object { $_.name -eq "read_console" }).Count -gt 0
    if (-not $hasReadConsole) {
        throw "read_console was not present in tools/list."
    }

    Send-JsonLine @{
        jsonrpc = "2.0"
        id = 3
        method = "tools/call"
        params = @{
            name = "read_console"
            arguments = @{
                action = "get"
                types = @("error", "warning")
                count = 20
                format = "detailed"
                include_stacktrace = $true
            }
        }
    }

    $console = Wait-McpResponse -Id 3 -TimeoutSeconds $TimeoutSeconds
    if ($console.error) {
        throw "read_console returned error: $($console.error.message)"
    }
    if ($console.result.isError -eq $true) {
        $contentText = @($console.result.content | ForEach-Object { $_.text }) -join "`n"
        throw "read_console returned an MCP error result: $contentText"
    }

    $script:consoleSummary = "read_console responded"
    Write-Output "read_console responded."
    Write-Evidence -Status "tools-verified" -Details "initialize, tools/list, and read_console completed."
    exit 0
}
catch {
    $script:consoleSummary = "failed before usable console response"
    Write-Output "MCP tools verification failed: $($_.Exception.Message)"
    Write-Evidence -Status "failed" -Details $_.Exception.Message
    exit 1
}
finally {
    if (-not $process.HasExited) {
        $process.Kill()
    }
}
