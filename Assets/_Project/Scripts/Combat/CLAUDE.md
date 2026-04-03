# Match3.Combat

**역할**: 턴제 전투 상태머신. 플레이어·적 엔티티, 스킬, 상태이상 관리.

## 상태머신 흐름
```
PlayerInputState
  → (스왑 완료) MatchResolveState
  → (연쇄 종료) PoisonTickState     ← 독 틱: 플레이어 턴 후 / 적 턴 전
  → (독 틱 완료) EnemyTurnState
  → (행동 완료) CombatResultState
  → (계속)      PlayerInputState
```
상태 전환은 반드시 `CombatStateMachine`을 통해서만.

## 핵심 규칙
- Board를 직접 참조 금지 — `GemMatchedEvent` 구독으로 수신
- 스킬은 스왑과 독립 액션 (스왑 횟수 소비 없음)
- 적은 항상 1마리 (한 손 플레이 기준)

## 방어막 동작
```
턴 종료 시 소멸 (기본)
초과 피해 = 방어막 초과분만 HP 차감
유물로 일정 % 이월 가능
```

## 스킬 게이지
공유 게이지 (0~100). 노랑 보석 매치로 충전.
스킬마다 Cost 다름 — 게이지 ≥ Cost 시 버튼 활성화.

## 적 행동 표시
카운트다운 숫자 + 다음 행동 아이콘 + 수치 동시 표시.
스왑 1회마다 카운트다운 1 감소.
