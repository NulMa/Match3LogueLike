param(
    [string]$RunnerPath = ".agents/scripts/run-feature-smoke-tests.ps1",
    [string]$PlayModeTestsPath = "Assets/Tests/PlayMode"
)

$ErrorActionPreference = "Stop"

$repoRoot = git rev-parse --show-toplevel 2>$null
if (-not $repoRoot) {
    Write-Error "Run this script inside a git repository."
    exit 1
}
Set-Location $repoRoot

if (-not (Test-Path -LiteralPath $RunnerPath)) {
    Write-Error "Smoke runner not found: $RunnerPath"
    exit 1
}
if (-not (Test-Path -LiteralPath $PlayModeTestsPath)) {
    Write-Error "PlayMode tests path not found: $PlayModeTestsPath"
    exit 1
}

$runner = Get-Content -Raw -Encoding UTF8 -LiteralPath $RunnerPath
$registered = @{}
foreach ($match in [regex]::Matches($runner, '"(?<suite>[a-z0-9-]+)"\s*=\s*"Match3\.Tests\.(?<class>[A-Za-z0-9_]+)"')) {
    $registered[$match.Groups["class"].Value] = $match.Groups["suite"].Value
}

$defaultsMatch = [regex]::Match($runner, '\[string\[\]\]\$Suites\s*=\s*@\((?<items>[^)]*)\)')
$defaultSuites = @{}
if ($defaultsMatch.Success) {
    foreach ($match in [regex]::Matches($defaultsMatch.Groups["items"].Value, '"(?<suite>[a-z0-9-]+)"')) {
        $defaultSuites[$match.Groups["suite"].Value] = $true
    }
}

$required = @{}
Get-ChildItem -LiteralPath $PlayModeTestsPath -Filter "*.cs" | ForEach-Object {
    $text = Get-Content -Raw -Encoding UTF8 -LiteralPath $_.FullName
    $classMatch = [regex]::Match($text, '\bclass\s+(?<class>[A-Za-z0-9_]+)')
    if (-not $classMatch.Success) {
        return
    }

    $className = $classMatch.Groups["class"].Value
    $hasUnityTest = $text -match '\[UnityTest\]'
    $isNamedSmoke = $className -match 'SmokeTests$'
    if ($hasUnityTest -or $isNamedSmoke) {
        $required[$className] = $_.Name
    }
}

$failed = $false
foreach ($className in ($required.Keys | Sort-Object)) {
    if (-not $registered.ContainsKey($className)) {
        $failed = $true
        Write-Output "Missing smoke suite registration: Match3.Tests.$className ($($required[$className]))"
        continue
    }

    $suite = $registered[$className]
    if (-not $defaultSuites.ContainsKey($suite)) {
        $failed = $true
        Write-Output "Smoke suite is registered but not in default Suites: $suite -> Match3.Tests.$className"
    }
}

foreach ($className in ($registered.Keys | Sort-Object)) {
    $classPath = Join-Path $PlayModeTestsPath "$className.cs"
    if (-not (Test-Path -LiteralPath $classPath)) {
        $failed = $true
        Write-Output "Registered smoke suite points at missing class file: $($registered[$className]) -> Match3.Tests.$className"
    }
}

if ($failed) {
    exit 3
}

Write-Output "Smoke suite registration validation passed."
