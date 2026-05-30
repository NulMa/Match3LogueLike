# TODO

## 현재 우선순위

문서 갱신일: 2026-05-30

`ModifierRewardUI`, `ItemDropSystem`, `ComputedSkill` Phase 2 필드, 대부분의 `SkillExecutor`
실행 경로는 이미 구현되어 있다. 현재 TODO의 중심은 신규 구현보다 검증, 회귀 테스트,
플레이테스트 기준 확정이다.

### 1. 보상 UI 검증 보강

현재 상태:
- `ModifierRewardUI`가 전투 승리 후 기존 스킬 강화 또는 잠금 해제 가능한 스킬 해금을 선택지로 표시한다.
- 기존 스킬 강화 선택 시 `ItemDropSystem.PickModifiers`로 모디파이어 후보를 뽑고, 선택 후 `SkillInstance`와 `RunState`에 모디파이어를 기록한다.
- 선택 완료 또는 선택지가 없을 때 `ModifierSelectedEvent`를 발행한다.
- 기본 PlayMode 테스트는 보상 플로우 일부만 확인한다.

남은 작업:
- 기존 스킬 선택 후 모디파이어 버튼을 눌렀을 때 `SkillInstance.Modifiers`와 `RunState.GetModifiers`가 같이 갱신되는지 테스트한다.
- 잠금 해제 후보 스킬 선택 시 `RunState.UnlockSkill`과 `ModifierSelectedEvent`가 같이 동작하는지 테스트한다.
- 모디파이어 후보가 0개일 때 보상 플로우가 멈추지 않고 완료되는지 테스트한다.

### 2. 모디파이어 드롭 시스템 검증 보강

현재 상태:
- `ApplicableTo` 플래그 기반 후보 필터링 구현됨.
- 기본 가중치 Common 90 / Rare 10 구현됨.
- 같은 보상 화면 내 중복 제거 구현됨.
- `RunState`의 보유 모디파이어 `BuildTag` 기반 보너스 가중치 구현됨.
- 휴식처 노드용 seeded pick 경로가 별도로 있다.

남은 작업:
- 카테고리 필터링 테스트를 추가한다.
- 같은 호출 결과에 중복 모디파이어가 없는지 테스트한다.
- seeded pick이 동일 seed에서 동일 결과를 반환하는지 테스트한다.
- 태그 보너스는 확률 테스트가 흔들릴 수 있으므로, 결정론적 검증 가능 여부를 먼저 확인한다.

### 3. SkillExecutor Phase 2 검증 보강

현재 상태:
- Phase 2 `ComputedSkill` 필드와 `Mod_` 클래스는 추가되어 있다.
- `SkillExecutor`에는 공격, 방어, 회복, 디버프, 버프, 공통 사용 효과의 실행 경로가 상당 부분 구현되어 있다.
- `CombatManager`도 방어막 유지, 반사, 반격 등 일부 Phase 2 전투 후속 효과를 사용한다.

남은 작업:
- 대표 효과별 좁은 테스트를 추가한다.
- stale TODO 주석과 문서를 실제 구현 상태에 맞게 정리한다.
- 모든 Phase 2 필드를 같은 수준으로 자동 검증할지, 핵심 효과만 smoke test로 둘지 결정한다.

추천 테스트 우선순위:
- 공통 사용 효과: `ResourceOnUse`, `ResourceReturn`, `GoldOnUse`, `SwapOnUse`
- 공격 효과: `Lifesteal`, `ResourceOnHit`, `VenomStrike`, `ExecuteMultiplier`
- 방어 효과: `HealOnShield`, `ResourceOnShield`
- 회복 효과: `HealShield`, `ResourceOnHeal`, `PoisonCleanse`, `HealAttack`
- 버프 효과: `ShieldOnBuff`, `HealOnBuff`, `SwapOnBuff`

### 4. 밸런스와 플레이테스트 확정

남은 작업:
- 스왑 데미지 수치 확정
- 유물 드롭 가중치 확정
- 상점 가격, 골드 획득량, 전투 길이 확정
- Act 1 기준 15~20분 런타임 검증

이 항목들은 자동화보다 플레이테스트 결과가 선행되어야 한다.

---

## 완료된 것

- 보드 손맛 1차: 보석 기본 광택 루프
- 보드 손맛 1차: 매치 성공 시 색 기반 짧은 폭발/파티클 연출
- 출시 품질 목표 및 레퍼런스 문서 (`documents/dev/release-quality-goal.md`)
- 모디파이어 기획 문서 (`documents/planning/modifiers.md`)
- Phase 1 `Mod_` 클래스 + 에셋
- Phase 2 `Mod_` 클래스 28개 + 에셋 42개 전체
- `ComputedSkill` Phase 2 필드 추가
- `SkillModifierData.CostIncrease` 필드 + `SkillInstance.Compute` 자동 합산
- `SkillInstance`: `HealMultiplier` / `AttackBonusMultiplier` Compute 적용
- 전투 후 모디파이어 보상 UI
- 유물 보상 UI 1택
- `ItemDropSystem` 모디파이어 드롭 가중치 시스템
- `Shifting Prism` 유물 (`ColorCarryover`)
- `ChainCostReduction` 삭제
- 스킬 코스트 x10
- 스왑 데미지 기본 구현
- 맵 노드 가중치 조정
- 렌즈 유물 gem weight 2로 변경

---

## 질문으로 남길 것

- Phase 2 필드는 전부 단위 테스트 대상인가, 아니면 출시 핵심 효과만 smoke test로 묶을 것인가?
- 태그 보너스 검증을 확률 분포 테스트로 둘 것인가, 테스트 가능성을 위해 가중치 계산을 내부 API로 분리할 것인가?
- `ModifierRewardUI`의 해금 후보는 Inspector 고정 배열로 유지할 것인가, 런/맵/보상 테이블에서 주입할 것인가?
- 유물 드롭 가중치 시스템은 모디파이어와 같은 `ItemDropSystem`으로 통합할 것인가, 별도 `RelicDropSystem`으로 둘 것인가?
