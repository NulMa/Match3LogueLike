param(
    [string]$ComfyRoot = "C:\Unity\ComfyUI",
    [string]$HostAddress = "127.0.0.1",
    [int]$Port = 8188,
    [string]$LogDir = "tmp\production-ascii-enemy-pipeline\logs",
    [ValidateSet("stable", "experimental-lowvram", "experimental-cpuvae")]
    [string]$Profile = "stable",
    [switch]$Wait,
    [int]$WaitSeconds = 180,
    [switch]$ForceRestart,
    [switch]$StatusOnly,
    [switch]$Stop,
    [switch]$WarmupZImage,
    [int]$WarmupSeconds = 1800
)

$ErrorActionPreference = "Stop"

function Get-RepoRoot {
    $repoRoot = git rev-parse --show-toplevel 2>$null
    if (-not $repoRoot) {
        throw "Run this script inside a git repository."
    }
    return $repoRoot.Trim()
}

function Get-ComfyProcess {
    param(
        [string]$Root,
        [int]$ServerPort
    )

    $escapedRoot = [System.Management.Automation.WildcardPattern]::Escape($Root)
    Get-CimInstance Win32_Process |
        Where-Object {
            $_.Name -match '^python(w)?\.exe$' -and
            $_.CommandLine -like "*$escapedRoot*" -and
            $_.CommandLine -like "*main.py*" -and
            $_.CommandLine -like "*--port*" -and
            $_.CommandLine -like "*$ServerPort*"
        }
}

function Test-ComfyServer {
    param(
        [string]$BaseUrl,
        [int]$TimeoutSec = 2
    )

    try {
        return Invoke-RestMethod -Uri "$BaseUrl/system_stats" -TimeoutSec $TimeoutSec
    }
    catch {
        return $null
    }
}

function Stop-ComfyProcess {
    param(
        [string]$Root,
        [int]$ServerPort
    )

    $processes = @(Get-ComfyProcess -Root $Root -ServerPort $ServerPort)
    foreach ($process in $processes) {
        Write-Output "Stopping ComfyUI process $($process.ProcessId)."
        Stop-Process -Id $process.ProcessId -Force -ErrorAction SilentlyContinue
    }
}

function Get-ProfileArgs {
    param([string]$Name)

    switch ($Name) {
        "stable" {
            return @("--disable-auto-launch", "--disable-dynamic-vram")
        }
        "experimental-lowvram" {
            return @("--disable-auto-launch", "--disable-dynamic-vram", "--lowvram", "--fp8_e4m3fn-text-enc", "--cpu-vae", "--disable-pinned-memory")
        }
        "experimental-cpuvae" {
            return @("--disable-auto-launch", "--disable-dynamic-vram", "--cpu-vae")
        }
    }
}

function Wait-ComfyServer {
    param(
        [string]$BaseUrl,
        [int]$Seconds
    )

    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline) {
        $stats = Test-ComfyServer -BaseUrl $BaseUrl -TimeoutSec 5
        if ($stats -ne $null) {
            return $stats
        }
        Start-Sleep -Seconds 2
    }
    return $null
}

function Invoke-ComfyJson {
    param(
        [string]$BaseUrl,
        [string]$Path,
        [object]$Body = $null,
        [int]$TimeoutSec = 30
    )

    if ($null -eq $Body) {
        return Invoke-RestMethod -Uri "$BaseUrl$Path" -TimeoutSec $TimeoutSec
    }

    $json = $Body | ConvertTo-Json -Depth 32 -Compress
    return Invoke-RestMethod -Method Post -Uri "$BaseUrl$Path" -ContentType "application/json" -Body $json -TimeoutSec $TimeoutSec
}

function Invoke-ZImageWarmup {
    param(
        [string]$BaseUrl,
        [int]$TimeoutSeconds
    )

    Write-Output "Starting Z-Image warmup. This intentionally pays the model-load cost once."

    $workflow = @{
        "1" = @{
            class_type = "UNETLoader"
            inputs = @{
                unet_name = "z_image_turbo_bf16.safetensors"
                weight_dtype = "fp8_e4m3fn"
            }
        }
        "2" = @{
            class_type = "ModelSamplingFlux"
            inputs = @{
                model = @("1", 0)
                max_shift = 1.15
                base_shift = 0.5
                width = 256
                height = 256
            }
        }
        "3" = @{
            class_type = "CLIPLoader"
            inputs = @{
                clip_name = "qwen_3_4b.safetensors"
                type = "qwen_image"
                device = "default"
            }
        }
        "4" = @{
            class_type = "VAELoader"
            inputs = @{
                vae_name = "ae.safetensors"
            }
        }
        "5" = @{
            class_type = "TextEncodeZImageOmni"
            inputs = @{
                clip = @("11", 1)
                prompt = "warmup, single small flat color chibi fantasy sprite on plain white background"
                auto_resize_images = $true
            }
        }
        "6" = @{
            class_type = "TextEncodeZImageOmni"
            inputs = @{
                clip = @("11", 1)
                prompt = "text, logo, watermark, complex background"
                auto_resize_images = $true
            }
        }
        "7" = @{
            class_type = "EmptyLatentImage"
            inputs = @{
                width = 256
                height = 256
                batch_size = 1
            }
        }
        "8" = @{
            class_type = "KSampler"
            inputs = @{
                model = @("11", 0)
                seed = 606110000
                steps = 1
                cfg = 1.0
                sampler_name = "euler"
                scheduler = "simple"
                positive = @("5", 0)
                negative = @("6", 0)
                latent_image = @("7", 0)
                denoise = 1.0
            }
        }
        "9" = @{
            class_type = "VAEDecode"
            inputs = @{
                samples = @("8", 0)
                vae = @("4", 0)
            }
        }
        "10" = @{
            class_type = "SaveImage"
            inputs = @{
                images = @("9", 0)
                filename_prefix = "match3_warmup/zimage_warmup"
            }
        }
        "11" = @{
            class_type = "LoraLoader"
            inputs = @{
                model = @("2", 0)
                clip = @("3", 0)
                lora_name = "zimage_flat_color_v2.1.safetensors"
                strength_model = 0.5
                strength_clip = 0.5
            }
        }
    }

    $submit = Invoke-ComfyJson -BaseUrl $BaseUrl -Path "/prompt" -Body @{ prompt = $workflow } -TimeoutSec 30
    $promptId = $submit.prompt_id
    Write-Output "Warmup prompt: $promptId"

    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        try {
            $history = Invoke-ComfyJson -BaseUrl $BaseUrl -Path "/history/$promptId" -TimeoutSec 60
            if ($history.PSObject.Properties.Name -contains $promptId) {
                $entry = $history.$promptId
                if ($entry.status.completed -eq $false) {
                    $message = $entry.status.messages | ConvertTo-Json -Depth 16
                    throw "Z-Image warmup failed: $message"
                }
                Write-Output "Z-Image warmup complete."
                return
            }
        }
        catch {
            Write-Output "Warmup polling wait: $($_.Exception.Message)"
        }
        Start-Sleep -Seconds 5
    }

    throw "Z-Image warmup did not finish within $TimeoutSeconds seconds."
}

$repoRoot = Get-RepoRoot
Set-Location $repoRoot

if (-not (Test-Path -LiteralPath $ComfyRoot)) {
    throw "ComfyUI root not found: $ComfyRoot"
}

$pythonExe = Join-Path $ComfyRoot ".venv\Scripts\python.exe"
$mainPy = Join-Path $ComfyRoot "main.py"
if (-not (Test-Path -LiteralPath $pythonExe)) {
    throw "ComfyUI python not found: $pythonExe"
}
if (-not (Test-Path -LiteralPath $mainPy)) {
    throw "ComfyUI main.py not found: $mainPy"
}

$baseUrl = "http://$HostAddress`:$Port"

if ($Stop) {
    Stop-ComfyProcess -Root $ComfyRoot -ServerPort $Port
    Write-Output "Stopped ComfyUI processes for $baseUrl."
    exit 0
}

if ($ForceRestart) {
    Stop-ComfyProcess -Root $ComfyRoot -ServerPort $Port
    Start-Sleep -Seconds 2
}

$stats = Test-ComfyServer -BaseUrl $baseUrl -TimeoutSec 2
if ($stats -ne $null) {
    Write-Output "ComfyUI already running: $baseUrl"
    Write-Output "Version: $($stats.system.comfyui_version)"
    Write-Output "Python: $($stats.system.python_version)"
    if ($stats.devices -and $stats.devices.Count -gt 0) {
        Write-Output "Device: $($stats.devices[0].name)"
    }
    if ($WarmupZImage) {
        Invoke-ZImageWarmup -BaseUrl $baseUrl -TimeoutSeconds $WarmupSeconds
    }
    exit 0
}

if ($StatusOnly) {
    $processes = @(Get-ComfyProcess -Root $ComfyRoot -ServerPort $Port)
    if ($processes.Count -eq 0) {
        Write-Output "ComfyUI is not running for $baseUrl."
        exit 1
    }

    Write-Output "ComfyUI process exists but API is not responding:"
    foreach ($process in $processes) {
        Write-Output "- PID $($process.ProcessId): $($process.CommandLine)"
    }
    exit 2
}

$absoluteLogDir = if ([System.IO.Path]::IsPathRooted($LogDir)) { $LogDir } else { Join-Path $repoRoot $LogDir }
New-Item -ItemType Directory -Force -Path $absoluteLogDir | Out-Null

$timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
$stdoutLog = Join-Path $absoluteLogDir "comfyui-persistent-$timestamp.out.log"
$stderrLog = Join-Path $absoluteLogDir "comfyui-persistent-$timestamp.err.log"

$args = @(
    "main.py",
    "--listen", $HostAddress,
    "--port", "$Port"
) + (Get-ProfileArgs -Name $Profile)

Write-Output "Starting ComfyUI persistent server..."
Write-Output "URL: $baseUrl"
Write-Output "Profile: $Profile"
Write-Output "Args: $($args -join ' ')"
Write-Output "Stdout: $stdoutLog"
Write-Output "Stderr: $stderrLog"

Start-Process `
    -FilePath $pythonExe `
    -ArgumentList $args `
    -WorkingDirectory $ComfyRoot `
    -WindowStyle Hidden `
    -RedirectStandardOutput $stdoutLog `
    -RedirectStandardError $stderrLog

if ($Wait) {
    $stats = Wait-ComfyServer -BaseUrl $baseUrl -Seconds $WaitSeconds
    if ($stats -eq $null) {
        Write-Error "ComfyUI did not become ready within $WaitSeconds seconds. Check $stderrLog"
        exit 1
    }

    Write-Output "ComfyUI ready: $baseUrl"
    Write-Output "Version: $($stats.system.comfyui_version)"
    if ($stats.devices -and $stats.devices.Count -gt 0) {
        Write-Output "Device: $($stats.devices[0].name)"
    }
}
else {
    Write-Output "Started. Use -Wait to block until /system_stats responds."
}

if ($WarmupZImage) {
    $stats = Wait-ComfyServer -BaseUrl $baseUrl -Seconds $WaitSeconds
    if ($stats -eq $null) {
        Write-Error "ComfyUI is not ready for warmup. Check $stderrLog"
        exit 1
    }
    Invoke-ZImageWarmup -BaseUrl $baseUrl -TimeoutSeconds $WarmupSeconds
}
