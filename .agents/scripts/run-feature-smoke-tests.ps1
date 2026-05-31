param(
    [string]$ProjectPath = "",
    [string[]]$Suites = @("node-overlay", "shop-flow", "battle-generated-ui", "reward-overlay", "map-event-system"),
    [switch]$ForceWhenEditorOpen
)

$ErrorActionPreference = "Stop"

$repoRoot = git rev-parse --show-toplevel 2>$null
if (-not $repoRoot) {
    Write-Error "Run this script inside a git repository."
    exit 1
}
Set-Location $repoRoot

$filters = [ordered]@{
    "node-overlay"        = "Match3.Tests.NodeOverlaySmokeTests"
    "shop-flow"           = "Match3.Tests.ShopFlowSmokeTests"
    "battle-generated-ui" = "Match3.Tests.GeneratedBattleUiSmokeTests"
    "reward-overlay"      = "Match3.Tests.RewardOverlayTests"
    "map-event-system"    = "Match3.Tests.MapScreenEventSystemTests"
}

$unknown = @()
foreach ($suite in $Suites) {
    if (-not $filters.Contains($suite)) {
        $unknown += $suite
    }
}
if ($unknown.Count -gt 0) {
    Write-Error "Unknown smoke suite(s): $($unknown -join ', '). Known suites: $($filters.Keys -join ', ')"
    exit 2
}

foreach ($suite in $Suites) {
    $filter = $filters[$suite]
    $results = ".agents/runtime/smoke-$suite-results.xml"
    $log = ".agents/runtime/smoke-$suite.log"
    Write-Output "Running smoke suite '$suite' ($filter)"

    $args = @(
        "-ExecutionPolicy", "Bypass",
        "-File", ".agents/scripts/run-unity-playmode-tests.ps1",
        "-TestFilter", $filter,
        "-ResultsPath", $results,
        "-LogFile", $log
    )
    if ($ProjectPath) {
        $args += @("-ProjectPath", $ProjectPath)
    }
    if ($ForceWhenEditorOpen) {
        $args += "-ForceWhenEditorOpen"
    }

    & powershell @args
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }
}
