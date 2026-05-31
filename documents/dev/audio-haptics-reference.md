# Audio and Haptics Reference

## 적용 기준

- 매치3는 조작 성공 여부를 즉시 들려줘야 한다. Candy Crush류 게임은 매치, 캐스케이드, 특수 조합, UI 이동마다 짧은 피드백음을 붙여 플레이어가 결과를 해석하기 전에 감각적으로 먼저 알게 한다.
- 캐스케이드는 같은 사운드를 반복 재생하기보다 체인 단계에 따라 피치가 조금씩 올라가야 한다. 반복 보상감은 유지하되, 긴 체인에서 소리가 뭉치지 않도록 짧은 쿨다운을 둔다.
- 스킬/피격/회복/보상 선택은 서로 다른 음색이어야 한다. 전투 판단에 필요한 정보이므로 같은 클릭음으로 묶지 않는다.
- Android 진동은 기본값을 강하지 않게 두고, 설정 옵션을 둔 뒤 적용한다. Android 공식 문서는 기기 지원 여부와 접근성 원칙 확인을 전제로 짧고 명확한 피드백을 권장한다.

## 이번 구현 범위

- 외부 오디오 에셋 없이 `AudioClip.Create`로 짧은 절차적 SFX를 만든다.
- `EventBus` 기반으로 매치, 캐스케이드, 특수 보석 발동, 스킬 사용, 피격/타격, 회복, 보상 선택에 연결한다.
- 실제 음원 교체 전까지는 런타임 싱글턴 컨트롤러에서 볼륨/피치만 조정한다.
- BGM은 맵 탐색과 전투를 구분하고, Act가 바뀌면 근음/템포/밀도를 조금씩 바꾼다. Slay the Spire처럼 런 구조가 Act 단위로 명확한 게임은 공간 전환을 음악으로도 알려주는 편이 현재 위치를 파악하기 쉽다.
- Unity `AudioSource.loop` 기반 루프와 짧은 크로스페이드를 기본으로 둔다. 실제 음원이 들어오면 절차적 루프를 에셋 클립으로 교체한다.

## 참고

- Candy Crush sound reference: https://candycrush.fandom.com/wiki/Sound
- Candy Crush audio feedback analysis: https://www.gamedeveloper.com/audio/why-candy-crush-saga-is-so-engaging---an-audio-breakdown
- Android haptics guide: https://developer.android.com/develop/ui/views/haptics

## Replacement contract

Current SFX/BGM are procedural placeholder clips generated at runtime. They are not sourced from external asset packs.

Drop final audio clips into these Resources paths to override the placeholders without code changes:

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

Keep imported clip names equal to the file names above so `Resources.Load<AudioClip>()` resolves them consistently. Addressables can later replace this lookup layer while preserving the same logical IDs.
