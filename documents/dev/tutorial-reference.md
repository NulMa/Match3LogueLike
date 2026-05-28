# First Combat Tutorial Reference

## Applied Direction

- Teach the first battle through live play, not a front-loaded rules page. The guide advances only after the player matches gems, uses a skill, ends a turn, and sees the reward flow.
- Keep each prompt short and tied to the current objective. The first pass covers only the core loop: match gems, spend resources on lit skill cards, read enemy intent, end turn, then choose rewards.
- Avoid blocking input. The overlay uses a non-raycast canvas so players can keep interacting with the board and combat UI while reading.
- Show intent as part of the first-turn habit. Slay the Spire-style enemy intent works because it tells the player what will happen next before they commit their turn.
- Do not introduce advanced systems here. Relics, shops, events, rare modifiers, and long-term build planning should appear later at their actual decision points.

## Implementation Scope

- `FirstCombatGuideUI` is a runtime-created overlay for Act 1 combat.
- Completion is saved in `PlayerPrefs` under `tutorial.first_combat.completed`.
- Losing the first combat hides the guide without marking completion, so the next attempt can teach the loop again.
- Current copy lives in `Assets/Resources/localization/en.json` under `tutorial.first.*`.

## References

- Apple App Store game onboarding guidance: https://developer.apple.com/app-store/onboarding-for-games/
- Apple Human Interface Guidelines onboarding entry point: https://developer.apple.com/design/human-interface-guidelines/onboarding
- GameAnalytics match-3 pacing and reward guidance: https://www.gameanalytics.com/blog/match-3-games-metrics-guide
- Slay the Spire enemy intent reference: https://slay-the-spire.fandom.com/wiki/Intent
