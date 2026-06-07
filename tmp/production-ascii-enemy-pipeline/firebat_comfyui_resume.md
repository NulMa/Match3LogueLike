# FireBat ComfyUI Resume Note

Date: 2026-06-05

## Current State

- ComfyUI server was launched at `http://127.0.0.1:8188`.
- Queue was cleared after an accidental FireBat run attempt.
- No new `fire_bat.png` was saved under `tmp/production-ascii-enemy-pipeline/originals`.
- Existing built-in image result remains:
  - `tmp/production-ascii-enemy-pipeline/originals/fire_bat_long_hair_v1.png`

## Local ComfyUI Stack

- Launcher: `tmp/launch_comfy_no_wmi.py`
- Base model: `z_image_turbo_bf16.safetensors`
- Text encoder: `qwen_3_4b.safetensors`
- VAE: `ae.safetensors`
- LoRA: `zimage_flat_color_v2.1.safetensors`
- LoRA strength: `0.5`

## FireBat Workflow Files

- API workflow:
  - `tmp/production-ascii-enemy-pipeline/fire_bat_api_workflow.json`
  - `C:\Unity\ComfyUI\user\default\workflows\match3_fire_bat_api_workflow.json`
- UI workflow:
  - `tmp/production-ascii-enemy-pipeline/fire_bat_ui_workflow.json`
  - `C:\Unity\ComfyUI\user\default\workflows\match3_fire_bat_ui_workflow.json`
  - `C:\Unity\ComfyUI\user\default\match3_fire_bat_ui_workflow.json`

## Next Step

After Chrome/Codex browser connection is detected, open `http://127.0.0.1:8188`, load `match3_fire_bat_ui_workflow.json`, verify the graph visually, then queue exactly one FireBat generation.
