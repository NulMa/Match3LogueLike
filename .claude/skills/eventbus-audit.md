EventBus 이벤트 구독 전체를 감사하는 워크플로. 구독 누락·중복·미해제를 감지한다.

## 실행 절차

eventbus-agent에게 다음 항목 전체 감사 요청:

### 1. 구독 미해제 검사
- Subscribe 했지만 OnDestroy/OnDisable에서 Unsubscribe 없는 곳
- 메모리 누수 가능성

### 2. 중복 구독 검사
- 같은 이벤트를 여러 곳에서 구독하는 경우
- 의도적 중복인지 확인

### 3. 직접 참조 우회 검사
- EventBus 없이 모듈 간 직접 참조로 통신하는 쌍
- 특히 Board↔Combat, GameLogic→UI 경계

### 4. 이벤트 발행 vs 구독자 매핑
- 발행되지만 구독자 없는 이벤트 (dead event)
- 구독하지만 발행되지 않는 이벤트

## 출력 형식
```
🔴 Critical:
- [파일:라인] Subscribe 후 Unsubscribe 없음

🟡 Warning:
- [이벤트명] 구독자 없음 (dead event)
- [파일A] → [파일B] 직접 참조 감지
```
