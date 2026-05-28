# Portrait Layout QA

## 2026-05-29 Pass

- Target checked: `MapScreen` in Play mode at 720x1280 portrait.
- Visual issue found: the New Run button used Korean hardcoded text while the active TMP font did not include Korean glyphs, producing square tofu characters.
- Runtime issue found: the map ScrollRect viewport used stencil `Mask` with `Sprites-Default` style materials under it, causing `Material Sprites-Default doesn't have _Stencil property` console errors.
- Fix applied: New Run label now uses `map.new_run` localization, and the map viewport uses `RectMask2D` with stencil-safe/default UI materials.
- Verification: `dotnet build Match3.UI.csproj --no-restore`, Unity script validation, Play mode 720x1280 game-view capture, and Unity console error check.

## Remaining Before Checklist Closure

- Repeat `MapScreen` at 1080x1920, 720x1600, and a narrow 9:19.5 Android profile.
- Verify `BattleScreen` with first combat tutorial, enemy HUD, skill bar, reward UI, and game-over UI.
- Confirm safe-area behavior on a notched Android device or emulator profile.
- Only mark `세로 화면 주요 해상도 레이아웃 검수` complete after both map and battle flows pass without overlap, clipped labels, or console errors.
