# 개발 규칙

## 금지 사항

**참조**
- `Find()`, `FindObjectOfType()` 런타임 호출 금지
- Board/Combat에서 UI 직접 참조 금지

**성능**
- `Update()`에서 LINQ·string concat·`new` 할당 금지
- Gem·파티클·데미지텍스트 반드시 ObjectPool

**데이터**
- 수치 하드코딩 금지 → SO
- UI 문자열 리터럴 금지 → `LocalizationManager.Get(key)`
- 원격 fetch 실패 시 예외 금지 → 폴백 처리

**광고**
- 전투 씬 중 배너 활성화 금지
- 보상형 광고 강제 노출 금지

## 설계 안티패턴

- **God Object**: public 메서드 10개·필드 15개 초과 시 분리
- **Manager 남용**: 씬·화면 단위로 분리 (`BattleUIController` 등)
- **상속 3단계 이상**: 컴포넌트 방식으로 대체
- **static 남용**: 전역 유틸리티에만 (`EventBus`, `ObjectPool`)

## 커밋·브랜치

- 한 커밋 = 한 가지 이유
- `feature/*` 브랜치 3일 이상 develop과 멀어지면 rebase
- develop은 항상 컴파일·실행 가능 상태
- develop → main: Phase 완료 + 플레이테스트 통과 후만

## 검증 원칙

복잡도 높은 작업(교착 감지, 상태머신, 저장 직렬화, EventBus 구독 흐름 등)은 구현 후 반례 검토 1회 수행.
단순 보일러플레이트·SO 스키마·이벤트 구조체는 생략.
