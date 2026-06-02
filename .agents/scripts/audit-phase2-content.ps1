param(
    [string]$EvidenceDir = ".agents/evidence",
    [switch]$WriteEvidence
)

$ErrorActionPreference = "Stop"

$repoRoot = git rev-parse --show-toplevel 2>$null
if (-not $repoRoot) {
    Write-Error "Run this script inside a git repository."
    exit 1
}
Set-Location $repoRoot

function Count-UnityRefsAfterHeader {
    param(
        [string]$Path,
        [string]$Header
    )

    if (-not (Test-Path -LiteralPath $Path)) {
        return 0
    }

    $count = 0
    $inSection = $false
    foreach ($line in Get-Content -LiteralPath $Path) {
        if ($line -match "^  $([regex]::Escape($Header)):\s*$") {
            $inSection = $true
            continue
        }

        if ($inSection -and $line -match "^  [A-Za-z_][A-Za-z0-9_]*:") {
            break
        }

        if ($inSection -and $line -match "^\s*-\s*\{fileID:\s*11400000,\s*guid:") {
            $count++
        }
    }

    return $count
}

function Count-Assets {
    param(
        [string]$Path,
        [string]$Pattern = "*.asset"
    )

    if (-not (Test-Path -LiteralPath $Path)) {
        return 0
    }

    return @(Get-ChildItem -LiteralPath $Path -Recurse -File -Filter $Pattern).Count
}

function Find-AssetsByClass {
    param(
        [string[]]$Roots,
        [string]$ClassName
    )

    $matches = @()
    foreach ($root in $Roots) {
        if (-not (Test-Path -LiteralPath $root)) {
            continue
        }

        $assets = Get-ChildItem -LiteralPath $root -Recurse -File -Filter "*.asset"
        foreach ($asset in $assets) {
            if (Select-String -LiteralPath $asset.FullName -Pattern "m_EditorClassIdentifier: .*::$([regex]::Escape($ClassName))" -Quiet) {
                $matches += $asset.FullName
            }
        }
    }

    return $matches
}

function Test-EventLocalizationKeys {
    param([string]$Path)

    $content = Get-Content -LiteralPath $Path -Raw
    $hasTitleKey = $content -match "(?m)^\s*TitleKey:\s*\S+"
    $hasDescriptionKey = $content -match "(?m)^\s*DescriptionKey:\s*\S+"
    $labelKeyMatches = [regex]::Matches($content, "(?m)^\s*LabelKey:\s*\S+")
    $choiceMatches = [regex]::Matches($content, "(?m)^\s*-\s*Label:")

    [pscustomobject]@{
        Path = $Path
        HasTitleKey = $hasTitleKey
        HasDescriptionKey = $hasDescriptionKey
        ChoiceCount = $choiceMatches.Count
        LabelKeyCount = $labelKeyMatches.Count
        Complete = $hasTitleKey -and $hasDescriptionKey -and ($choiceMatches.Count -eq $labelKeyMatches.Count)
    }
}

function Get-RepoRelativePath {
    param([string]$Path)

    $fullPath = [System.IO.Path]::GetFullPath($Path)
    $root = [System.IO.Path]::GetFullPath($repoRoot)
    if (-not $root.EndsWith("\")) {
        $root += "\"
    }

    if ($fullPath.StartsWith($root, [System.StringComparison]::OrdinalIgnoreCase)) {
        return $fullPath.Substring($root.Length).Replace("\", "/")
    }

    return $Path.Replace("\", "/")
}

$act2Path = "Assets/_Project/ScriptableObjects/Enemies/ActEnemyPool_Act2.asset"
$act3Path = "Assets/_Project/ScriptableObjects/Enemies/ActEnemyPool_Act3.asset"

$act2Combat = Count-UnityRefsAfterHeader $act2Path "CombatEnemies"
$act2Elite = Count-UnityRefsAfterHeader $act2Path "EliteEnemies"
$act2Boss = Count-UnityRefsAfterHeader $act2Path "Bosses"
$act3Combat = Count-UnityRefsAfterHeader $act3Path "CombatEnemies"
$act3Elite = Count-UnityRefsAfterHeader $act3Path "EliteEnemies"
$act3Boss = Count-UnityRefsAfterHeader $act3Path "Bosses"
$act23Total = $act2Combat + $act2Elite + $act2Boss + $act3Combat + $act3Elite + $act3Boss

$skillAssetCount = Count-Assets "Assets/_Project/ScriptableObjects/Skills"
$saveCatalogSkillRefs = Count-UnityRefsAfterHeader "Assets/Resources/SaveCatalog.asset" "Skills"
$resourceRelicCount = Count-Assets "Assets/Resources/Relics"
$relicLibraries = Find-AssetsByClass @("Assets/_Project/ScriptableObjects", "Assets/Resources") "Match3.Data.RelicLibrary"
$eventResults = @()
if (Test-Path -LiteralPath "Assets/Resources/Events") {
    foreach ($eventAsset in Get-ChildItem -LiteralPath "Assets/Resources/Events" -File -Filter "*.asset") {
        $eventResults += Test-EventLocalizationKeys $eventAsset.FullName
    }
}

$lines = @(
    "# Phase 2 Content Audit",
    "",
    "Generated: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss K')",
    "",
    "## Enemy Pools",
    "",
    "| Pool | Combat | Elite | Boss | Total |",
    "|---|---:|---:|---:|---:|",
    "| Act 2 | $act2Combat | $act2Elite | $act2Boss | $($act2Combat + $act2Elite + $act2Boss) |",
    "| Act 3 | $act3Combat | $act3Elite | $act3Boss | $($act3Combat + $act3Elite + $act3Boss) |",
    "| Act 2+3 | $($act2Combat + $act3Combat) | $($act2Elite + $act3Elite) | $($act2Boss + $act3Boss) | $act23Total |",
    "",
    "Target: 20+ Act 2/3 enemies including bosses.",
    "Status: $(if ($act23Total -ge 20) { 'PASS' } else { 'GAP - add or explicitly defer ' + (20 - $act23Total) + ' Act 2/3 entries' })",
    "",
    "## Skills",
    "",
    "SkillData assets under `Assets/_Project/ScriptableObjects/Skills`: $skillAssetCount",
    "SaveCatalog skill references: $saveCatalogSkillRefs",
    "Target: 15+ skills.",
    "Status: $(if ($skillAssetCount -ge 15 -and $saveCatalogSkillRefs -ge 15) { 'PASS' } else { 'GAP - expand skill assets and SaveCatalog wiring' })",
    "",
    "## Relics",
    "",
    "Relic assets under `Assets/Resources/Relics`: $resourceRelicCount",
    "RelicLibrary assets found: $($relicLibraries.Count)",
    "Target: 30+ relics and a wired RelicLibrary for rewards/events/shops.",
    "Status: $(if ($resourceRelicCount -ge 30 -and $relicLibraries.Count -gt 0) { 'PASS' } elseif ($resourceRelicCount -ge 30) { 'GAP - relic count is sufficient, but RelicLibrary asset/wiring is missing' } else { 'GAP - relic count and RelicLibrary wiring need work' })"
)

if ($relicLibraries.Count -gt 0) {
    $lines += ""
    $lines += "RelicLibrary paths:"
    foreach ($path in $relicLibraries) {
        $lines += "- $path"
    }
}

$lines += @(
    "",
    "## EventData Localization",
    "",
    "| Event Asset | TitleKey | DescriptionKey | LabelKeys | Complete |",
    "|---|---:|---:|---:|---:|"
)

foreach ($event in $eventResults) {
    $labelSummary = "$($event.LabelKeyCount)/$($event.ChoiceCount)"
    $lines += "| $(Get-RepoRelativePath $event.Path) | $($event.HasTitleKey) | $($event.HasDescriptionKey) | $labelSummary | $($event.Complete) |"
}

$localizedEventCount = @($eventResults | Where-Object { $_.Complete }).Count
$lines += @(
    "",
    "Status: $(if ($eventResults.Count -gt 0 -and $localizedEventCount -eq $eventResults.Count) { 'PASS' } else { 'GAP - authored EventData assets still need serialized TitleKey, DescriptionKey, and LabelKey values or explicit literal fallback acceptance' })",
    "",
    "## Summary",
    "",
    "- This audit is static and does not prove Unity import, scene wiring, or PlayMode behavior.",
    "- Use it to make Phase 2 content gaps reproducible before single-owner asset work."
)

$lines | ForEach-Object { Write-Output $_ }

if ($WriteEvidence) {
    New-Item -ItemType Directory -Force -Path $EvidenceDir | Out-Null
    $timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
    $evidencePath = Join-Path $EvidenceDir "$timestamp-phase2-content-audit.md"
    Set-Content -LiteralPath $evidencePath -Value $lines -Encoding UTF8
    Write-Output ""
    Write-Output "Evidence written: $evidencePath"
}
