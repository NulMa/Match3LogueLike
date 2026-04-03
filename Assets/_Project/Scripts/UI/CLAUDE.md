# Match3.UI

**역할**: 모든 화면 UI 컨트롤러. 게임 로직을 직접 호출하지 않고 이벤트 수신으로만 갱신.

## 폴더 구조
```
Battle/   — BattleUIController, EnemyHUDUI, PlayerHUDUI, SkillBarUI, SkillDeckUI
Map/      — MapScreenUI, NodeButtonUI
Menu/     — MainMenuUI
Common/   — PopupManager, ToastUI, DamageNumberUI
```

## 핵심 규칙
- **UI → 게임로직**: public 메서드 직접 호출 가능
- **게임로직 → UI**: 절대 직접 호출 금지 — EventBus 이벤트로만 알림
- 문자열 리터럴 직접 작성 금지 → `LocalizationManager.Get("key")` 경유
- `DamageNumberUI`는 반드시 ObjectPool 사용

## 스킬 게이지 UI
- 중앙 전환 영역 (하단 보드 바로 위)
- 퀵슬롯 3~4개 상시 표시
- 전체 덱 팝업 버튼 별도 배치
- 게이지 바 0~100, Cost 미달 버튼은 비활성화 표시

## 전투 씬 진입 시
배너 광고 즉시 Hide. `NodeEnteredEvent` 구독해서 처리.
