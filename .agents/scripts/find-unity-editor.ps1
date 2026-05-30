param(
    [string]$ProjectPath = ""
)

$ErrorActionPreference = "Stop"

if (-not $ProjectPath) {
    $ProjectPath = git rev-parse --show-toplevel 2>$null
}
if ($ProjectPath) {
    $ProjectPath = [System.IO.Path]::GetFullPath($ProjectPath)
}

if ($env:UNITY_EXE -and (Test-Path -LiteralPath $env:UNITY_EXE)) {
    Write-Output $env:UNITY_EXE
    exit 0
}

$running = Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" -ErrorAction SilentlyContinue
if ($running) {
    $projectMatch = $running | Where-Object {
        $_.ExecutablePath -and (
            -not $ProjectPath -or
            ($_.CommandLine -replace "\\", "/") -like "*$($ProjectPath.Replace('\','/'))*"
        )
    } | Select-Object -First 1

    if ($projectMatch -and (Test-Path -LiteralPath $projectMatch.ExecutablePath)) {
        Write-Output $projectMatch.ExecutablePath
        exit 0
    }

    $any = $running | Where-Object { $_.ExecutablePath -and (Test-Path -LiteralPath $_.ExecutablePath) } | Select-Object -First 1
    if ($any) {
        Write-Output $any.ExecutablePath
        exit 0
    }
}

$roots = @(
    "C:\Program Files\Unity\Hub\Editor",
    "C:\Program Files\Unity",
    "C:\Program Files (x86)\Unity",
    "D:\Unity",
    "D:\Unity2"
)

foreach ($root in $roots) {
    if (-not (Test-Path -LiteralPath $root)) { continue }
    $match = Get-ChildItem -LiteralPath $root -Recurse -Filter "Unity.exe" -ErrorAction SilentlyContinue |
        Sort-Object FullName -Descending |
        Select-Object -First 1
    if ($match) {
        Write-Output $match.FullName
        exit 0
    }
}

Write-Error "Unity.exe not found. Set UNITY_EXE or install Unity Editor."
exit 1
