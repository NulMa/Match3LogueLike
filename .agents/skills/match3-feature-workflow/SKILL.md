---
name: match3-feature-workflow
description: Implement Match3LogueLike features safely. Use when adding or changing Board, Combat, Roguelike, UI, Data, enemies, relics, skills, statuses, tiles, rewards, shops, saves, localization, or tests.
---

# Match3 Feature Workflow

Use this workflow for gameplay/content/UI changes.

## Decide The Lane

- Board: grid, swaps, matching, gravity, spawn weights, special tiles.
- Combat: turns, HP, shield, skills, enemy actions, statuses, damage.
- Roguelike: run state, map, rewards, relics, shop, rest, events.
- Data: SO schemas, enums, interfaces, config data.
- UI: HUD, overlays, popups, skill bar, status icons, localization display.
- Scene: explicitly assigned scene, prefab, and serialized asset work.
- Verify: Unity MCP, batchmode, Game View, and evidence capture.

If the task crosses lanes, design the EventBus contract first.

## Implementation Rules

- Use `EventBus` for Board/Combat/UI boundaries.
- Add events in the shared/core event layer before wiring producers and consumers.
- Put tunable numbers in ScriptableObject/config data.
- Keep `Match3.Data` free of MonoBehaviour.
- Use `LocalizationManager.Get(key)` for user-facing text.
- Do not edit scenes/prefabs/assets in parallel unless this worker owns that lane.

## Common Sequences

Status effect:

1. Add enum/data fields in Data.
2. Implement Combat application and ticking.
3. Emit EventBus updates.
4. Update UI subscription/display.
5. Add tests or a Unity MCP console/test pass.

Relic or modifier:

1. Confirm `RelicData` or `SkillModifierData` shape.
2. Implement effect in the manager/executor layer.
3. Keep drop and balance values in SO/config.
4. Verify reward UI and EventBus flow.

UI component:

1. Identify source events.
2. Subscribe/unsubscribe in lifecycle methods.
3. Treat UI as a projection of game state, not the owner.
4. Use localization keys.

## Verification

Run narrow checks:

```powershell
rg "FindObjectOfType|\\.Find\\(" Assets/_Project/Scripts
rg "using Match3\\.Combat" Assets/_Project/Scripts/Board
rg "using Match3\\.Board" Assets/_Project/Scripts/Combat
```

Use Unity MCP `read_console` after refresh/compile. Run tests when logic changed.
