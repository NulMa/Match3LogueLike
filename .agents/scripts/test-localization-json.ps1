param(
    [string]$LocalizationDir = "Assets/Resources/localization",
    [string]$ReferenceLanguage = "en"
)

$ErrorActionPreference = "Stop"

$repoRoot = git rev-parse --show-toplevel 2>$null
if (-not $repoRoot) {
    Write-Error "Run this script inside a git repository."
    exit 1
}
Set-Location $repoRoot

$dir = if ([System.IO.Path]::IsPathRooted($LocalizationDir)) {
    $LocalizationDir
} else {
    Join-Path $repoRoot $LocalizationDir
}

if (-not (Test-Path -LiteralPath $dir)) {
    Write-Error "Localization directory not found: $dir"
    exit 1
}

$referencePath = Join-Path $dir "$ReferenceLanguage.json"
if (-not (Test-Path -LiteralPath $referencePath)) {
    Write-Error "Reference localization file not found: $referencePath"
    exit 1
}

function Read-LocalizationJson([string]$Path) {
    try {
        return Get-Content -Raw -Encoding UTF8 -LiteralPath $Path | ConvertFrom-Json
    } catch {
        Write-Error "Invalid localization JSON: $Path`n$($_.Exception.Message)"
        exit 2
    }
}

$reference = Read-LocalizationJson $referencePath
$referenceKeys = $reference.PSObject.Properties.Name | Sort-Object
$failed = $false

function Get-Placeholders([string]$Value) {
    if ($null -eq $Value) {
        return @()
    }

    $matches = [regex]::Matches($Value, "\{(\d+)(?:[^}]*)\}")
    $result = @()
    foreach ($match in $matches) {
        $result += $match.Groups[1].Value
    }
    return @($result | Sort-Object -Unique)
}

function Test-SuspiciousValue([string]$Value) {
    if ([string]::IsNullOrWhiteSpace($Value)) {
        return $false
    }

    return $Value -match '\?\?\?'
}

Get-ChildItem -LiteralPath $dir -Filter "*.json" | ForEach-Object {
    $table = Read-LocalizationJson $_.FullName
    $keys = $table.PSObject.Properties.Name | Sort-Object
    $missing = Compare-Object $referenceKeys $keys | Where-Object { $_.SideIndicator -eq "<=" }
    $extra = Compare-Object $referenceKeys $keys | Where-Object { $_.SideIndicator -eq "=>" }

    Write-Output "$($_.Name): $($keys.Count) keys"
    if ($missing) {
        $failed = $true
        Write-Output "  Missing keys:"
        $missing | ForEach-Object { Write-Output "    $($_.InputObject)" }
    }
    if ($extra) {
        $failed = $true
        Write-Output "  Extra keys:"
        $extra | ForEach-Object { Write-Output "    $($_.InputObject)" }
    }

    foreach ($key in $referenceKeys) {
        $referenceValue = [string]$reference.$key
        $tableValue = [string]$table.$key
        if (Test-SuspiciousValue $tableValue) {
            $failed = $true
            Write-Output "  Suspicious placeholder text: $key"
            Write-Output "    $($_.BaseName): $tableValue"
        }

        $referencePlaceholders = @(Get-Placeholders $referenceValue)
        $tablePlaceholders = @(Get-Placeholders $tableValue)
        $placeholderDiff = Compare-Object -ReferenceObject $referencePlaceholders -DifferenceObject $tablePlaceholders
        if ($placeholderDiff) {
            $failed = $true
            Write-Output "  Placeholder mismatch: $key"
            Write-Output "    ${ReferenceLanguage}: $($referencePlaceholders -join ', ')"
            Write-Output "    $($_.BaseName): $($tablePlaceholders -join ', ')"
        }
    }
}

if ($failed) {
    exit 3
}

Write-Output "Localization JSON validation passed."
