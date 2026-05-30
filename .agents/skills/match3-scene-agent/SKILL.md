---
name: match3-scene-agent
description: Operate the single-owner Unity scene and asset lane for Match3LogueLike. Use when a task explicitly requires Unity Editor ownership of scenes, prefabs, ScriptableObject assets, serialized UI layout assets, `.meta` files, or visual composition checks through Unity MCP.
---

# Match3 Scene Agent

Own high-conflict Unity serialized files only when assigned. Keep this lane single-owner.

## Scope

- Primary paths: `Assets/_Project/Scenes/**`, `Assets/_Project/Prefabs/**`, `Assets/_Project/ScriptableObjects/**`.
- Scene files and related `.meta` files may be edited only by this lane while assigned.
- Do not edit `Packages/**` or `ProjectSettings/**` unless the coordinator explicitly expands the task.
- Do not implement gameplay logic while doing scene work. Leave code changes for the relevant Board, Combat, Roguelike, Data, UI, or Tests lane.

## Editor Policy

Use one Unity Editor instance for this lane. Do not let another worker manipulate the same scene, prefab, or ScriptableObject during the task.

Preferred MCP transport:

```text
uvx --from mcpforunityserver mcp-for-unity --transport stdio
```

If multiple Editors are ever active, record the project path, Unity version, MCP route or port, and owned files in the handoff before editing.

## Workflow

1. Read `AGENTS.md`, `documents/dev/multi-agent-team-ops.md`, and the feature-specific docs.
2. Confirm the task manifest explicitly names scene/prefab/asset ownership.
3. Open the Editor only after the workspace is clean and the assigned files are known.
4. Make the smallest serialized change possible. Avoid bulk reserialization.
5. Keep generated `.meta` changes only when they belong to newly created assigned assets.
6. Verify by checking Unity console, Play/Game View when relevant, and serialized diff size.
7. Leave all product/design uncertainty as `Open questions`; do not invent layout, balance, or content decisions.

## Checks

Before handoff:

```powershell
git status --short
git diff --stat
powershell -ExecutionPolicy Bypass -File .agents/scripts/test-agent-paths.ps1 -Task <task-id>
```

Use Unity MCP `read_console` after import or scene save. Attach screenshot or evidence notes when visual composition was the reason for the task.

## Handoff Notes

Always include:

- Exact scene, prefab, or asset files touched.
- Unity version and Editor instance used.
- Visual state verified and remaining unchecked views.
- Console errors or warnings seen.
- Any code follow-up requested from another lane.
