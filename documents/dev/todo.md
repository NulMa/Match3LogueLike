# TODO

## 2026-06-01 Phase 2 kickoff update

Phase 1 visual QA gates are closed and Phase 2 has started on `main`.

Completed kickoff work:
- `67df11a`: broadened representative Phase 2 `SkillExecutorComputedSkillTests`.
- `d0aa966`: covered Phase 2 board special combos and removed stale board TODO wording.
- `fd6219e`: added board-side smoke coverage for color seals and enemy-created tile placement caps.
- `a7d2e6a`: added Combat EventBus contract coverage for enemy board-intervention actions.
- `b38e34a`: extended Combat coverage to pre-turn and composite board-intervention patterns.
- `ef93471`: added EditMode coverage for Phase 2 combat intent/status localization keys in `en` and `ko`.
- `afd2c06`: isolated `ModifierRewardUI` skill-choice filtering and covered owned/unlocked candidate exclusion.
- `6bd749e`: added `ModifierRewardCandidatesEvent` so reward-table producers can inject unlock candidates without UI knowing table details.
- `agent/phase2-reward-candidate-producer`: added deterministic catalog-driven unlock candidate generation and `GameFlowController` emission before the reward overlay displays choices.
- `agent/phase2-unlocked-skill-save`: persisted reward-unlocked skills and modifiers attached to those skills across SaveManager save/load.
- `agent/phase2-run-loop-smoke`: added a scene-level PlayMode smoke for MapScreen combat node selection, BattleScreen victory reward, return to MapScreen, HP carryover, visited node state, and save creation.
- Existing `ItemDropWeightTests` already cover deterministic tag-bonus weight behavior for `ItemDropSystem`.

Current recommended next lanes:
- Content/Data: design and data path for Act 2 enemies or enemy-created tile rules. Avoid `.asset` edits unless a single owner is assigned.
- Board/Combat: add new blocker, color seal, countdown, or enemy-created special tile variants only after a small rule/test plan.
- UI/Localization: define localization table ownership before broad key/table edits; current intent/status key coverage is in place.
- Rewards: unlock candidate producer now exists for `SaveCatalog` skills and reward-unlocked skills now survive save/load; reward count and catalog composition remain balance/content follow-up.
- Verify/Playtest: batchmode run-loop smoke now covers the core MapScreen -> BattleScreen -> reward -> MapScreen path; keep using Unity MCP stdio for open-Editor console/state evidence and batchmode for repeatable PlayMode evidence.

## 2026-06-01 dashboard report follow-up

Reviewed dashboard report `2026-06-01t13-53-13z`.

Applied:
- Reward unlock candidate filtering was changed to use `HashSet<SkillData>` membership for owned, unlocked, and duplicate candidates.
- `ModifierRewardUI` now suppresses duplicate unlock buttons with a per-display `HashSet<SkillData>`.

Deferred and recorded in `documents/dev/dashboard-report-followups.md`:
- Split `DamageNumberUI` runtime feedback responsibilities.
- Extract procedural gem rendering from `Gem.cs`.
- Document and test runtime singleton lifetime policy.
- Convert AI collaboration hook setup away from global-only onboarding.

## 현재 우선순위

문서 갱신일: 2026-05-31

현재 중심은 신규 기능보다 **Phase 1 마감 검증, 플레이테스트 기준 확정, Phase 2 진입 작업 선택**이다. 병렬 에이전트 POC는 완료되었고, 관련 task manifest는 `.agents/tasks/archive/`로 이동했다.

### 1. Phase 1 게이트 확인

남은 작업:
- clean merge workspace에서 architecture scan 실행.
- Unity MCP stdio `read_console` 확인.
- 관련 PlayMode/EditMode 테스트 재실행.
- Phase 1 플레이테스트 체크리스트 결과 기록.

확인할 체크리스트:
- 1런 실측 시간이 15~20분 내외인가.
- Act 2 진입 시점에 빌드 방향성이 잡히는가.
- 스킬 게이지 충전·소비 사이클이 자연스러운가.
- 3택1 보상 선택이 고민되는가.
- 드롭 시너지 가중치가 체감되는가.
- 저장·불러오기 안정성이 충분한가.

### 2. 밸런스와 플레이테스트 확정

남은 작업:
- 스왑 데미지 수치 확정.
- 유물 드롭 가중치 확정.
- 상점 가격, 골드 획득량, 전투 길이 확정.
- Act 간 HP 이월 방식 확정.
- 스킬 업그레이드 방식 확정.

이 항목들은 자동화보다 플레이테스트 결과가 선행되어야 한다.

### 3. Phase 2 첫 작업 선택

후보:
- 콘텐츠/Data: Act 2~3 적, 엘리트, 보스, 스킬, 유물 확장.
- Board/Combat: 폭탄, 무지개, 얼음, 저주, 시한폭탄 등 특수 타일과 적 보드 개입.
- Tests/Combat: Phase 2 `ComputedSkill` 대표 효과 smoke test 보강.
- UI/Localization: `LocalizationManager`, localization key/table 운영 방식 정착.
- Remote/Data: Addressables, remote JSON, SO override 구조 설계.

권장 시작점:
- 플레이테스트가 먼저면 Verify lane에서 Phase 1 gate를 연다.
- 코드 확장이 먼저면 Tests/Combat lane에서 Phase 2 대표 효과 smoke test를 먼저 보강한다.
- 출시 기반을 먼저 잡을 경우 UI/Localization lane을 단일 owner로 연다.

### 4. 운영 정리

완료:
- 병렬 작업용 task manifest, worker worktree, path guard, branch validation, merge prep, handoff, evidence workflow POC.
- Combat/UI/Tests/Verify/Docs lane POC.
- 완료 task manifest archive 이동.
- 완료 worker worktree 및 agent branch 제거.
- stale `docs-docs-poc` branch/worktree 폐기.

남은 작업:
- Phase 2 split을 만들 때 active task manifest를 새로 생성.

---

## 완료된 것

- 보드 손맛 1차: 보석 기본 광택 루프.
- 보드 손맛 1차: 매치 성공 시 색 기반 짧은 폭발/파티클 연출.
- 출시 품질 목표 및 레퍼런스 문서 (`documents/dev/release-quality-goal.md`).
- 모디파이어 기획 문서 (`documents/planning/modifiers.md`).
- Phase 1 `Mod_` 클래스 + 에셋.
- Phase 2 `Mod_` 클래스 28개 + 에셋 42개 전체.
- `ComputedSkill` Phase 2 필드 추가.
- `SkillModifierData.CostIncrease` 필드 + `SkillInstance.Compute` 자동 합산.
- `SkillInstance`: `HealMultiplier` / `AttackBonusMultiplier` Compute 적용.
- 전투 후 모디파이어 보상 UI.
- 유물 보상 UI 1택.
- `ItemDropSystem` 모디파이어 드롭 가중치 시스템.
- `ItemDropSystem` category filtering, duplicate prevention, seeded pick 테스트.
- `ModifierRewardUI` upgrade, unlock, no-modifier completion flow 테스트.
- `SkillExecutor` Phase 2 stale TODO 정리.
- 플레이어 상태이상 패널 projection 및 테스트.
- `Shifting Prism` 유물 (`ColorCarryover`).
- `ChainCostReduction` 삭제.
- 스킬 코스트 x10.
- 스왑 데미지 기본 구현.
- 맵 노드 가중치 조정.
- 렌즈 유물 gem weight 2로 변경.

---

## 질문으로 남길 것

- Phase 2 필드는 전부 단위 테스트 대상인가, 아니면 출시 핵심 효과만 smoke test로 묶을 것인가?
- 태그 보너스 검증을 확률 분포 테스트로 둘 것인가, 테스트 가능성을 위해 가중치 계산을 내부 API로 분리할 것인가?
- `ModifierRewardUI`의 해금 후보는 Inspector 고정 배열로 유지할 것인가, 런/맵/보상 테이블에서 주입할 것인가?
- 유물 드롭 가중치 시스템은 모디파이어와 같은 `ItemDropSystem`으로 통합할 것인가, 별도 `RelicDropSystem`으로 둘 것인가?
- 완료 worktree는 clean merge와 evidence capture 후 제거한다. 예외가 필요하면 task manifest의 open question에 남긴다.
