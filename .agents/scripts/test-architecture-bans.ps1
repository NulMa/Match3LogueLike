param(
    [string]$Root = "."
)

$ErrorActionPreference = "Stop"

$rootPath = Resolve-Path -LiteralPath $Root
Push-Location $rootPath
try {
    $checks = @(
        @{
            Name = "Runtime Find calls"
            Pattern = 'FindObjects?OfType|GameObject\.Find|\.Find\s*\('
            Path = "Assets/_Project/Scripts"
        },
        @{
            Name = "Board -> Combat direct reference"
            Pattern = 'using\s+Match3\.Combat|Match3\.Combat'
            Path = "Assets/_Project/Scripts/Board"
        },
        @{
            Name = "Combat -> Board direct reference"
            Pattern = 'using\s+Match3\.Board|Match3\.Board'
            Path = "Assets/_Project/Scripts/Combat"
        },
        @{
            Name = "Data MonoBehaviour"
            Pattern = ':\s*MonoBehaviour\b'
            Path = "Assets/_Project/Scripts/Data"
        },
        @{
            Name = "Debug flag default enabled"
            Pattern = 'Debug[A-Za-z0-9_]*\s*=\s*true'
            Path = "Assets/_Project/Scripts"
        },
        @{
            Name = "Unpooled damage text"
            Pattern = 'Instantiate\(_damageTextPrefab,\s*anchor\)|Destroy\(txt\.gameObject\)'
            Path = "Assets/_Project/Scripts/UI/Battle/DamageNumberUI.cs"
        }
    )

    $failed = $false
    foreach ($check in $checks) {
        if (-not (Test-Path -LiteralPath $check.Path)) {
            continue
        }

        $output = & rg -n $check.Pattern $check.Path -g "*.cs" 2>$null
        if ($LASTEXITCODE -eq 0 -and $output) {
            $failed = $true
            Write-Output ""
            Write-Output "## $($check.Name)"
            $output
        }
    }

    if ($failed) {
        Write-Output ""
        Write-Output "Architecture ban validation failed."
        exit 3
    }

    Write-Output "Architecture ban validation passed."
}
finally {
    Pop-Location
}
