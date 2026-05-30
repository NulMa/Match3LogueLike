param(
    [int]$TimeoutSeconds = 20,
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

function Send-JsonLine {
    param([hashtable]$Message)
    $json = $Message | ConvertTo-Json -Depth 20 -Compress
    $process.StandardInput.WriteLine($json)
    $process.StandardInput.Flush()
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

    $deadline = [DateTime]::UtcNow.AddSeconds($TimeoutSeconds)
    while ([DateTime]::UtcNow -lt $deadline) {
        if ($process.HasExited) {
            $stderr = $process.StandardError.ReadToEnd()
            Write-Error "MCP server exited early with code $($process.ExitCode): $stderr"
            exit 1
        }

        if ($process.StandardOutput.Peek() -lt 0) {
            Start-Sleep -Milliseconds 100
            continue
        }

        $line = $process.StandardOutput.ReadLine()
        if (-not $line) { continue }
        try {
            $message = $line | ConvertFrom-Json -ErrorAction Stop
        }
        catch {
            continue
        }

        if ($message.id -eq 1 -and $message.result) {
            Write-Output "MCP stdio initialized."
            Write-Output "Server: $($message.result.serverInfo.name) $($message.result.serverInfo.version)"
            New-Item -ItemType Directory -Force -Path $EvidenceDir | Out-Null
            $timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
            $evidencePath = Join-Path $EvidenceDir "$timestamp-unity-mcp-stdio.md"
            $evidence = @(
                "# Unity MCP Stdio Evidence",
                "",
                "Generated: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss K')",
                "Status: initialized",
                "Server: $($message.result.serverInfo.name) $($message.result.serverInfo.version)",
                "Transport: stdio"
            )
            Set-Content -LiteralPath $evidencePath -Value $evidence -Encoding UTF8
            Write-Output "Evidence written: $evidencePath"
            exit 0
        }
    }

    Write-Error "Timed out waiting for MCP initialize response."
    exit 1
}
finally {
    if (-not $process.HasExited) {
        $process.Kill()
    }
}
