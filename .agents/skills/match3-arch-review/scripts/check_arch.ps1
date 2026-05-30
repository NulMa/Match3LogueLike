param(
    [string]$Root = "."
)

$ErrorActionPreference = "Stop"
$rootPath = Resolve-Path -LiteralPath $Root
Push-Location $rootPath
try {
    $checks = @(
        @{ Name = "Runtime Find calls"; Pattern = 'FindObjectOfType|\.Find\s*\('; Path = "Assets/_Project/Scripts" },
        @{ Name = "Board -> Combat direct reference"; Pattern = 'using\s+Match3\.Combat|Match3\.Combat'; Path = "Assets/_Project/Scripts/Board" },
        @{ Name = "Combat -> Board direct reference"; Pattern = 'using\s+Match3\.Board|Match3\.Board'; Path = "Assets/_Project/Scripts/Combat" },
        @{ Name = "Data MonoBehaviour"; Pattern = ':\s*MonoBehaviour\b'; Path = "Assets/_Project/Scripts/Data" },
        @{ Name = "UI direct text assignment candidates"; Pattern = 'text\s*=\s*\x22[^\x22]+\x22'; Path = "Assets/_Project/Scripts/UI" },
        @{ Name = "Update method locations"; Pattern = 'void\s+Update\s*\('; Path = "Assets/_Project/Scripts" }
    )

    $hadFindings = $false
    foreach ($check in $checks) {
        $output = & rg -n $check.Pattern $check.Path -g "*.cs" 2>$null
        if ($LASTEXITCODE -eq 0 -and $output) {
            $hadFindings = $true
            Write-Output ""
            Write-Output "## $($check.Name)"
            $output
        }
    }

    if (-not $hadFindings) {
        Write-Output "No heuristic architecture findings."
    }
}
finally {
    Pop-Location
}
