param(
    [string[]]$SourceRoots = @("Assets/_Project/Scripts/UI"),
    [switch]$IncludeEditor
)

$ErrorActionPreference = "Stop"

$repoRoot = git rev-parse --show-toplevel 2>$null
if (-not $repoRoot) {
    Write-Error "Run this script inside a git repository."
    exit 1
}
Set-Location $repoRoot

function Convert-ToRepoPath([string]$Path) {
    $full = [System.IO.Path]::GetFullPath($Path)
    $root = [System.IO.Path]::GetFullPath($repoRoot).TrimEnd("\", "/")
    if ($full.StartsWith($root, [System.StringComparison]::OrdinalIgnoreCase)) {
        return $full.Substring($root.Length + 1).Replace("\", "/")
    }
    return $full.Replace("\", "/")
}

function Remove-CSharpComments([string]$Text) {
    $chars = $Text.ToCharArray()
    $result = New-Object char[] $chars.Length
    $state = "code"
    $isVerbatimString = $false
    $escaped = $false

    for ($i = 0; $i -lt $chars.Length; $i++) {
        $ch = $chars[$i]
        $next = if ($i + 1 -lt $chars.Length) { $chars[$i + 1] } else { [char]0 }

        switch ($state) {
            "code" {
                if ($ch -eq "/" -and $next -eq "/") {
                    $result[$i] = " "
                    $state = "line"
                }
                elseif ($ch -eq "/" -and $next -eq "*") {
                    $result[$i] = " "
                    $state = "block"
                }
                else {
                    $result[$i] = $ch
                    if ($ch -eq '"') {
                        $prev = if ($i -gt 0) { $chars[$i - 1] } else { [char]0 }
                        $prev2 = if ($i -gt 1) { $chars[$i - 2] } else { [char]0 }
                        $isVerbatimString = $prev -eq "@" -or ($prev -eq "$" -and $prev2 -eq "@")
                        $escaped = $false
                        $state = "string"
                    }
                    elseif ($ch -eq "'") {
                        $escaped = $false
                        $state = "char"
                    }
                }
            }
            "line" {
                if ($ch -eq "`r" -or $ch -eq "`n") {
                    $result[$i] = $ch
                    $state = "code"
                }
                else {
                    $result[$i] = " "
                }
            }
            "block" {
                if ($ch -eq "`r" -or $ch -eq "`n") {
                    $result[$i] = $ch
                }
                else {
                    $result[$i] = " "
                }

                if ($ch -eq "*" -and $next -eq "/") {
                    $i++
                    $result[$i] = " "
                    $state = "code"
                }
            }
            "string" {
                $result[$i] = $ch
                if ($isVerbatimString) {
                    if ($ch -eq '"' -and $next -eq '"') {
                        $i++
                        $result[$i] = $chars[$i]
                    }
                    elseif ($ch -eq '"') {
                        $state = "code"
                    }
                }
                else {
                    if ($escaped) {
                        $escaped = $false
                    }
                    elseif ($ch -eq '\') {
                        $escaped = $true
                    }
                    elseif ($ch -eq '"') {
                        $state = "code"
                    }
                }
            }
            "char" {
                $result[$i] = $ch
                if ($escaped) {
                    $escaped = $false
                }
                elseif ($ch -eq '\') {
                    $escaped = $true
                }
                elseif ($ch -eq "'") {
                    $state = "code"
                }
            }
        }
    }

    return -join $result
}

function Get-LineNumber([int[]]$LineStarts, [int]$Index) {
    $low = 0
    $high = $LineStarts.Length - 1
    while ($low -le $high) {
        $mid = [int](($low + $high) / 2)
        if ($LineStarts[$mid] -le $Index) {
            $low = $mid + 1
        }
        else {
            $high = $mid - 1
        }
    }
    return $high + 1
}

function Get-LineStarts([string]$Text) {
    $starts = New-Object System.Collections.Generic.List[int]
    $starts.Add(0)
    for ($i = 0; $i -lt $Text.Length; $i++) {
        if ($Text[$i] -eq "`n") {
            $starts.Add($i + 1)
        }
    }
    return $starts.ToArray()
}

function ConvertFrom-CSharpLiteral([string]$Literal) {
    $trimmed = $Literal.Trim()
    if ($trimmed -notmatch '^(?<prefix>\$@|@\$|\$|@)?\"(?<body>(?:\\.|\"\"|[^\"\r\n])*)\"') {
        return $null
    }

    $prefix = [string]$Matches["prefix"]
    $body = [string]$Matches["body"]
    if ($prefix.Contains("@")) {
        return $body.Replace('""', '"')
    }

    return [regex]::Unescape($body)
}

function Test-PlayerFacingLiteral([string]$Value) {
    if ([string]::IsNullOrWhiteSpace($Value)) {
        return $false
    }

    $visibleLiteralText = [regex]::Replace($Value, '\{[^{}]*\}', '')

    # Numeric counters, TMP formats, symbols, and icon fallback glyphs are not localization regressions.
    if ($visibleLiteralText -notmatch '[\p{L}]') {
        return $false
    }

    return $true
}

function Split-CSharpArguments([string]$Text, [int]$OpenParenIndex) {
    $args = New-Object System.Collections.Generic.List[object]
    $depth = 0
    $start = $OpenParenIndex + 1
    $state = "code"
    $escaped = $false
    $isVerbatimString = $false

    for ($i = $OpenParenIndex + 1; $i -lt $Text.Length; $i++) {
        $ch = $Text[$i]
        $next = if ($i + 1 -lt $Text.Length) { $Text[$i + 1] } else { [char]0 }

        switch ($state) {
            "code" {
                if ($ch -eq '"') {
                    $prev = if ($i -gt 0) { $Text[$i - 1] } else { [char]0 }
                    $prev2 = if ($i -gt 1) { $Text[$i - 2] } else { [char]0 }
                    $isVerbatimString = $prev -eq "@" -or ($prev -eq "$" -and $prev2 -eq "@")
                    $escaped = $false
                    $state = "string"
                }
                elseif ($ch -eq "'") {
                    $escaped = $false
                    $state = "char"
                }
                elseif ($ch -eq "(" -or $ch -eq "[" -or $ch -eq "{") {
                    $depth++
                }
                elseif ($ch -eq ")" -or $ch -eq "]" -or $ch -eq "}") {
                    if ($depth -eq 0 -and $ch -eq ")") {
                        $args.Add([pscustomobject]@{ Text = $Text.Substring($start, $i - $start); Start = $start })
                        return $args
                    }
                    $depth--
                }
                elseif ($ch -eq "," -and $depth -eq 0) {
                    $args.Add([pscustomobject]@{ Text = $Text.Substring($start, $i - $start); Start = $start })
                    $start = $i + 1
                }
            }
            "string" {
                if ($isVerbatimString) {
                    if ($ch -eq '"' -and $next -eq '"') {
                        $i++
                    }
                    elseif ($ch -eq '"') {
                        $state = "code"
                    }
                }
                else {
                    if ($escaped) {
                        $escaped = $false
                    }
                    elseif ($ch -eq '\') {
                        $escaped = $true
                    }
                    elseif ($ch -eq '"') {
                        $state = "code"
                    }
                }
            }
            "char" {
                if ($escaped) {
                    $escaped = $false
                }
                elseif ($ch -eq '\') {
                    $escaped = $true
                }
                elseif ($ch -eq "'") {
                    $state = "code"
                }
            }
        }
    }

    return $args
}

function Get-TextSinkDefinitions([string]$Text) {
    $definitions = @{}
    $methodPattern = '(?s)\b(?:private|public|protected|internal)\s+(?:static\s+)?[\w<>\[\],\s\.]+\s+(?<name>\w+)\s*\((?<params>.*?)\)'
    foreach ($match in [regex]::Matches($Text, $methodPattern)) {
        $name = [string]$match.Groups["name"].Value
        $params = [string]$match.Groups["params"].Value
        $parts = @($params -split ",")
        $indexes = New-Object System.Collections.Generic.List[int]

        for ($i = 0; $i -lt $parts.Count; $i++) {
            $part = $parts[$i].Trim()
            if ($part -match '\bstring\s+(?<name>text|label|title|body|caption|displayText|buttonText)\b') {
                $indexes.Add($i)
            }
        }

        if ($indexes.Count -gt 0) {
            $definitions[$name] = $indexes.ToArray()
        }
    }

    return $definitions
}

$files = New-Object System.Collections.Generic.List[object]
foreach ($root in $SourceRoots) {
    $path = if ([System.IO.Path]::IsPathRooted($root)) { $root } else { Join-Path $repoRoot $root }
    if (-not (Test-Path -LiteralPath $path)) {
        Write-Error "Source root not found: $root"
        exit 1
    }

    Get-ChildItem -LiteralPath $path -Filter "*.cs" -Recurse | ForEach-Object {
        $repoPath = Convert-ToRepoPath $_.FullName
        if (-not $IncludeEditor -and ($repoPath -match '(^|/)(Editor|Tests?)(/|$)')) {
            return
        }
        $files.Add($_)
    }
}

$findings = New-Object System.Collections.Generic.List[object]

foreach ($file in $files) {
    $raw = Get-Content -Raw -Encoding UTF8 -LiteralPath $file.FullName
    $text = Remove-CSharpComments $raw
    $lineStarts = Get-LineStarts $raw
    $repoPath = Convert-ToRepoPath $file.FullName

    $assignmentPattern = '(?s)(?<target>\.\s*text)\s*=\s*(?<literal>(?:\$@|@\$|\$|@)?\"(?:\\.|\"\"|[^\"\r\n])*\")'
    foreach ($match in [regex]::Matches($text, $assignmentPattern)) {
        $literal = [string]$match.Groups["literal"].Value
        $value = ConvertFrom-CSharpLiteral $literal
        if (Test-PlayerFacingLiteral $value) {
            $findings.Add([pscustomobject]@{
                Path = $repoPath
                Line = Get-LineNumber $lineStarts $match.Index
                Rule = "text assignment"
                Text = $value
            })
        }
    }

    $setTextPattern = '(?s)\.SetText\s*\(\s*(?<literal>(?:\$@|@\$|\$|@)?\"(?:\\.|\"\"|[^\"\r\n])*\")'
    foreach ($match in [regex]::Matches($text, $setTextPattern)) {
        $literal = [string]$match.Groups["literal"].Value
        $value = ConvertFrom-CSharpLiteral $literal
        if (Test-PlayerFacingLiteral $value) {
            $findings.Add([pscustomobject]@{
                Path = $repoPath
                Line = Get-LineNumber $lineStarts $match.Index
                Rule = "SetText literal"
                Text = $value
            })
        }
    }

    $textSinks = Get-TextSinkDefinitions $text
    foreach ($entry in $textSinks.GetEnumerator()) {
        $name = [regex]::Escape([string]$entry.Key)
        foreach ($match in [regex]::Matches($text, "(?<![\w])$name\s*\(")) {
            $args = Split-CSharpArguments $text ($match.Index + $match.Value.LastIndexOf("("))
            foreach ($argIndex in $entry.Value) {
                if ($argIndex -ge $args.Count) {
                    continue
                }

                $arg = $args[$argIndex]
                $literal = [regex]::Match($arg.Text, '^\s*(?<literal>(?:\$@|@\$|\$|@)?\"(?:\\.|\"\"|[^\"\r\n])*\")')
                if (-not $literal.Success) {
                    continue
                }

                $value = ConvertFrom-CSharpLiteral ([string]$literal.Groups["literal"].Value)
                if (Test-PlayerFacingLiteral $value) {
                    $findings.Add([pscustomobject]@{
                        Path = $repoPath
                        Line = Get-LineNumber $lineStarts $arg.Start
                        Rule = "UI helper literal"
                        Text = $value
                    })
                }
            }
        }
    }
}

if ($findings.Count -gt 0) {
    Write-Output "Hardcoded player-facing UI text candidates found. Use LocalizationManager.Get(key) or pass localized/data text into UI helpers."
    foreach ($finding in ($findings | Sort-Object Path, Line, Rule)) {
        Write-Output "$($finding.Path):$($finding.Line): $($finding.Rule): `"$($finding.Text)`""
    }
    exit 3
}

Write-Output "UI localization guard passed."
