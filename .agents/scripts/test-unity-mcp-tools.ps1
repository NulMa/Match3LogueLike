param(
    [int]$TimeoutSeconds = 30,
    [string]$EvidenceDir = ".agents/evidence"
)

$ErrorActionPreference = "Stop"

$helper = Join-Path $PSScriptRoot "unity_mcp_stdio.py"
New-Item -ItemType Directory -Force -Path $EvidenceDir | Out-Null

function Invoke-McpToolJson {
    param(
        [string]$ToolName,
        [string]$ArgumentsJson,
        [int]$Timeout
    )

    $argumentsPath = [System.IO.Path]::GetTempFileName()
    try {
        Set-Content -LiteralPath $argumentsPath -Value $ArgumentsJson -Encoding UTF8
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

try {
    $toolsJson = & py $helper --list-tools --timeout $TimeoutSeconds
    if ($LASTEXITCODE -ne 0) {
        throw "tools/list failed with exit code $LASTEXITCODE."
    }

    $toolsResult = $toolsJson | ConvertFrom-Json
    $server = $toolsResult.initialize.serverInfo
    $tools = @($toolsResult.payload.tools)
    $toolCount = $tools.Count
    if ($toolCount -le 0) {
        throw "tools/list returned no tools."
    }

    $hasReadConsole = @($tools | Where-Object { $_.name -eq "read_console" }).Count -gt 0
    if (-not $hasReadConsole) {
        throw "read_console was not present in tools/list."
    }

    $console = Invoke-McpToolJson `
        -ToolName "read_console" `
        -ArgumentsJson '{"action":"get","types":["error","warning"],"count":20,"format":"detailed","include_stacktrace":true}' `
        -Timeout $TimeoutSeconds

    if (-not $console.payload.success) {
        throw "read_console returned success=false: $($console.payload.error)"
    }

    Write-Output "MCP stdio initialized."
    Write-Output "Server: $($server.name) $($server.version)"
    Write-Output "Tools listed: $toolCount"
    Write-Output "read_console responded."

    $timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
    $evidencePath = Join-Path $EvidenceDir "$timestamp-unity-mcp-tools.md"
    $evidence = @(
        "# Unity MCP Tools Evidence",
        "",
        "Generated: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss K')",
        "Status: tools-verified",
        "Transport: stdio",
        "Server: $($server.name) $($server.version)",
        "Tools: $toolCount",
        "Console: read_console responded",
        "",
        "## Console Payload",
        "",
        '```json',
        ($console.payload | ConvertTo-Json -Depth 30),
        '```'
    )
    Set-Content -LiteralPath $evidencePath -Value $evidence -Encoding UTF8
    Write-Output "Evidence written: $evidencePath"
    exit 0
}
catch {
    Write-Output "MCP tools verification failed: $($_.Exception.Message)"
    $timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
    $evidencePath = Join-Path $EvidenceDir "$timestamp-unity-mcp-tools.md"
    Set-Content -LiteralPath $evidencePath -Value @(
        "# Unity MCP Tools Evidence",
        "",
        "Generated: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss K')",
        "Status: failed",
        "Transport: stdio",
        "",
        "## Details",
        "",
        $_.Exception.Message
    ) -Encoding UTF8
    Write-Output "Evidence written: $evidencePath"
    exit 1
}
