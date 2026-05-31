# Audio and Haptics Reference

## Current Source

- Current SFX and BGM are procedural placeholder clips generated at runtime with `AudioClip.Create`.
- They are not downloaded from the web and are not sourced from external asset packs.
- `Resources.Load<AudioClip>()` is checked first. If a clip with the expected logical ID exists, that imported asset overrides the generated placeholder.
- Haptics are event-driven and only call `Handheld.Vibrate()` on Android player builds when `GameplaySettings.HapticsEnabled` is true.

## Runtime Owners

- `CombatSfxFeedback` listens through `EventBus` for match, cascade, special gem, skill, damage, heal, and reward events.
- `RunBgmController` switches loop placeholders by map, combat, elite, boss, quiet, and act context.
- Both controllers are runtime bootstrap components. They should remain asset-replaceable until final audio is imported.

## Replacement Contract

Drop final audio clips into these `Resources` paths to override placeholders without code changes.
Keep imported clip names equal to the file names below so `Resources.Load<AudioClip>()` resolves them consistently.
Addressables can later replace this lookup layer while preserving the same logical IDs.

### SFX

- `Assets/Resources/Audio/Sfx/SFX_Match.*`
- `Assets/Resources/Audio/Sfx/SFX_Cascade.*`
- `Assets/Resources/Audio/Sfx/SFX_Special.*`
- `Assets/Resources/Audio/Sfx/SFX_Skill.*`
- `Assets/Resources/Audio/Sfx/SFX_EnemyHit.*`
- `Assets/Resources/Audio/Sfx/SFX_PlayerHit.*`
- `Assets/Resources/Audio/Sfx/SFX_Heal.*`
- `Assets/Resources/Audio/Sfx/SFX_Reward.*`

### BGM

- `Assets/Resources/Audio/Bgm/BGM_Map_Act1.*`
- `Assets/Resources/Audio/Bgm/BGM_Map_Act2.*`
- `Assets/Resources/Audio/Bgm/BGM_Map_Act3.*`
- `Assets/Resources/Audio/Bgm/BGM_Battle_Act1.*`
- `Assets/Resources/Audio/Bgm/BGM_Battle_Act2.*`
- `Assets/Resources/Audio/Bgm/BGM_Battle_Act3.*`
- `Assets/Resources/Audio/Bgm/BGM_Elite.*`
- `Assets/Resources/Audio/Bgm/BGM_Boss.*`
- `Assets/Resources/Audio/Bgm/BGM_Quiet.*`

## Mix Direction

- Match and cascade sounds should be short and readable, with pitch or brightness rising on longer chains.
- Special gem, skill, damage, heal, and reward cues should stay distinct from each other.
- Map and combat music should communicate run context without masking UI feedback.
- Final clips should be normalized consistently before import; do not compensate for wildly different source loudness in gameplay code unless needed for a specific mix decision.

## References

- Candy Crush sound reference: https://candycrush.fandom.com/wiki/Sound
- Candy Crush audio feedback analysis: https://www.gamedeveloper.com/audio/why-candy-crush-saga-is-so-engaging---an-audio-breakdown
- Android haptics guide: https://developer.android.com/develop/ui/views/haptics
