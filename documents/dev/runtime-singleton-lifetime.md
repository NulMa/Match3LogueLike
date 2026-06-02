# Runtime Singleton Lifetime Policy

Runtime singletons are allowed only for scene-independent services that must survive scene transitions, such as flow coordination, global overlays, audio feedback, or first-run tutorial projection.

## Required Pattern

- Keep one static owner reference per singleton type.
- In `Awake`, destroy duplicates before doing any setup work.
- Call `DontDestroyOnLoad` only after the instance has won ownership.
- Subscribe to `EventBus` in `OnEnable` and unsubscribe in `OnDisable`.
- In `OnDestroy`, clear the static owner only when the destroyed object is the owner.
- Do not store authoritative gameplay state in UI singletons.
- Do not create runtime singleton objects from scene search APIs.

## Bootstrap Policy

`RuntimeInitializeOnLoadMethod` bootstraps may create a singleton when the service must exist without scene ownership. The bootstrap method must:

- Return immediately when the static owner already exists.
- Create a named root object for the component.
- Let `Awake` perform duplicate defense and `DontDestroyOnLoad`.
- Avoid scene, prefab, or asset dependencies that cannot be configured in code.

## Verification

Each runtime singleton should have PlayMode coverage for:

- duplicate component creation keeps the first owner and destroys the duplicate;
- destroying the owner clears the static owner reference;
- enable/disable does not leak `EventBus` subscriptions;
- scene transition or teardown does not leave stale overlay/input blockers.

Current priority targets:

- `GameManager`
- `GameFlowController`
- `CombatSfxFeedback`
- `RunBgmController`
- `FirstCombatGuideUI`
- `NodeOverlayManager` generated overlay lifetime
