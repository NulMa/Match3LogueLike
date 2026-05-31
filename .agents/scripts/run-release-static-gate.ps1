param(
    [switch]$IncludeUnityTests,
    [switch]$ForceWhenEditorOpen
)

$ErrorActionPreference = "Stop"

$repoRoot = git rev-parse --show-toplevel 2>$null
if (-not $repoRoot) {
    Write-Error "Run this script inside a git repository."
    exit 1
}
Set-Location $repoRoot

$failures = @()

function Invoke-GateStep([string]$Name, [scriptblock]$Step) {
    Write-Output ""
    Write-Output "== $Name =="
    try {
        & $Step
        if ($LASTEXITCODE -ne 0) {
            throw "$Name exited with code $LASTEXITCODE"
        }
        Write-Output "PASS: $Name"
    } catch {
        Write-Output "FAIL: $Name"
        Write-Output $_.Exception.Message
        $script:failures += $Name
    }
}

function Add-MissingCompileItems([string]$ProjectText, [string]$SourceDir) {
    $files = Get-ChildItem -LiteralPath $SourceDir -Filter "*.cs" -Recurse |
        ForEach-Object { $_.FullName.Substring($repoRoot.Length + 1).Replace("/", "\") } |
        Sort-Object

    $insert = @()
    foreach ($file in $files) {
        $escaped = [regex]::Escape($file)
        if ($ProjectText -notmatch $escaped) {
            $insert += "    <Compile Include=`"$file`" />"
        }
    }

    if ($insert.Count -eq 0) {
        return $ProjectText
    }

    $block = ($insert -join "`r`n") + "`r`n"
    return $ProjectText -replace '(?s)(<ItemGroup>\s*(?:<Compile Include="[^"]+" />\s*)+)', "`$1$block"
}

function Add-ProjectReferenceIfMissing([string]$ProjectText, [string]$ProjectFile, [string]$Guid, [string]$Name) {
    if ($ProjectText -match [regex]::Escape($ProjectFile)) {
        return $ProjectText
    }

    $ref = @"
    <ProjectReference Include="$ProjectFile">
      <Project>{$Guid}</Project>
      <Name>$Name</Name>
    </ProjectReference>
"@
    return $ProjectText.Replace(
        "</ItemGroup>`r`n  <Import Project=`"`$(MSBuildToolsPath)\Microsoft.CSharp.targets`" />",
        "$ref  </ItemGroup>`r`n  <Import Project=`"`$(MSBuildToolsPath)\Microsoft.CSharp.targets`" />")
}

function Invoke-TestProjectCompile([string]$Project, [string]$SourceDir, [string]$TempProject, [switch]$NeedsRoguelike) {
    $src = Get-Content -Raw -LiteralPath $Project
    $src = Add-MissingCompileItems $src $SourceDir

    if ($NeedsRoguelike) {
        $src = Add-ProjectReferenceIfMissing $src "Match3.Roguelike.csproj" "FB1457ED-A61B-5435-DE01-1F907E3CC925" "Match3.Roguelike"
    }

    Set-Content -LiteralPath $TempProject -Value $src -Encoding UTF8
    try {
        dotnet build $TempProject --no-restore
        if ($LASTEXITCODE -ne 0) {
            throw "dotnet build $TempProject failed with code $LASTEXITCODE"
        }
    } finally {
        if (Test-Path -LiteralPath $TempProject) {
            Remove-Item -LiteralPath $TempProject -Force
        }
    }
}

Invoke-GateStep "git status" {
    git status --short
}
Invoke-GateStep "localization json" {
    powershell -ExecutionPolicy Bypass -File .agents/scripts/test-localization-json.ps1
}
Invoke-GateStep "ui localization guard" {
    powershell -ExecutionPolicy Bypass -File .agents/scripts/test-ui-localization-guard.ps1
}
Invoke-GateStep "smoke suite registration" {
    powershell -ExecutionPolicy Bypass -File .agents/scripts/test-smoke-suite-registration.ps1
}
Invoke-GateStep "architecture bans" {
    powershell -ExecutionPolicy Bypass -File .agents/scripts/test-architecture-bans.ps1
}
Invoke-GateStep "architecture scan" {
    powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1
}
Invoke-GateStep "data build" {
    dotnet build Match3.Data.csproj --no-restore
}
Invoke-GateStep "core build" {
    dotnet build Match3.Core.csproj --no-restore
}
Invoke-GateStep "meta build" {
    dotnet build Match3.Meta.csproj --no-restore
}
Invoke-GateStep "ads build" {
    dotnet build Match3.Ads.csproj --no-restore
}
Invoke-GateStep "board build" {
    dotnet build Match3.Board.csproj --no-restore
}
Invoke-GateStep "combat build" {
    dotnet build Match3.Combat.csproj --no-restore
}
Invoke-GateStep "roguelike build" {
    dotnet build Match3.Roguelike.csproj --no-restore
}
Invoke-GateStep "ui build" {
    dotnet build Match3.UI.csproj --no-restore
}
Invoke-GateStep "playmode compile" {
    Invoke-TestProjectCompile "Match3.Tests.PlayMode.csproj" "Assets/Tests/PlayMode" "Match3.Tests.PlayMode.StaticGate.csproj"
}
Invoke-GateStep "editmode compile" {
    Invoke-TestProjectCompile "Match3.Tests.EditMode.csproj" "Assets/Tests/EditMode" "Match3.Tests.EditMode.StaticGate.csproj" -NeedsRoguelike
}

if ($IncludeUnityTests) {
    Invoke-GateStep "feature smoke tests" {
        $args = @("-ExecutionPolicy", "Bypass", "-File", ".agents/scripts/run-feature-smoke-tests.ps1", "-ContinueOnFailure")
        if ($ForceWhenEditorOpen) { $args += "-ForceWhenEditorOpen" }
        & powershell @args
    }
    Invoke-GateStep "save editmode smoke" {
        $args = @("-ExecutionPolicy", "Bypass", "-File", ".agents/scripts/run-unity-editmode-tests.ps1", "-TestFilter", "Match3.Tests.SaveManagerPhase1SmokeTests")
        if ($ForceWhenEditorOpen) { $args += "-ForceWhenEditorOpen" }
        & powershell @args
    }
}

Write-Output ""
if ($failures.Count -gt 0) {
    Write-Output "Release static gate failed:"
    $failures | ForEach-Object { Write-Output "  $_" }
    exit 1
}

Write-Output "Release static gate passed."
