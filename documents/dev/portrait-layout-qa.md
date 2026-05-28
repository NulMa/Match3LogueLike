# Portrait Layout QA

## 2026-05-29 MapScreen Pass

- Target checked: `MapScreen` in Play mode at 720x1280 portrait.
- Visual issue found: the New Run button used Korean hardcoded text while the active TMP font did not include Korean glyphs, producing square tofu characters.
- Runtime issue found: the map ScrollRect viewport used stencil `Mask` with `Sprites-Default` style materials under it, causing `Material Sprites-Default doesn't have _Stencil property` console errors.
- Fix applied: New Run label now uses `map.new_run` localization, and the map viewport uses `RectMask2D` with stencil-safe/default UI materials.
- Verification: `dotnet build Match3.UI.csproj --no-restore`, Unity script validation, Play mode 720x1280 game-view capture, and Unity console error check.

## 2026-05-29 BattleScreen Pass

- Target checked: `BattleScreen` in Play mode at 1080x1920 portrait.
- Visual issue found: first combat tutorial text initially showed localization keys until resources were force-refreshed in Unity.
- Runtime issue found: enemy intent badges tried to add `Image` and `TextMeshProUGUI` to the same GameObject, causing a warning and `NullReferenceException`.
- Visual issue found: starting skill cards displayed as plain gray blocks when `SkillData.Icon` was not assigned.
- Fix applied: badge background and badge text are now separate child objects, and iconless skill cards render category-colored fallback labels from the skill name.
- Verification: `dotnet build Match3.UI.csproj --no-restore`, Unity script validation, Play mode 1080x1920 game-view capture, and Unity console error check.

## Remaining Before Checklist Closure

- Repeat `MapScreen` at 1080x1920, 720x1600, and a narrow 9:19.5 Android profile.
- Verify `BattleScreen` through the real map-to-combat transition, not only direct scene play.
- Verify reward UI and game-over UI in portrait. `GameOverUI` was hardened so its generated canvas is scene-scoped and the restart button has a fallback path when direct BattleScreen play has no `GameFlowController`.
- Confirm safe-area behavior on a notched Android device or emulator profile.
- Only mark `portrait layout QA` complete after map, battle, reward, and game-over flows pass without overlap, clipped labels, or console errors.
