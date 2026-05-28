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

## 참고

- Candy Crush sound reference: https://candycrush.fandom.com/wiki/Sound
- Candy Crush audio feedback analysis: https://www.gamedeveloper.com/audio/why-candy-crush-saga-is-so-engaging---an-audio-breakdown
- Android haptics guide: https://developer.android.com/develop/ui/views/haptics
