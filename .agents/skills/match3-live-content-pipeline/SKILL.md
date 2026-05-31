---
name: match3-live-content-pipeline
description: Plan or review Match3LogueLike Addressables, remote JSON, Firebase Storage/CDN, Remote Config, SO override, localization table, no-build patch, rollback, cache, or live-content deployment work.
---

# Match3 Live Content Pipeline

Use this before remote content, balance hotfix, localization table, Addressables group, or no-build patch work.

## Inputs To Read

- `documents/dev/architecture.md`
- `documents/dev/dev-plan.md`
- `documents/dev/dev-structure.md`
- Any existing Addressables, Firebase, remote data, localization, or SO override code.

## Required Architecture

Project boot order:

```text
Firebase -> Remote Config -> Addressables -> SOOverride -> Localization -> MainMenu
```

Data priority:

```text
remote JSON > local cache > SO default
```

## Review Checklist

- Grouping: Local, Content-Remote, Balance-Remote, Localization-Remote.
- Versioning: schema version, content version, minimum app version.
- Fallback: remote failure must not crash; use cache or SO defaults.
- Rollback: previous remote payload can be restored.
- Validation: JSON schema checked before applying.
- Ownership: serialized assets and Addressables settings are single-owner.
- Tests: parser and override application are deterministic.
- Release risk: no overlapping experiments against the same variable.

## Output Shape

```text
Pipeline Verdict:
Proposed Flow:
Assets/Settings Touched:
Runtime Fallback:
Validation Plan:
Rollback Plan:
Single-owner Requirements:
Open Questions:
```

## Defaults

- Do not edit `ProjectSettings`, packages, scenes, prefabs, or SO assets without explicit ownership.
- Prefer code schema and validation first; asset group setup can be a scene/data-owner follow-up.
- Keep remote balance changes to one variable per experiment when measuring impact.

## References

- Unity Addressables planning and best practices, https://unity.com/blog/engine-platform/addressables-planning-and-best-practices
- Unity Addressables remote content distribution, https://docs.unity.cn/Packages/com.unity.addressables%401.19/manual/RemoteContentDistribution.html
- Unity Game Overrides A/B testing best practices, https://docs.unity.com/en-us/game-overrides/ab-testing
