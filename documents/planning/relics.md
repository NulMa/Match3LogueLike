# 유물 기획 문서

현재: Common 5 / Rare 4 / Cursed 2 = 11개
목표: Common 16 / Rare 11 / Cursed 6 = 33개

---

## Common (16종)

| # | 이름 | 효과 | EffectType |
|---|------|------|------------|
| 1 | Bone Amulet *(기존)* | 최대 HP +10 | MaxHpUp |
| 2 | Copper Coin *(기존)* | 전투 후 골드 +15% | GoldPercentBonus |
| 3 | 치유의 씨앗 | 힐 스킬 회복량 +1 | ★HealSkillBonus (신규) |
| 4 | 철제 방패 | 전투 시작 방어막 +8 | StartShield |
| 5 | 리듬 팔찌 | 2턴마다 스왑 +1 보너스 | ★BonusSwapInterval (신규) |
| 6 | 모험가의 물약 | 전투 시작 시 HP +4 고정 회복 | ★HealAtCombatStart (신규, flat) |
| 7 | 강철 원판 | 전투 시작 방어막 +12 | StartShield |
| 8 | 여행자의 지갑 | 턴 종료 시 소멸 보석 1개당 골드 +1 | ★GoldPerUnusedGem (신규) |
| 9 | 상인의 배지 | 상점 가격 12.5% 할인 | ★ShopDiscount (신규) |
| 10 | 독사의 이빨 | 독 스킬 사용 시 독 스택 +1 추가 | ★PoisonSkillBonus (신규) |
| 11 | 타격의 각인 | 스킬 타격 시 해당 턴 공격력 +1 누적 (다단히트에 유리) | ★AttackBonusPerHit (신규) |
| 12 | 전투의 북소리 | 스킬 사용 시 빨강 자원 +2 고정 획득 | ★SkillResourceBonus (신규) |
| 13 | 수호의 깃털 | 방어막 흡수량 +1 고정 보너스 | ★ShieldFlatBonus (신규) |
| 14 | 전쟁의 낙인 | 전투 시작 시 적에게 약화 1턴 적용 | ★EnterWeakenEnemy (신규) |
| 15 | 끈질긴 의지 | HP 20% 이하일 때 받는 피해 -2 | ★LowHpDmgReduction (신규) |
| 16 | 집중의 수정 | 전투 시작 시 랜덤 1색 자원 +3 | ★StartResourceBonus (신규) |

---

## Rare (11종)

| # | 이름 | 효과 | EffectType |
|---|------|------|------------|
| 1 | 무감각의 문신 | 약화(Weakness) 디버프 무시 | ★WeaknessImmunity (신규) |
| 2 | 붉은 렌즈 | 빨강 보석 스폰 가중치 +25 | GemColorWeight (Red) |
| 3 | 파란 렌즈 | 파랑 보석 스폰 가중치 +25 | GemColorWeight (Blue) |
| 4 | 초록 렌즈 | 초록 보석 스폰 가중치 +25 | GemColorWeight (Green) |
| 5 | 노란 렌즈 | 노랑 보석 스폰 가중치 +25 | GemColorWeight (Yellow) |
| 6 | 보라 렌즈 | 보라 보석 스폰 가중치 +25 | GemColorWeight (Purple) |
| 7 | 관성의 반지 | 미사용 스왑 이월 (최대 +3까지) | SwapCarryover |
| 8 | 쌍두사 | 독·출혈 틱 발동 시 스택을 2번 소모 (ex. 15스택 → 15뎀+14뎀, 잔여 13) | ★DotDoubleTick (신규) |
| 9 | 흡혈 망토 | 방어막에 막히지 않은 피해의 40% HP 회복. 사망 시 회복 없음 | ★HealOnUnblockedDmg (신규) |
| 10 | 연쇄의 서 | 연쇄 3회 이상 발생 시 해당 턴 스킬 코스트 -1 | ★ChainCostReduction (신규) |
| 11 | 연금술사의 시계 | 전투 첫 턴에만 모든 스킬 코스트 -1 | ★FirstTurnCostDown (신규) |

> 렌즈 5종: 빌드 방향 고정 핵심. 태그 `[색]`으로 드롭 시너지 연동.

---

## Cursed (6종)

| # | 이름 | 효과 | EffectType |
|---|------|------|------------|
| 1 | Blood Crystal *(기존)* | 골드 +50%, 전투 시작 HP -5 | GoldPercentBonus (복합) |
| 2 | Void Stone *(기존)* | 최대 HP -15, 독 타격 +3스택 | PoisonOnHit (복합) |
| 3 | 저주받은 검 | 스킬 공격력 +50%, 전투 시작 HP -8 | ★AttackBonus (신규, 복합) |
| 4 | 탐욕의 눈 | 골드 +80%, 스킬 코스트 전투 내내 +1 | GoldPercentBonus (복합) |
| 5 | 악마의 계약 | 스킬 사용 시 HP -2, 해당 스킬 효과 2배 | ★SkillHpCost (신규, 복합) |
| 6 | 공허의 반지 | 스킬 코스트 전부 -1 (최소 1), 최대 HP -30 | ★CostReductionAll (신규, 복합) |

---

## 구현 시 필요한 작업

### RelicEffectType 신규 추가 필요

| 이름 | 설명 |
|------|------|
| HealSkillBonus | 힐 스킬 회복량 +Value |
| BonusSwapInterval | N턴마다 스왑 +1 (Value = 간격 턴 수) |
| HealAtCombatStart | 전투 시작 시 최대HP×Value% 회복 |
| WeaknessImmunity | 약화 디버프 무효 |
| ShopDiscount | 상점 가격 ×(1 - Value/100) |
| PoisonSkillBonus | 독 계열 스킬 사용 시 독 스택 +Value |
| AttackBonusPerHit | 스킬 타격마다 해당 턴 TurnAttackBonus +Value |
| DotDoubleTick | 독·출혈 틱 1회당 스택 2 소모 (2회 피해 적용) |
| HealOnUnblockedDmg | 방어막에 막히지 않은 피해의 Value% HP 회복. 사망 시 미적용 |
| GoldPerUnusedGem | 턴 종료 시 소멸 자원 1단위당 골드 +Value |
| LowHpDmgReduction | HP 20% 이하 시 받는 피해 -Value |
| StartResourceBonus | 전투 시작 시 랜덤 1색 자원 +Value |
| SkillResourceBonus | 스킬 사용 시 특정 색(Red) 자원 +Value |
| ShieldFlatBonus | 방어막 흡수 시 +Value 추가 흡수 |
| EnterWeakenEnemy | 전투 시작 시 적에게 약화 Value턴 적용 |
| ChainCostReduction | 연쇄 N회 이상 시 스킬 코스트 -1 (Value = 임계 연쇄 수) |
| FirstTurnCostDown | 전투 첫 턴 모든 스킬 코스트 -Value |
| AttackBonus | 스킬 공격력 ×(1 + Value/100) |
| SkillHpCost | 스킬 사용 시 HP -Value, 효과 ×2 |
| CostReductionAll | 모든 스킬 코스트 -Value (최소 1) |

### RelicData 스키마 확장
현재 `Value` 단일 필드 — 저주 유물 복합 효과(보너스 + 패널티)를 위해
`SecondaryValue` (또는 `PenaltyValue`) 필드 추가 필요.

### RelicManager
신규 EffectType별 패시브 처리 로직 추가 필요.

---

## 미결 항목

- 수치 전부 임시 — 플레이테스트 후 SO에서 조정
- 저주 유물 강제 부여 이벤트 여부 미확정
- 색 렌즈 영문명 확정 필요
