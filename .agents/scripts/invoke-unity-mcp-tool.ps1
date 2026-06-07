param(
    [Parameter(Mandatory = $true)]
    [string]$ToolName,
    [string]$ArgumentsJson = "{}",
    [int]$TimeoutSeconds = 60
)

$ErrorActionPreference = "Stop"

$helper = Join-Path $PSScriptRoot "unity_mcp_stdio.py"
$argumentsPath = [System.IO.Path]::GetTempFileName()
try {
    Set-Content -LiteralPath $argumentsPath -Value $ArgumentsJson -Encoding UTF8
    & py $helper --tool $ToolName --arguments-file $argumentsPath --timeout $TimeoutSeconds --raw
    exit $LASTEXITCODE
}
finally {
    Remove-Item -LiteralPath $argumentsPath -ErrorAction SilentlyContinue
}
