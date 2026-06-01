param(
    [Parameter(Mandatory = $true)]
    [string]$ToolName,
    [string]$ArgumentsJson = "{}",
    [int]$TimeoutSeconds = 60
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

function Send-JsonLine {
    param([hashtable]$Message)
    $json = $Message | ConvertTo-Json -Depth 30 -Compress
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
    param([int]$Id, [int]$Seconds)
    $deadline = [DateTime]::UtcNow.AddSeconds($Seconds)
    while ([DateTime]::UtcNow -lt $deadline) {
        if ($process.HasExited) {
            throw "MCP server exited early with code $($process.ExitCode): $($process.StandardError.ReadToEnd())"
        }
        $line = Read-StdoutLine -TimeoutMilliseconds 500
        if (-not $line) {
            continue
        }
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

try {
    $arguments = $ArgumentsJson | ConvertFrom-Json -ErrorAction Stop

    Send-JsonLine @{
        jsonrpc = "2.0"
        id = 1
        method = "initialize"
        params = @{
            protocolVersion = "2024-11-05"
            capabilities = @{}
            clientInfo = @{
                name = "match3-mcp-tool-invoker"
                version = "1"
            }
        }
    }
    [void](Wait-McpResponse -Id 1 -Seconds 30)
    Send-JsonLine @{
        jsonrpc = "2.0"
        method = "notifications/initialized"
    }

    Send-JsonLine @{
        jsonrpc = "2.0"
        id = 2
        method = "tools/call"
        params = @{
            name = $ToolName
            arguments = $arguments
        }
    }
    $response = Wait-McpResponse -Id 2 -Seconds $TimeoutSeconds
    $response | ConvertTo-Json -Depth 50
}
finally {
    if (-not $process.HasExited) {
        $process.Kill()
    }
}
