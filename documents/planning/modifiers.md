# 모디파이어 기획 문서

스킬에 부착되는 패시브 강화. 유물보다 효과가 훨씬 약하며 중복 부착 시 스택됨.  
같은 보상 화면에서 중복 등장 없음. 다른 전투에서 동일 모디파이어 재획득 가능.  
**모든 모디파이어는 효과와 함께 코스트 증가를 수반한다.**

드롭 가중치: Common 90 / Rare 10 (+ 보유 태그 동일 시 소폭 증가)

목표: 카테고리별 7~10종 / 공통 5종

---

## Attack (Strike 전용)

| # | 이름 | 효과 | 코스트 증가 | 등급 | 새 필드 |
|---|------|------|-----------|------|--------|
| 1 | DamageFlat +2 | 데미지 +2 | +1 | Common | X |
| 2 | DamageMultiplier ×1.2 | 데미지 ×1.2 | +3 | Rare | X |
| 3 | HitsFlat +1 | 타수 +1 | +4 | Rare | X |
| 4 | PoisonOnHit +1 | 타격마다 독 1스택 | +2 | Common | X |
| 5 | Lifesteal +2 | 타격당 HP 회복 +2 | +3 | Rare | O |
| 6 | WeaknessStrike | 약화 중인 적에게 약화 지속 턴만큼 추가 데미지 | +2 | Rare | O |
| 7 | ResourceOnHit +2 | 타격마다 빨강 자원 +2 | +1 | Common | O |
| 8 | Execute ×1.5 | 적 HP 25% 이하 시 데미지 ×1.5 | +3 | Rare | O |
| 9 | Bleed 5% | 타격 시 적 현재 체력 5% 즉발 (수익체감, 최소=스택 수) | +4 | Rare | O |

---

## Defense (Guard 전용)

| # | 이름 | 효과 | 코스트 증가 | 등급 | 새 필드 |
|---|------|------|-----------|------|--------|
| 1 | ShieldFlat +4 | 방어막 +4 | +1 | Common | X |
| 2 | ShieldMultiplier ×1.2 | 방어막 ×1.2 | +3 | Rare | X |
| 3 | Thorns +3 | 방어막 중 피격 시 반사 3 | +2 | Common | O |
| 4 | HealOnShield +2 | 방어막 부여 시 HP +2 | +1 | Common | O |
| 5 | CounterAttack +4 | 방어막 흡수 시 반격 4 | +3 | Rare | O |
| 6 | ShieldPersist | 턴 종료 시 방어막 절반 유지 | +4 | Rare | O |
| 7 | ResourceOnShield +2 | 방어막 부여 시 파랑 자원 +2 | +1 | Common | O |

---

## Heal (Heal 전용)

| # | 이름 | 효과 | 코스트 증가 | 등급 | 새 필드 |
|---|------|------|-----------|------|--------|
| 1 | HealFlat +1 | 회복량 +1 | +1 | Common | X |
| 2 | HealShield +3 | 힐 시 방어막 +3 | +2 | Rare | O |
| 3 | HealMultiplier ×1.3 | 회복량 ×1.3 | +3 | Rare | O |
| 4 | PoisonCleanse | 힐 시 독 1스택 제거 | +1 | Common | O |
| 5 | ResourceOnHeal +2 | 힐 시 초록 자원 +2 | +1 | Common | O |
| 6 | HealAttack +3 | 힐 시 적에게도 3 데미지 | +2 | Common | O |
| 7 | DoubleHeal 10% | 10% 확률 회복량 2배 | +3 | Rare | O |

---

## Debuff (Poison·Weaken 전용)

| # | 이름 | 효과 | 코스트 증가 | 등급 | 새 필드 |
|---|------|------|-----------|------|--------|
| 1 | PoisonStack +1 | 독 스택 +1 | +1 | Common | X |
| 2 | WeaknessDuration +1 | 약화 지속 +1턴 | +1 | Common | X |
| 3 | PoisonOnWeaken +1 | 약화 사용 시 독 1스택 | +1 | Common | X |
| 4 | WeaknessPercent +5 | 약화 효과 +5% | +2 | Rare | X |
| 5 | VenomStrike +3 | 독 중인 적에게 추가 데미지 +3 | +2 | Common | O |
| 6 | CurseAmplify +20% | 디버프 중인 적에게 스킬 데미지 +20% | +3 | Rare | O |

---

## Buff (Empower 전용)

| # | 이름 | 효과 | 코스트 증가 | 등급 | 새 필드 |
|---|------|------|-----------|------|--------|
| 1 | AttackBonusFlat +1 | 공격보너스 +1 | +2 | Common | X |
| 2 | BuffDuration +1 | 버프 지속 +1턴 | +2 | Common | X |
| 3 | ResourceOnUse +2 | 스킬 사용 시 노랑 자원 +2 | +1 | Rare | O |
| 4 | ShieldOnBuff +4 | 버프 사용 시 방어막 +4 | +1 | Common | O |
| 5 | HealOnBuff +2 | 버프 사용 시 HP +2 | +1 | Common | O |
| 6 | AttackBonusMult ×1.3 | 공격보너스 ×1.3 | +3 | Rare | O |
| 7 | SwapOnBuff +1 | 버프 사용 시 스왑 +1 | +3 | Rare | O |

---

## 공통 (전 스킬)

| # | 이름 | 효과 | 코스트 증가 | 등급 | 새 필드 |
|---|------|------|-----------|------|--------|
| 1 | CostFlat -1 | 코스트 -1 | 0 | Common | X |
| 2 | GoldOnUse +3 | 스킬 사용 시 골드 +3 | 0 | Common | O |
| 3 | ResourceReturn +5 | 사용 후 해당 색 자원 +5 반환 | 0 | Rare | O |
| 4 | ComboBonus +20% | 연쇄 중 사용 시 효과 +20% | +1 | Rare | O |
| 5 | SwapOnUse +1 | 스킬 사용 시 스왑 +1 | +1 | Rare | O |

---

## 출혈 메커니즘

기존 BleedStack/BleedDamage 틱 방식 → **타격 시 즉발 데미지**로 변경.  
Bleed 모디파이어로만 부여 가능 (기본 스킬엔 출혈 없음).

**데미지 계산:**
- raw값 누적: 스택당 +5
- 실효%: `raw / (raw + 100) × 100` (수익 체감, 상한 50% 수렴)
- 실제 데미지: `max(스택 수, 적 현재 체력 × 실효%)`

**UI 표시:**
- 모디파이어 카드: `"Bleed 5"` (raw값, % 표기 없음)
- 스킬 정보 팝업: 실효 % 계산값 표시

---

## 구현 방식

`SkillModifierData` 베이스 클래스에 `CostIncrease` 필드 추가.  
`SkillInstance.Compute()` 에서 모든 모디파이어의 `CostIncrease` 자동 합산 → `CostFlatDelta`에 반영.  
개별 mod 클래스 수정 불필요.

---

## 구현 우선순위

### Phase 1 — 기존 필드 활용 (즉시 가능)
CostFlat / DamageFlat / DamageMultiplier / HitsFlat / ShieldFlat / ShieldMultiplier /
PoisonStack / WeaknessDuration / PoisonOnWeaken / WeaknessPercent / AttackBonusFlat / BuffDuration

### Phase 2 — 새 필드 추가 필요
나머지 전체

---

## 카테고리별 적용 스킬

| 카테고리 | 스킬 | 코스트 색 |
|---------|------|---------|
| Attack | Strike | 빨강 |
| Defense | Guard | 파랑 |
| Heal | Heal | 초록 |
| Debuff | Poison, Weaken | 보라 |
| Buff | Empower | 노랑 |
| 공통 | 전체 | — |
