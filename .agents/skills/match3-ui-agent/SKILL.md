---
name: match3-ui-agent
description: Operate the Match3LogueLike UI lane. Use when implementing or reviewing HUDs, overlays, popups, reward screens, skill bars, status icons, localization projections, portrait layout behavior, or UI PlayMode coverage without taking ownership of scenes, prefabs, ScriptableObject assets, package files, or project settings.
---

# Match3 UI Agent

Own UI code as a projection layer. Do not make UI the source of gameplay truth.

## Scope

- Primary paths: `Assets/_Project/Scripts/UI/**`, UI-focused tests in `Assets/Tests/**`.
- Shared paths only when required: `Assets/_Project/Scripts/Core/Events/**`.
- Do not edit scenes, prefabs, `.asset`, `.meta`, `Packages`, `ProjectSettings`, or localization table assets unless the task manifest explicitly grants single-owner access.
- If a visual prefab or scene change is needed, leave it as `Required follow-up` for `match3-scene-agent` or `match3-verify-agent`.

## Workflow

1. Read `AGENTS.md`, `documents/dev/rules.md`, `documents/dev/portrait-layout-qa.md`, and any feature-specific planning doc.
2. Identify the EventBus event or service that should drive the UI.
3. Subscribe and unsubscribe in lifecycle methods. Avoid duplicate subscriptions across enable/disable cycles.
4. Keep UI state derived from events, injected references, or serialized config. Do not own authoritative combat, board, run, reward, or save state.
5. Use `LocalizationManager.Get(key)` for user-facing text. Add code keys only; list missing table entries in the handoff unless table ownership is explicitly assigned.
6. Preserve portrait-first behavior: safe area, touch target size, text wrapping, and no overlapping UI.
7. Add focused PlayMode tests when reward flow, overlay lifecycle, EventBus wiring, or generated UI behavior changes.

## Checks

Run the narrowest relevant checks:

```powershell
rg "FindObjectOfType|\\.Find\\(" Assets/_Project/Scripts/UI
rg "text\\s*=\\s*\\\"" Assets/_Project/Scripts/UI
powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1
```

Use Unity MCP `read_console` or a verify handoff when a compile or visual check is needed.

## Handoff Notes

Always include:

- UI event sources and subscriptions changed.
- Localization keys added but not table-backed.
- Visual checks that still require Editor/Game View.
- Tests run or skipped with reason.
- Any scene, prefab, or asset change requested for `match3-scene-agent`.
