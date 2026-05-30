param(
    [string]$OutputPath = ".agents/runtime/orpad-agent-board-live.md"
)

$ErrorActionPreference = "Stop"

$repoRoot = git rev-parse --show-toplevel 2>$null
if (-not $repoRoot) {
    Write-Error "Run this script inside a git repository."
    exit 1
}
Set-Location $repoRoot

$taskDir = Join-Path $repoRoot ".agents/tasks"
$handoffDir = Join-Path $repoRoot ".agents/handoffs"
$evidenceDir = Join-Path $repoRoot ".agents/evidence"

$tasks = @()
if (Test-Path -LiteralPath $taskDir) {
    $tasks = Get-ChildItem -LiteralPath $taskDir -Filter "*.json" |
        Sort-Object Name |
        ForEach-Object {
            $json = Get-Content -Raw -LiteralPath $_.FullName | ConvertFrom-Json
            [pscustomobject]@{
                Id = [string]$json.id
                Lane = [string]$json.lane
                Task = [string]$json.task
                Goal = [string]$json.goal
                ManifestPath = $_.FullName
            }
        }
}

$worktrees = @()
$rawWorktrees = git worktree list --porcelain
$current = @{}
foreach ($line in $rawWorktrees) {
    if ([string]::IsNullOrWhiteSpace($line)) {
        if ($current.worktree) {
            $worktrees += [pscustomobject]$current
        }
        $current = @{}
        continue
    }
    $parts = $line -split " ", 2
    if ($parts.Count -eq 2) {
        $current[$parts[0]] = $parts[1]
    }
}
if ($current.worktree) {
    $worktrees += [pscustomobject]$current
}

function Get-BranchForTask {
    param([string]$Lane, [string]$Task)
    return "agent/$Lane/$Task"
}

function Get-WorktreeForBranch {
    param([string]$Branch)
    foreach ($wt in $worktrees) {
        if ($wt.branch -eq "refs/heads/$Branch") {
            return $wt
        }
    }
    return $null
}

function Convert-ToComparablePath {
    param([string]$Path)
    return [System.IO.Path]::GetFullPath($Path).TrimEnd('\', '/').ToLowerInvariant()
}

function Get-WorktreeState {
    param($Worktree)
    if (-not $Worktree) { return "planned" }

    $status = git -C $Worktree.worktree status --short
    if ($status) { return "dirty" }

    $branch = if ($Worktree.branch) { $Worktree.branch -replace "^refs/heads/", "" } else { "" }
    if ($branch -and $branch -ne "main") {
        git -C $Worktree.worktree merge-base --is-ancestor HEAD main 2>$null
        if ($LASTEXITCODE -eq 0) { return "merged" }
    }

    $commit = git -C $Worktree.worktree rev-parse --short HEAD
    $base = git -C $Worktree.worktree merge-base main HEAD 2>$null
    if ($base) {
        $head = git -C $Worktree.worktree rev-parse HEAD
        if ($head -ne $base) { return "committed" }
    }
    return "ready"
}

function Get-HandoffState {
    param([string]$Lane, [string]$Task)
    $pattern = "*-$Lane-$Task.md"
    $matches = New-Object System.Collections.Generic.List[object]
    if (Test-Path -LiteralPath $handoffDir) {
        Get-ChildItem -LiteralPath $handoffDir -Filter $pattern -ErrorAction SilentlyContinue | ForEach-Object { $matches.Add($_) }
    }
    foreach ($wt in $worktrees) {
        if ((Convert-ToComparablePath $wt.worktree) -eq $script:repoRootComparable) { continue }
        $dir = Join-Path $wt.worktree ".agents/handoffs"
        if (Test-Path -LiteralPath $dir) {
            Get-ChildItem -LiteralPath $dir -Filter $pattern -ErrorAction SilentlyContinue | ForEach-Object { $matches.Add($_) }
        }
    }
    $match = $matches | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if ($match) { return $match.Name }
    return "none"
}

function Get-EvidenceState {
    param([string]$TaskId)
    $pattern = "*-$TaskId.md"
    $matches = New-Object System.Collections.Generic.List[object]
    if (Test-Path -LiteralPath $evidenceDir) {
        Get-ChildItem -LiteralPath $evidenceDir -Filter $pattern -ErrorAction SilentlyContinue | ForEach-Object { $matches.Add($_) }
    }
    foreach ($wt in $worktrees) {
        if ((Convert-ToComparablePath $wt.worktree) -eq $script:repoRootComparable) { continue }
        $dir = Join-Path $wt.worktree ".agents/evidence"
        if (Test-Path -LiteralPath $dir) {
            Get-ChildItem -LiteralPath $dir -Filter $pattern -ErrorAction SilentlyContinue | ForEach-Object { $matches.Add($_) }
        }
    }
    $match = $matches | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if ($match) { return $match.Name }
    return "none"
}

function Escape-Mermaid {
    param([string]$Text)
    return ($Text -replace '"', "'") -replace "`r?`n", " "
}

function Select-PreferredFileByName {
    param(
        [object[]]$Files,
        [string]$PreferredDir
    )

    $preferredComparable = Convert-ToComparablePath $PreferredDir
    $selected = New-Object System.Collections.Generic.List[object]
    $Files | Group-Object Name | ForEach-Object {
        $preferred = $_.Group |
            Where-Object { (Convert-ToComparablePath $_.DirectoryName) -eq $preferredComparable } |
            Sort-Object LastWriteTime -Descending |
            Select-Object -First 1
        if ($preferred) {
            [void]$selected.Add($preferred)
        }
        else {
            [void]$selected.Add(($_.Group | Sort-Object LastWriteTime -Descending | Select-Object -First 1))
        }
    }
    return $selected.ToArray()
}

$now = Get-Date -Format "yyyy-MM-dd HH:mm:ss K"
$mainBranch = git branch --show-current
$mainCommit = git rev-parse --short HEAD
$mainStatus = git status --short
$mainState = if ($mainStatus) { "dirty" } else { "clean" }
$script:repoRootComparable = Convert-ToComparablePath $repoRoot

$lines = New-Object System.Collections.Generic.List[string]
$lines.Add("# Match3LogueLike Live Agent Board")
$lines.Add("")
$lines.Add("Updated: $now")
$lines.Add("")
$lines.Add(("Main: ``{0}`` @ ``{1}`` ({2})" -f $mainBranch, $mainCommit, $mainState))
$lines.Add("")
$lines.Add("## Flow")
$lines.Add("")
$lines.Add('```mermaid')
$lines.Add("flowchart LR")
$lines.Add(('    main["main<br/>{0}<br/>{1}"]' -f $mainCommit, $mainState))

foreach ($task in $tasks) {
    $nodeId = ($task.Id -replace "[^A-Za-z0-9_]", "_")
    $branch = Get-BranchForTask -Lane $task.Lane -Task $task.Task
    $wt = Get-WorktreeForBranch -Branch $branch
    $state = Get-WorktreeState -Worktree $wt
    $handoff = Get-HandoffState -Lane $task.Lane -Task $task.Task
    $evidence = Get-EvidenceState -TaskId $task.Id
    $label = Escape-Mermaid "$($task.Id)<br/>$($task.Lane)<br/>$state<br/>handoff: $handoff<br/>evidence: $evidence"
    $lines.Add(('    {0}["{1}"]' -f $nodeId, $label))
    $lines.Add(('    main --> {0}' -f $nodeId))
}

$lines.Add('```')
$lines.Add("")
$lines.Add("## Tasks")
$lines.Add("")
$lines.Add("| Task | Lane | State | Branch | Worktree | Handoff | Evidence |")
$lines.Add("| --- | --- | --- | --- | --- | --- | --- |")

foreach ($task in $tasks) {
    $branch = Get-BranchForTask -Lane $task.Lane -Task $task.Task
    $wt = Get-WorktreeForBranch -Branch $branch
    $state = Get-WorktreeState -Worktree $wt
    $handoff = Get-HandoffState -Lane $task.Lane -Task $task.Task
    $evidence = Get-EvidenceState -TaskId $task.Id
    $path = if ($wt) { $wt.worktree } else { "" }
    $lines.Add(("| ``{0}`` | {1} | {2} | ``{3}`` | ``{4}`` | ``{5}`` | ``{6}`` |" -f $task.Id, $task.Lane, $state, $branch, $path, $handoff, $evidence))
}

$lines.Add("")
$lines.Add("## Worktrees")
$lines.Add("")
$lines.Add("| Branch | Commit | State | Path |")
$lines.Add("| --- | --- | --- | --- |")

foreach ($wt in $worktrees) {
    $path = $wt.worktree
    $branch = if ($wt.branch) { $wt.branch -replace "^refs/heads/", "" } else { "(detached)" }
    $commit = git -C $path rev-parse --short HEAD
    $status = git -C $path status --short
    $state = if ($status) { "dirty" } else { "clean" }
    $lines.Add(("| ``{0}`` | ``{1}`` | {2} | ``{3}`` |" -f $branch, $commit, $state, $path))
}

$allEvidence = New-Object System.Collections.Generic.List[object]
if (Test-Path -LiteralPath $evidenceDir) {
    Get-ChildItem -LiteralPath $evidenceDir -Filter "*.md" -ErrorAction SilentlyContinue | ForEach-Object { $allEvidence.Add($_) }
}
foreach ($wt in $worktrees) {
    if ((Convert-ToComparablePath $wt.worktree) -eq $script:repoRootComparable) { continue }
    $dir = Join-Path $wt.worktree ".agents/evidence"
    if (Test-Path -LiteralPath $dir) {
        Get-ChildItem -LiteralPath $dir -Filter "*.md" -ErrorAction SilentlyContinue | ForEach-Object { $allEvidence.Add($_) }
    }
}

$lines.Add("")
$lines.Add("## Evidence")
$lines.Add("")
if ($allEvidence.Count -eq 0) {
    $lines.Add("- none")
}
else {
    Select-PreferredFileByName -Files @($allEvidence | ForEach-Object { $_ }) -PreferredDir $evidenceDir |
        Sort-Object LastWriteTime -Descending |
        Select-Object -First 20 |
        ForEach-Object {
        $lines.Add(("- ``{0}`` ({1})" -f $_.Name, $_.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss")))
    }
}

$outputFullPath = if ([System.IO.Path]::IsPathRooted($OutputPath)) {
    $OutputPath
} else {
    Join-Path $repoRoot $OutputPath
}

New-Item -ItemType Directory -Force -Path (Split-Path $outputFullPath -Parent) | Out-Null
Set-Content -LiteralPath $outputFullPath -Value $lines -Encoding UTF8
Write-Output "Updated OrPAD live board: $outputFullPath"
