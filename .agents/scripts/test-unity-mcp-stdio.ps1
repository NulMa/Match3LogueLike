param(
    [int]$TimeoutSeconds = 30,
    [string]$EvidenceDir = ".agents/evidence"
)

$ErrorActionPreference = "Stop"

$helper = Join-Path $PSScriptRoot "unity_mcp_stdio.py"
New-Item -ItemType Directory -Force -Path $EvidenceDir | Out-Null

try {
    $jsonText = & py $helper --list-tools --timeout $TimeoutSeconds
    if ($LASTEXITCODE -ne 0) {
        throw "unity_mcp_stdio.py failed with exit code $LASTEXITCODE."
    }

    $result = $jsonText | ConvertFrom-Json
    $server = $result.initialize.serverInfo
    $toolCount = @($result.payload.tools).Count
    if ($toolCount -le 0) {
        throw "tools/list returned no tools."
    }

    Write-Output "MCP stdio initialized."
    Write-Output "Server: $($server.name) $($server.version)"
    Write-Output "Tools: $toolCount"

    $timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
    $evidencePath = Join-Path $EvidenceDir "$timestamp-unity-mcp-stdio.md"
    $evidence = @(
        "# Unity MCP Stdio Evidence",
        "",
        "Generated: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss K')",
        "Status: initialized",
        "Server: $($server.name) $($server.version)",
        "Transport: stdio",
        "Tools: $toolCount"
    )
    Set-Content -LiteralPath $evidencePath -Value $evidence -Encoding UTF8
    Write-Output "Evidence written: $evidencePath"
    exit 0
}
catch {
    Write-Error $_.Exception.Message
    exit 1
}
