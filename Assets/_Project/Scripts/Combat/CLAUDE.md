# Match3.Combat

**역할**: 턴제 전투 상태머신. 플레이어·적 엔티티, 스킬, 상태이상 관리.

## 상태머신 흐름
```
PlayerInput   ← EndTurn 버튼 대기, 스왑/스킬 사용 가능
  → (EndTurnPressed) PoisonTick
  → (즉시)           EnemyTurn    ← 적은 매 턴 반드시 행동
  → (행동 완료)      CombatResult
  → (계속)           PlayerInput
```

## 턴 전환 규칙
- `CombatManager.OnEndTurnPressed()` — UI 버튼에서 직접 호출
- 스왑 횟수 소진 후에도 버튼을 눌러야 턴 종료 (강제 종료 없음)
- 적은 카운트다운 없이 매 턴 시퀀스 순서대로 행동

## 자원 시스템
- `GemMatchedEvent` 수신 → `PlayerEntity.AddResource()` 누적
- 턴 종료 시 `FlushResources()` → 미사용 자원 전투 전체 누적 후 리셋
- 전투 승리 시 누적 미사용 자원 합계 일부를 골드 변환 (Phase 1 구현)

## Phase 0 임시 코드
`OnGemMatched`에서 매치 → 직접 데미지 계산 중.
스킬 시스템 구현(Phase 1) 후 제거 예정. 코드에 주석 표시됨.

## 핵심 규칙
- Board를 직접 참조 금지 — EventBus로만 수신
- 스킬은 스왑과 독립 액션 (스왑 횟수 소비 없음)
- 적은 항상 1마리 (한 손 플레이 기준)

## 방어막
```
플레이어 턴 시작 시 소멸 (기본)
초과 피해 = 방어막 초과분만 HP 차감
```
