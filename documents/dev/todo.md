# TODO

## 우선순위 순

### 1. 보드 손맛 1차 — 광택/매치 이펙트
- 보석 기본 광택 애니메이션 추가
- 매치 성공 시 색 기반 짧은 폭발 이펙트 및 파티클 연출 추가
- 4매치 이상/특수 보석/캐스케이드 연출은 일반 매치보다 크게 강조
- 근거와 장기 품질 목표는 `documents/dev/release-quality-goal.md`에 기록

### 2. ModifierRewardUI — 전투 후 모디파이어 보상 화면
- 기존 `ModifierRewardUI` 존재 여부 확인
- 전투 승리 후 스킬 선택 → 해당 스킬에 붙일 모디파이어 2~3개 제시
- `ModifierSelectedEvent` emit 으로 GameFlowController에 완료 신호

### 3. 모디파이어 드롭 시스템
- `ApplicableTo` 플래그로 후보 필터링
- Common 90 / Rare 10 가중치 랜덤 선택
- 같은 보상 화면에서 중복 등장 없음
- 보유 태그(BuildTag) 동일 시 소폭 가중치 증가

### 4. SkillExecutor Phase 2 실행 로직
아래 ComputedSkill 필드들 미구현 상태 (데이터만 존재):

| 필드 | 설명 |
|------|------|
| Lifesteal | 타격당 HP 회복 |
| WeaknessStrike | 약화 지속 턴만큼 추가 데미지 |
| ResourceOnHit | 타격마다 빨강 자원 +N |
| ExecuteMultiplier | 적 HP 25% 이하 시 배율 |
| BleedRawPercent | 출혈 즉발 데미지 (수익체감 공식) |
| Thorns | 방어막 중 피격 시 반사 |
| HealOnShield | 방어막 부여 시 HP +N |
| CounterAttack | 방어막 흡수 시 반격 N |
| ShieldPersist | 턴 종료 시 방어막 절반 유지 |
| ResourceOnShield | 방어막 부여 시 파랑 자원 +N |
| HealShield | 힐 시 방어막 +N |
| HealMultiplier | 회복량 배율 (Compute에서 적용됨) |
| PoisonCleanse | 힐 시 독 1스택 제거 |
| ResourceOnHeal | 힐 시 초록 자원 +N |
| HealAttack | 힐 시 적에게도 N 데미지 |
| DoubleHealChance | 회복량 2배 확률 |
| VenomStrike | 독 중인 적에게 추가 데미지 |
| CurseAmplify | 디버프 중인 적에게 스킬 데미지 +% |
| BuffDurationBonus | 버프 지속 +N턴 |
| ResourceOnUse | 스킬 사용 시 노랑 자원 +N |
| ShieldOnBuff | 버프 사용 시 방어막 +N |
| HealOnBuff | 버프 사용 시 HP +N |
| AttackBonusMultiplier | 공격보너스 배율 (Compute에서 적용됨) |
| SwapOnBuff | 버프 사용 시 스왑 +N |
| GoldOnUse | 스킬 사용 시 골드 +N |
| ResourceReturn | 사용 후 해당 색 자원 +N 반환 |
| ComboBonus | 연쇄 중 사용 시 효과 +% |
| SwapOnUse | 스킬 사용 시 스왑 +N |

### 5. 밸런스
- 스왑 데미지 수치 (적 HP 확정 후)
- 유물 드롭 가중치 시스템 (콘텐츠 더 쌓인 후)

---

## 완료된 것
- 모디파이어 기획 문서 (`documents/planning/modifiers.md`)
- Phase 1 Mod_ 클래스 + 에셋 (CostFlat, DamageFlat, DamageMultiplier, HitsFlat, ShieldFlat, ShieldMultiplier, PoisonStack, WeaknessDuration, WeaknessPercent, AttackBonusFlat, HealFlat, PoisonOnWeaken)
- Phase 2 Mod_ 클래스 28개 + 에셋 42개 전체
- ComputedSkill Phase 2 필드 추가
- SkillModifierData.CostIncrease 필드 + Compute 자동 합산
- SkillInstance: HealMultiplier / AttackBonusMultiplier Compute 적용
- 유물 보상 UI 1택 (Take/Skip)
- Shifting Prism 유물 (ColorCarryover)
- ChainCostReduction 삭제
- 스킬 코스트 ×10
- 스왑 데미지 기본 구현
- 맵 노드 가중치 조정
- 렌즈 유물 gem weight 2로 변경
