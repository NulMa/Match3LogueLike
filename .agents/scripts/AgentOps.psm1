if (Get-Variable -Name PSNativeCommandUseErrorActionPreference -ErrorAction SilentlyContinue) {
    $PSNativeCommandUseErrorActionPreference = $false
}

function Get-AgentLanePolicy {
    param(
        [Parameter(Mandatory = $true)]
        [ValidateSet("board", "combat", "roguelike", "ui", "scene", "data", "tests", "docs", "review", "verify")]
        [string]$Lane
    )

    $highConflictBlocked = @(
        "Assets/**/*.unity",
        "Assets/**/*.unity.meta",
        "Assets/_Project/Prefabs/**",
        "Assets/_Project/Scenes/**",
        "Assets/_Project/ScriptableObjects/**/*.asset",
        "Assets/Resources/**/*.asset",
        "Packages/**",
        "ProjectSettings/**"
    )

    $allowedByLane = @{
        board     = @("Assets/_Project/Scripts/Board/**", "Assets/Tests/**", ".agents/handoffs/**", ".agents/evidence/**")
        combat    = @("Assets/_Project/Scripts/Combat/**", "Assets/_Project/Scripts/Core/Events/**", "Assets/Tests/**", ".agents/handoffs/**", ".agents/evidence/**")
        roguelike = @("Assets/_Project/Scripts/Roguelike/**", "Assets/_Project/Scripts/Core/Events/**", "Assets/Tests/**", ".agents/handoffs/**", ".agents/evidence/**")
        ui        = @("Assets/_Project/Scripts/UI/**", "Assets/_Project/Scripts/Core/Events/**", "Assets/Tests/**", ".agents/handoffs/**", ".agents/evidence/**")
        scene     = @("Assets/_Project/Scenes/**", "Assets/_Project/Prefabs/**", "Assets/_Project/ScriptableObjects/**", "Assets/**/*.unity", "Assets/**/*.unity.meta", ".agents/handoffs/**", ".agents/evidence/**")
        data      = @("Assets/_Project/Scripts/Data/**", "Assets/_Project/Scripts/Core/Events/**", "Assets/Tests/**", ".agents/handoffs/**", ".agents/evidence/**")
        tests     = @("Assets/Tests/**", "documents/**", ".agents/**")
        docs      = @("documents/**", "AGENTS.md", ".agents/**")
        review    = @("documents/**", "AGENTS.md", ".agents/**")
        verify    = @("documents/**", "AGENTS.md", ".agents/**")
    }

    $blockedByLane = @{
        scene  = @("Packages/**", "ProjectSettings/**")
        verify = $highConflictBlocked
    }

    [pscustomobject]@{
        Lane    = $Lane
        Allowed = $allowedByLane[$Lane]
        Blocked = if ($blockedByLane.ContainsKey($Lane)) { $blockedByLane[$Lane] } else { $highConflictBlocked }
    }
}

function Test-AgentPathPattern {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Path,

        [Parameter(Mandatory = $true)]
        [string]$Pattern
    )

    $normalizedPath = $Path.Replace("\", "/")
    $normalizedPattern = $Pattern.Replace("\", "/")

    if ($normalizedPattern.EndsWith("/**")) {
        $prefix = $normalizedPattern.Substring(0, $normalizedPattern.Length - 3)
        return $normalizedPath.StartsWith($prefix)
    }

    if ($normalizedPattern.StartsWith("**/*")) {
        $suffix = $normalizedPattern.Substring(4)
        return $normalizedPath.EndsWith($suffix)
    }

    if ($normalizedPattern.Contains("*")) {
        $regex = [Regex]::Escape($normalizedPattern).Replace("\*\*", ".*").Replace("\*", "[^/]*")
        return $normalizedPath -match "^$regex$"
    }

    return $normalizedPath -eq $normalizedPattern
}

function Get-AgentTaskPath {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Task
    )

    $repoRoot = git rev-parse --show-toplevel 2>$null
    if (-not $repoRoot) {
        throw "Run this command inside a git repository."
    }

    $direct = Join-Path $repoRoot ".agents/tasks/$Task.json"
    if (Test-Path -LiteralPath $direct) {
        return $direct
    }

    $matches = Get-ChildItem -LiteralPath (Join-Path $repoRoot ".agents/tasks") -Filter "*.json" -ErrorAction SilentlyContinue |
        Where-Object { $_.BaseName -eq $Task -or $_.BaseName.EndsWith("-$Task") }

    if ($matches.Count -eq 1) {
        return $matches[0].FullName
    }
    if ($matches.Count -gt 1) {
        throw "Task name '$Task' is ambiguous: $($matches.Name -join ', ')"
    }

    throw "Task manifest not found: $Task"
}

function Get-AgentChangedFiles {
    param(
        [string]$BaseRef = ""
    )

    if (-not $BaseRef) {
        $BaseRef = "main"
    }

    $files = New-Object System.Collections.Generic.HashSet[string]

    $range = "$BaseRef...HEAD"
    $diffFiles = git -c core.autocrlf=false diff --name-only $range 2>$null
    if ($LASTEXITCODE -ne 0) {
        $diffFiles = git -c core.autocrlf=false diff --name-only $BaseRef HEAD 2>$null
    }
    foreach ($file in $diffFiles) {
        if ($file) { [void]$files.Add($file.Replace("\", "/")) }
    }

    foreach ($line in (git status --porcelain=v1 -uall 2>$null)) {
        if (-not $line -or $line.Length -lt 4) { continue }
        $path = $line.Substring(3)
        if ($path.Contains(" -> ")) {
            $path = ($path -split " -> ")[-1]
        }
        if ($path) { [void]$files.Add($path.Replace("\", "/")) }
    }

    return @($files)
}

function Get-UvExecutable {
    $cmd = Get-Command uv -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }

    $wingetUv = "C:\Users\admin\AppData\Local\Microsoft\WinGet\Packages\astral-sh.uv_Microsoft.Winget.Source_8wekyb3d8bbwe\uv.exe"
    if (Test-Path -LiteralPath $wingetUv) { return $wingetUv }

    throw "uv executable not found on PATH or known WinGet path."
}

Export-ModuleMember -Function Get-AgentLanePolicy, Test-AgentPathPattern, Get-AgentTaskPath, Get-AgentChangedFiles, Get-UvExecutable
