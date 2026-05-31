param(
    [string]$ProjectPath = "",
    [string]$TestFilter = "",
    [string]$ResultsPath = ".agents/runtime/unity-playmode-results.xml",
    [string]$LogFile = ".agents/runtime/unity-playmode.log",
    [string]$EvidenceDir = ".agents/evidence",
    [switch]$ForceWhenEditorOpen
)

$ErrorActionPreference = "Stop"

$repoRoot = git rev-parse --show-toplevel 2>$null
if (-not $repoRoot) {
    Write-Error "Run this script inside a git repository."
    exit 1
}
Set-Location $repoRoot

if (-not $ProjectPath) {
    $ProjectPath = $repoRoot
}
$ProjectPath = [System.IO.Path]::GetFullPath($ProjectPath)

$unityExe = & (Join-Path $PSScriptRoot "find-unity-editor.ps1") -ProjectPath $ProjectPath
if (-not $unityExe) {
    Write-Error "Unity.exe not found."
    exit 1
}

$projectPathPortable = $ProjectPath.Replace("\", "/")
$openEditor = Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" -ErrorAction SilentlyContinue |
    Where-Object {
        $_.CommandLine -and ($_.CommandLine -replace "\\", "/") -like "*$projectPathPortable*" -and
        $_.CommandLine -notlike "*AssetImportWorker*"
    } |
    Select-Object -First 1

if ($openEditor -and -not $ForceWhenEditorOpen) {
    Write-Error "Unity Editor is already open for this project (PID $($openEditor.ProcessId)). Close it or pass -ForceWhenEditorOpen."
    exit 2
}

$resultsFullPath = if ([System.IO.Path]::IsPathRooted($ResultsPath)) { $ResultsPath } else { Join-Path $repoRoot $ResultsPath }
$logFullPath = if ([System.IO.Path]::IsPathRooted($LogFile)) { $LogFile } else { Join-Path $repoRoot $LogFile }
New-Item -ItemType Directory -Force -Path (Split-Path $resultsFullPath -Parent) | Out-Null
New-Item -ItemType Directory -Force -Path (Split-Path $logFullPath -Parent) | Out-Null

$args = @(
    "-batchmode",
    "-projectPath", $ProjectPath,
    "-runTests",
    "-testPlatform", "PlayMode",
    "-testResults", $resultsFullPath,
    "-logFile", $logFullPath
)
if ($TestFilter) {
    $args += @("-testFilter", $TestFilter)
}

Write-Output "Unity: $unityExe"
Write-Output "Project: $ProjectPath"
Write-Output "Results: $resultsFullPath"
Write-Output "Log: $logFullPath"
Write-Output "Command arguments:"
$args | ForEach-Object { Write-Output "  $_" }

$process = Start-Process -FilePath $unityExe -ArgumentList $args -Wait -PassThru -NoNewWindow
Write-Output "Unity exit code: $($process.ExitCode)"

$missingResults = -not (Test-Path -LiteralPath $resultsFullPath)
$criticalLogMatches = @()
if (Test-Path -LiteralPath $resultsFullPath) {
    Write-Output "Test results written: $resultsFullPath"
}
else {
    Write-Output "Test results missing: $resultsFullPath"
}
if (Test-Path -LiteralPath $logFullPath) {
    Write-Output "Log written: $logFullPath"
    $errors = Select-String -LiteralPath $logFullPath -Pattern " error |Exception|Compilation failed|Script compilation failed" -CaseSensitive:$false -ErrorAction SilentlyContinue
    if ($errors) {
        Write-Output "Potential errors in Unity log:"
        $errors | Select-Object -First 20 | ForEach-Object { Write-Output $_.Line }
    }

    $criticalPatterns = @(
        "NullReferenceException",
        "MissingReferenceException",
        "AssertionException",
        "Scripts have compiler errors",
        "Script compilation failed",
        "Compilation failed",
        "Native Crash Reporting",
        "fatal error in the mono runtime"
    )
    $criticalLogMatches = @(
        Select-String -LiteralPath $logFullPath -Pattern $criticalPatterns -CaseSensitive:$false -ErrorAction SilentlyContinue
    )
    if ($criticalLogMatches.Count -gt 0) {
        Write-Output "Critical Unity log matches:"
        $criticalLogMatches | Select-Object -First 20 | ForEach-Object { Write-Output $_.Line }
    }
}

$criticalLogFailure = $criticalLogMatches.Count -gt 0

if ($process.ExitCode -ne 0 -or $missingResults -or $criticalLogFailure) {
    New-Item -ItemType Directory -Force -Path $EvidenceDir | Out-Null
    $timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
    $evidencePath = Join-Path $EvidenceDir "$timestamp-unity-playmode.md"
    $effectiveExitCode = if ($process.ExitCode -ne 0) { $process.ExitCode } elseif ($criticalLogFailure) { 4 } else { 3 }
    $evidence = @(
        "# Unity PlayMode Evidence",
        "",
        "Generated: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss K')",
        "Unity: $unityExe",
        "Project: $ProjectPath",
        "TestFilter: $TestFilter",
        "ExitCode: $effectiveExitCode",
        "UnityProcessExitCode: $($process.ExitCode)",
        "ResultsMissing: $missingResults",
        "CriticalLogFailure: $criticalLogFailure",
        "Results: $resultsFullPath",
        "Log: $logFullPath",
        "",
        "## Command",
        "",
        '```text',
        "$unityExe $($args -join ' ')",
        '```'
    )
    if ($criticalLogFailure) {
        $evidence += @("", "## Critical Log Matches", "", '```text')
        $evidence += $criticalLogMatches | Select-Object -First 20 | ForEach-Object { $_.Line }
        $evidence += '```'
    }
    if (Test-Path -LiteralPath $logFullPath) {
        $evidence += @("", "## Log Tail", "", '```text')
        $evidence += Get-Content -LiteralPath $logFullPath -Tail 80
        $evidence += '```'
    }
    Set-Content -LiteralPath $evidencePath -Value $evidence -Encoding UTF8
    Write-Output "Evidence written: $evidencePath"
    exit $effectiveExitCode
}

New-Item -ItemType Directory -Force -Path $EvidenceDir | Out-Null
$timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
$evidencePath = Join-Path $EvidenceDir "$timestamp-unity-playmode.md"
$evidence = @(
    "# Unity PlayMode Evidence",
    "",
    "Generated: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss K')",
    "Unity: $unityExe",
    "Project: $ProjectPath",
    "TestFilter: $TestFilter",
    "ExitCode: 0",
    "Results: $resultsFullPath",
    "Log: $logFullPath"
)
Set-Content -LiteralPath $evidencePath -Value $evidence -Encoding UTF8
Write-Output "Evidence written: $evidencePath"
