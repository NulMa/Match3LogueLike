# Agent Handoff: tests / phase2-run-loop-smoke

Lane: tests
Branch/worktree: agent/phase2-run-loop-smoke / C:/Unity/Match3LogueLike
Files changed:
- `Assets/Tests/PlayMode/RunLoopSceneSmokeTests.cs`
- `Assets/Tests/PlayMode/RunLoopSceneSmokeTests.cs.meta`
- `.agents/scripts/run-feature-smoke-tests.ps1`
- `documents/dev/smoke-tests.md`
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`
- `.agents/tasks/tests-phase2-run-loop-smoke.json`
- `.agents/evidence/20260601-180829-unity-playmode.md`
- `.agents/evidence/20260601-180857-unity-playmode.md`
- `.agents/evidence/20260601-183405-unity-playmode.md`
- `.agents/evidence/20260601-183644-unity-playmode.md`

Behavior changed:
- Added a scene-level PlayMode smoke test covering MapScreen node selection into BattleScreen, victory reward completion, return to MapScreen, visited node state, HP carryover, next-node availability, and save creation.
- Recorded batchmode PlayMode evidence for the broader run-adjacent smoke subset after MCP PlayMode runner state became stale.

Verification:
- [x] `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- [x] path guard: `powershell -ExecutionPolicy Bypass -File .agents/scripts/test-agent-paths.ps1 -Task tests-phase2-run-loop-smoke`
- [x] architecture scan: `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [x] batchmode PlayMode: `Match3.Tests.GameOverButtonActionSmokeTests` passed
- [x] batchmode PlayMode: `Match3.Tests.ShopFlowSmokeTests,Match3.Tests.NodeOverlaySmokeTests,Match3.Tests.RewardOverlayTests,Match3.Tests.GeneratedBattleUiSmokeTests,Match3.Tests.GameOverButtonActionSmokeTests` passed
- [x] batchmode PlayMode: `Match3.Tests.RunLoopSceneSmokeTests` 1/1 passed
- [x] smoke suite wrapper: `powershell -ExecutionPolicy Bypass -File .agents/scripts/run-feature-smoke-tests.ps1 -Suites run-loop-scene`

Known risks:
- This is automated flow coverage, not a human visual QA pass. It verifies scene transition and state continuity, but not portrait composition, readability, or run pacing.
- Open-Editor MCP PlayMode was left out of the final proof because the earlier MCP test job became stale inside Unity Test Framework. Batchmode succeeded and produced repeatable evidence.

Required follow-up:
- Manual Act 1 run-length, shop economy, swap-count feel, and reward choice quality still need real playtest notes.
