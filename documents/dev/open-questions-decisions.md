# Open Questions and Recommendations

Updated: 2026-05-30

이 문서는 병렬 Codex 작업 중 임의로 확정하면 위험한 설계 질문을 모으고, 각 질문의 선택지와 트레이드오프, 현재 추천안을 기록한다. 추천안은 작업 기본값이며, 제품 방향이나 플레이테스트 결과가 바뀌면 갱신한다.

## Decision Status

| 상태 | 의미 |
|------|------|
| Recommended | 현재 작업 기본값으로 사용한다. 구현 중 반대 근거가 나오면 질문으로 되돌린다. |
| Open | 구현자가 임의 결정하지 않는다. handoff에 질문으로 남긴다. |
| Deferred | 지금 구현하지 않고 후속 단계에서 다시 판단한다. |

## 1. ScriptableObject Asset Ownership

질문: SO `.asset` 수정은 POC 동안 Human-only로 둘 것인가, Data/Scene worker 단일 소유까지 허용할 것인가?

선택지:
- Human-only: 사람만 SO asset 값을 수정한다.
- Data worker single-owner: Data worker가 schema와 일부 asset 값을 함께 수정한다.
- Scene worker single-owner: Scene worker가 Unity Editor를 열고 SO asset 변경까지 맡는다.

트레이드오프:
- Human-only는 충돌 위험이 가장 낮지만, 밸런스/콘텐츠 반복 속도가 느리다.
- Data worker는 코드 schema와 값 변경 맥락을 같이 다룰 수 있지만, Unity serialized asset diff에 익숙하지 않은 작업자가 값을 오염시킬 수 있다.
- Scene worker는 Editor 검증과 serialized diff 확인이 가능하지만, 코드 schema 변경과 분리되어 handoff가 늘어난다.

추천: Recommended - POC 동안은 Human-only를 기본값으로 유지한다. 단, 새 asset 생성이나 prefab/scene과 묶인 값 변경은 `match3-scene-agent` 단일 소유 task로만 허용한다. 코드 schema 변경은 Data worker가 맡고, 실제 `.asset` 값 변경은 별도 handoff로 남긴다.

## 2. Localization Table Ownership

질문: localization table 후속 owner를 Human, UI worker, 별도 localization worker 중 누구로 둘 것인가?

선택지:
- UI worker: UI 코드와 table을 함께 수정한다.
- Human-only: UI worker는 key만 남기고 사람이 table을 채운다.
- Localization worker: 별도 lane이 key/table consistency만 담당한다.

트레이드오프:
- UI worker는 속도가 빠르지만, serialized localization asset 충돌이 UI 병렬 작업과 섞인다.
- Human-only는 안전하지만 누락 key가 쌓이기 쉽다.
- Localization worker는 확장성이 좋지만 지금 볼륨에서는 lane이 과하다.

추천: Recommended - 지금은 UI worker가 code key만 추가하고, table 변경은 `Required follow-up`으로 남긴다. 누락 key가 10개 이상 쌓이거나 다국어 테이블 작업이 시작되면 별도 `localization` lane을 만든다.

## 3. PR Transition Criteria

질문: 로컬 merge 중심에서 PR 중심으로 전환하는 기준은 무엇인가?

선택지:
- 모든 worker 결과를 PR로 올린다.
- release-impact 변경만 PR로 올린다.
- 현재처럼 로컬 merge를 유지하고 milestone 단위로만 PR을 만든다.

트레이드오프:
- 모든 PR은 기록과 리뷰 품질이 좋지만, POC 속도를 크게 늦춘다.
- release-impact PR은 중요한 변경의 추적성을 확보하면서도 속도를 유지한다.
- milestone PR은 가장 빠르지만, 어떤 worker 변경이 문제를 만들었는지 추적이 어렵다.

추천: Recommended - 아래 중 하나에 해당하면 PR로 전환한다.
- scene/prefab/SO asset 변경 포함
- `Packages` 또는 `ProjectSettings` 변경
- 저장 포맷, EventBus contract, public data schema 변경
- 3개 이상 lane을 가로지르는 기능
- 사용자 체감 UI flow 또는 경제/밸런스 변경

그 외 작은 테스트/문서/단일 모듈 변경은 로컬 merge를 유지한다.

## 4. POC Success Criteria

질문: POC 성공 기준에 PlayMode 테스트 통과를 필수로 둘 것인가, `read_console` + arch scan으로 시작할 것인가?

선택지:
- 최소 기준: path guard + architecture scan + handoff.
- 중간 기준: 최소 기준 + Unity MCP `read_console`.
- 강한 기준: 중간 기준 + 관련 PlayMode/EditMode 테스트 통과.

트레이드오프:
- 최소 기준은 빠르지만 Unity compile/runtime 오류를 놓칠 수 있다.
- 중간 기준은 Unity 컴파일 상태를 확인하지만 실제 동작 회귀를 충분히 잡지 못한다.
- 강한 기준은 신뢰도가 높지만 batchmode/Editor 시간이 병목이 된다.

추천: Recommended - lane별 기본값을 나눈다.
- Docs/Review: 최소 기준.
- Board/Combat/Roguelike/Data/UI: 중간 기준 + 관련 테스트가 있으면 실행.
- Tests/Verify/Scene: 강한 기준. 단, Scene은 자동 테스트보다 Editor/Game View evidence를 우선할 수 있다.

## 5. Phase 2 SkillExecutor Test Scope

질문: Phase 2 `ComputedSkill` 필드를 전부 단위 테스트할 것인가, 출시 핵심 효과만 smoke test로 묶을 것인가?

선택지:
- 모든 필드 1:1 테스트.
- 위험도 기반 핵심 효과 smoke test.
- 공통 계산 API를 테스트하고 개별 효과는 일부만 테스트.

트레이드오프:
- 모든 필드 테스트는 회귀 방지가 강하지만 구현 변화 때 테스트 유지 비용이 크다.
- smoke test는 빠르지만 특정 modifier 누락을 놓칠 수 있다.
- 공통 계산 API 테스트는 유지 비용이 낮지만 executor wiring 오류는 별도 테스트가 필요하다.

추천: Recommended - 공통 계산 API와 executor wiring을 분리해 테스트한다. 먼저 `ResourceOnUse`, `Lifesteal`, `HealOnShield`, `PoisonCleanse`, `ShieldOnBuff`처럼 경로별 대표 효과를 smoke test로 묶고, 버그가 나온 필드는 1:1 regression으로 승격한다.

## 6. Tag Bonus Validation

질문: tag bonus 검증을 확률 분포 테스트로 할 것인가, 가중치 계산을 API로 분리해 결정론적으로 검증할 것인가?

선택지:
- 확률 분포 테스트: 많은 seed로 결과 분포를 검증한다.
- 가중치 계산 API 분리: 후보별 effective weight를 직접 검증한다.
- seeded pick만 검증: 같은 seed의 재현성만 검증한다.

트레이드오프:
- 확률 분포 테스트는 실제 샘플링에 가깝지만 flaky 가능성이 있다.
- 가중치 계산 API는 안정적이지만 공개 API가 늘어난다.
- seeded pick만 검증하면 tag bonus 자체가 잘 반영되는지는 약하다.

추천: Recommended - 가중치 계산을 internal/testable helper로 분리해 결정론적으로 검증한다. 확률 분포 테스트는 사용하지 않는다. 현재 seeded pick 테스트는 유지하되, tag bonus는 effective weight 값으로 검증한다.

## 7. ModifierRewardUI Unlock Candidates

질문: `ModifierRewardUI`의 잠금 해제 후보를 Inspector 고정 배열로 둘 것인가, 런/맵/보상 테이블에서 주입할 것인가?

선택지:
- Inspector 고정 배열 유지.
- RunState/Reward table에서 주입.
- 임시 adapter를 두고 Inspector와 table 주입을 모두 지원.

트레이드오프:
- Inspector 배열은 구현이 단순하고 현재 UI 테스트가 쉽다. 하지만 보상 설계가 커지면 scene/prefab 의존이 커진다.
- Reward table 주입은 roguelike 설계와 잘 맞지만, Data/Roguelike/UI 경계가 한 번에 커진다.
- adapter는 전환 비용을 낮추지만 중간 구조가 오래 남을 수 있다.

추천: Recommended - 단기적으로 Inspector 배열을 유지하되, `ModifierRewardUI` 내부에서 후보 수집 책임을 작게 분리한다. Phase 2 콘텐츠 확장 전에 Reward table 주입으로 전환한다. 새 기능은 Inspector 배열에 직접 의존하지 않게 한다.

## 8. Relic Drop System Shape

질문: relic drop weighting을 modifier와 같은 `ItemDropSystem`으로 통합할 것인가, 별도 `RelicDropSystem`으로 둘 것인가?

선택지:
- `ItemDropSystem` 통합.
- 별도 `RelicDropSystem`.
- 공통 weighted picker + domain별 drop system.

트레이드오프:
- 통합은 중복이 적지만 modifier/relic 규칙이 섞이면 이름과 API가 흐려진다.
- 별도 system은 도메인 규칙이 명확하지만 weighted pick/duplicate 제거 로직이 중복된다.
- 공통 picker는 재사용성과 도메인 분리를 같이 얻지만 작은 추상화가 추가된다.

추천: Recommended - 공통 weighted picker를 분리하고, modifier/relic은 domain별 drop system을 둔다. 지금은 modifier 쪽을 먼저 안정화하고, relic 확장 시 `RelicDropSystem`을 추가한다.

## 9. UI/Scene Dedicated Editor Timing

질문: UI/Scene 전담 worker에게 전용 Unity Editor/MCP를 언제 열어줄 것인가?

선택지:
- 지금부터 UI/Scene 각각 Editor를 연다.
- verify Editor 1개만 유지한다.
- 병목 기준을 만족하면 task 단위로 연다.

트레이드오프:
- 즉시 다중 Editor는 시각 검증 병목을 줄이지만 import, 메모리, port, serialized file 충돌 관리 비용이 크다.
- verify Editor 1개는 가장 안전하지만 UI/Scene 작업이 늘면 대기열이 생긴다.
- 병목 기준 방식은 운영 비용을 늦추면서 전환 기준을 명확히 한다.

추천: Recommended - verify Editor 1개를 기본으로 유지한다. 아래 조건 중 하나가 반복되면 전용 Editor를 연다.
- Verify lane 대기 때문에 UI/Scene 작업이 하루 2회 이상 막힘.
- Game View 확인 누락으로 같은 유형의 UI/scene 결함이 2회 이상 반복.
- scene/prefab/SO asset task가 코드 task와 독립적으로 2개 이상 병렬 진행.

## Current POC Recommendation

다음 실제 병렬 POC는 플레이어 상태이상 패널을 대상으로 한다.

권장 split:
- `ui-player-status-panel`: `StatusEffectEvent(IsToPlayer=true)`를 구독하는 플레이어 상태이상 UI projection 구현.
- `combat-status-event-audit`: 플레이어 대상 상태이상 이벤트 발행 흐름 점검과 필요한 작은 보강.
- `tests-player-status-panel`: UI/EventBus regression 테스트 추가.
- `verify-player-status-panel`: Unity MCP console, 관련 PlayMode 테스트, 필요 시 Game View evidence.

단일 소유 파일:
- Scene/prefab/SO asset 변경 없음.
- 시각 배치가 필요하면 `match3-scene-agent` 후속 task로 넘긴다.

## POC Decision Notes

### Player Status UI Event Contract

질문: `IncreaseSkillCost`도 `StatusEffectEvent(IsToPlayer=true)`를 발행해야 하는가, 아니면 `PlayerStatusChangedEvent`가 플레이어 상태 UI의 기준 계약인가?

결정: Recommended - 플레이어 상태 UI의 기준 계약은 `PlayerStatusChangedEvent`다. `StatusEffectEvent`는 적용 순간의 one-shot 표시 보조 신호로만 사용한다.

근거:
- `IncreaseSkillCost`는 이미 `CombatManager.EmitPlayerStatusChanged()`를 통해 `SkillCostBonus`와 `SkillCostDuration` snapshot을 발행한다.
- 독/약화 제거, 지속시간 감소, 전투 시작 초기화처럼 “상태가 사라지는” 흐름은 `StatusEffectEvent`만으로 표현할 수 없다.
- UI는 `PlayerStatusChangedEvent`를 authoritative snapshot으로 보고, `StatusEffectEvent`는 snapshot이 오기 전의 임시 projection 또는 enemy-targeted popup 용도로 제한하는 쪽이 안정적이다.

후속:
- 새 플레이어 상태 효과를 추가할 때는 적용/감소/제거 경로가 모두 `PlayerStatusChangedEvent`를 발행하는지 먼저 확인한다.
- `StatusEffectEvent(IsToPlayer=true)` 추가는 시각적 피드백이 필요한 one-shot 효과에만 선택적으로 사용한다.
