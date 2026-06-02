# Agent Handoff: data-ui-tests / phase2-event-node-localization-key-fallback

Lane: data-ui-tests
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/_Project/Scripts/Data/EventData.cs`
- `Assets/_Project/Scripts/UI/Map/NodeOverlayManager.cs`
- `Assets/Tests/PlayMode/NodeOverlaySmokeTests.cs`
- `.agents/tasks/phase2-event-node-localization-key-fallback.json`
- `.agents/evidence/20260602-174458-unity-mcp-stdio.md`
- `.agents/handoffs/20260602-phase2-event-node-localization-key-fallback.md`
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`

Behavior changed:
- Added optional `EventData.TitleKey` and `EventData.DescriptionKey`.
- Added optional `EventData.EventChoice.LabelKey`.
- `NodeOverlayManager.BuildEvent` now resolves localization keys first for event title, description, and choice labels.
- Existing literal `Title`, `Description`, and `Label` fields remain fallback values for current assets and missing keys.
- Added PlayMode coverage using existing `node.event.*` localization keys without editing localization JSON.

Verification:
- [x] `dotnet build Match3.Data.csproj --no-restore`
- [x] `dotnet build Match3.UI.csproj --no-restore`
- [x] `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- [x] `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [x] Targeted rg scan found no direct `data.Title`, `data.Description`, or `choice.Label` UI projection in `NodeOverlayManager`.
- [ ] Unity MCP PlayMode `NodeOverlaySmokeTests`: not completed because MCP stdio initialization timed out (`.agents/evidence/20260602-174458-unity-mcp-stdio.md`).

Known risks:
- Existing EventData assets still contain literal text until a data owner migrates assets to localization keys.
- No localization JSON keys were added in this lane; tests reuse existing `node.event.*` keys.
