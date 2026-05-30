프로젝트 전체 아키텍처를 감사하는 워크플로. Phase 전환 전 또는 대규모 리팩터링 전에 실행.

## 실행 절차

arch-guardian에게 다음 항목 전체 감사 요청:

### 1. 레이어 위반 스캔
- Board/Combat 간 직접 참조
- UI의 게임 상태 직접 소유
- Data 레이어의 MonoBehaviour

### 2. 금지 패턴 스캔
- `Find()`, `FindObjectOfType()` 런타임 호출
- `Update()`에서 LINQ·string concat·`new`
- Instantiate without ObjectPool (Gem·파티클·데미지텍스트)

### 3. 데이터 규칙 스캔
- 수치 하드코딩 (SO 없이)
- UI 문자열 리터럴 (LocalizationManager 미사용)

### 4. 설계 안티패턴 스캔
- God Object (public 메서드 10+ or 필드 15+)
- 상속 3단계 이상
- static 남용

### 5. EventBus 감사 (eventbus-agent)
- 구독 후 해제 안 한 이벤트
- 직접 참조로 통신하는 모듈 쌍

## 결과 처리
- 위반 목록화 → 우선순위 분류 (Critical / Warning)
- Critical은 즉시 수정, Warning은 다음 Phase 전 정리
