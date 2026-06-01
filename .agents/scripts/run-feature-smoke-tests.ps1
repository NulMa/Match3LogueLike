param(
    [string]$ProjectPath = "",
    [string[]]$Suites = @("node-overlay", "shop-flow", "board-input-recovery", "board-special-combos", "combat-turn-transition-ui", "skill-executor-effects", "skill-slot-ui", "battle-generated-ui", "reward-overlay", "overlay-interactions", "map-event-system", "run-loop-scene", "player-status-panel", "damage-number-pooling", "game-over-actions"),
    [switch]$ForceWhenEditorOpen,
    [switch]$ListSuites,
    [switch]$ContinueOnFailure
)

$ErrorActionPreference = "Stop"

$repoRoot = git rev-parse --show-toplevel 2>$null
if (-not $repoRoot) {
    Write-Error "Run this script inside a git repository."
    exit 1
}
Set-Location $repoRoot

$filters = [ordered]@{
    "node-overlay"           = "Match3.Tests.NodeOverlaySmokeTests"
    "shop-flow"              = "Match3.Tests.ShopFlowSmokeTests"
    "board-input-recovery"   = "Match3.Tests.BoardInputRecoverySmokeTests"
    "board-special-combos"   = "Match3.Tests.BoardSpecialComboSmokeTests"
    "combat-turn-transition-ui" = "Match3.Tests.CombatTurnTransitionUiSmokeTests"
    "skill-executor-effects" = "Match3.Tests.SkillExecutorComputedSkillTests"
    "skill-slot-ui"         = "Match3.Tests.SkillSlotUiSmokeTests"
    "battle-generated-ui"    = "Match3.Tests.GeneratedBattleUiSmokeTests"
    "reward-overlay"         = "Match3.Tests.RewardOverlayTests"
    "overlay-interactions"   = "Match3.Tests.OverlayInteractionRegressionSmokeTests"
    "map-event-system"       = "Match3.Tests.MapScreenEventSystemTests"
    "run-loop-scene"         = "Match3.Tests.RunLoopSceneSmokeTests"
    "player-status-panel"    = "Match3.Tests.PlayerStatusPanelTests"
    "damage-number-pooling"  = "Match3.Tests.DamageNumberPoolingTests"
    "game-over-actions"      = "Match3.Tests.GameOverButtonActionSmokeTests"
}

$normalizedSuites = @()
foreach ($suite in $Suites) {
    foreach ($part in ($suite -split ",")) {
        $trimmed = $part.Trim()
        if ($trimmed) {
            $normalizedSuites += $trimmed
        }
    }
}
$Suites = $normalizedSuites

if ($ListSuites) {
    Write-Output "Known smoke suites:"
    foreach ($entry in $filters.GetEnumerator()) {
        Write-Output "  $($entry.Key) -> $($entry.Value)"
    }
    exit 0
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

$failures = @()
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
        $failures += [pscustomobject]@{
            Suite = $suite
            ExitCode = $LASTEXITCODE
            Results = $results
            Log = $log
        }

        if (-not $ContinueOnFailure) {
            exit $LASTEXITCODE
        }
    }
}

if ($failures.Count -gt 0) {
    Write-Output ""
    Write-Output "Smoke suite failures:"
    foreach ($failure in $failures) {
        Write-Output "  $($failure.Suite): exit $($failure.ExitCode), results=$($failure.Results), log=$($failure.Log)"
    }
    exit $failures[0].ExitCode
}

Write-Output "All requested smoke suites passed."
