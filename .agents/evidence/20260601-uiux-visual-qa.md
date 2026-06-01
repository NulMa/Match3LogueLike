# UI/UX Visual QA Evidence

Generated: 2026-06-01 19:05 +09:00

Scope:
- Actual Unity Editor/Simulator desktop captures after bringing the Unity window to the foreground.
- Supplemental Unity MCP state checks for active scene, hierarchy, console, and selected UI object state.
- Focus: intuitiveness, readability, and convenience. This is not a functional smoke-test pass.

Captures inspected:
- `Assets/Screenshots/desktop-current-20260601-185117.png`
- `Assets/Screenshots/ux-map-content-20260601-185117.png`
- `Assets/Screenshots/desktop-current-20260601-185735.png`
- `Assets/Screenshots/ux-shop-map-visible-20260601-185735.png`
- `Assets/Screenshots/desktop-current-20260601-190229.png`

Findings:

1. Severity: High / Surface: BattleScreen
   Evidence: `desktop-current-20260601-190229.png`; MCP hierarchy reported `BattleScreen` roots including `BoardController`, `Canvas - BattleUI`, `CombatManager`, and `GameOverUI`, but the Simulator view rendered as an almost entirely black screen.
   UX impact: A real player cannot read combat state, understand available actions, or recover from defeat if the battle surface does not visibly render.
   Suggested owner: Scene/UI verify owner first, then Board/UI depending on whether camera/layer/canvas or generated board positioning is the cause.

2. Severity: High / Surface: Reward and GameOver overlays
   Evidence: MCP reported `Panel - ModifierReward` active with visible text objects and buttons (`Reward: Choose a skill`, `[Unlock] Weaken`, `[Unlock] Poison`, `[Unlock] Heal`), but the foreground Simulator did not show a readable reward overlay after victory event injection. Defeat event injection also left the Simulator visually black.
   UX impact: Functional tests can pass while the player still sees no usable reward or defeat UI.
   Suggested owner: UI/Verify. Check overlay canvas sorting, screen-space scale, alpha, and whether BattleScreen black render state is hiding overlays.

3. Severity: Medium / Surface: MapScreen
   Evidence: `ux-map-content-20260601-185117.png`.
   Observation: Map nodes are raw colored squares connected by thin gray lines. There is no visible legend, icon, label, selected/available affordance, or node-type meaning. HP text is small red text on a dark top bar.
   UX impact: The map is technically navigable but not self-explanatory. A new player cannot infer combat/shop/rest/event/boss meaning from color alone.
   Suggested owner: UI/Board polish or Scene owner if serialized visuals are required.

4. Severity: Medium / Surface: Shop overlay
   Evidence: `ux-shop-map-visible-20260601-185735.png`.
   Observation: Shop title is visible, but item names/prices and gold text have low contrast against a dark translucent panel. Item buttons read as flat dark rows with weak hierarchy. The exit button is large but visually disconnected from the item list.
   UX impact: Purchase choices are hard to scan and the primary workflow is not comfortable on portrait.
   Suggested owner: UI lane. This can likely be improved in generated UI code without scene/prefab ownership.

5. Severity: Low / Surface: Test environment
   Evidence: Unity console contains an MCP package error: `Client handler error: Cannot access a disposed object.`
   Observation: This appears to be MCP tooling noise, not game code. It should not block UX findings, but it pollutes visual QA console checks.
   Suggested owner: Verify/tooling.

What is already covered by automation:
- Map -> Battle -> Reward -> Map functional run-loop smoke passed.
- Reward/GameOver/Shop button raycast and overlay lifecycle tests passed.

Residual risk:
- Automated tests currently prove that UI objects and events exist, but they do not prove that the surfaces are readable or visible in the actual Simulator.
- Manual portrait QA cannot be closed until BattleScreen, Reward, and GameOver are visibly captured through the real flow.
