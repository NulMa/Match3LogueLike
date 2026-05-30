# 다중 Codex 팀 작업 운영안

이 문서는 `worktree + Codex CLI + Unity MCP stdio`를 기준으로 Match3LogueLike를 여러 Codex 작업자가 병렬로 다루기 위한 운영 설계다. 기존 `ai-collab-plan.md`가 에이전트/스킬 개념 설계라면, 이 문서는 실제 팀 작업 절차와 의사결정 기준을 다룬다.

## 목표

- 여러 Codex가 서로의 변경을 덮지 않고 병렬로 작업한다.
- Unity의 scene/prefab/asset 충돌을 최소화한다.
- 작업 결과가 사람이 리뷰하고 병합하기 쉬운 단위로 남는다.
- 애매한 설계 판단은 임의 확정하지 않고 질문으로 남긴다.

## 기본 구조

```text
Coordinator Codex
  - 작업 분해
  - worktree/브랜치 배정
  - 단일 소유 파일 지정
  - handoff 취합
  - merge order 결정

Worker Codex A/B/C...
  - 자기 worktree에서 좁은 lane만 수정
  - Unity MCP stdio 사용
  - handoff block 작성

Verify Codex
  - clean merge workspace에서 Unity MCP와 batchmode 검증
  - 시각 검증, evidence, OrPAD 보드 갱신 담당

Human
  - 미결 질문 결정
  - 고충돌 파일 승인
  - 최종 병합/출시 판단
```

## 확정된 1차 운영 정책

| 항목 | 1차 기본값 | 이유 |
|------|------------|------|
| 오케스트레이션 | 직접 PowerShell/script + Codex 스킬 | 가장 작게 시작하고 Unity 규칙에 맞게 조정하기 쉬움 |
| 작업 격리 | Codex worker별 git worktree | 변경 범위와 merge 충돌을 분리하기 쉬움 |
| MCP transport | worker별 `stdio` | 확인 완료, 포트/HTTP/WebSocket 상태 의존 없음 |
| Unity Editor | 코드/문서는 Editor 없이, 검증은 단일 merge workspace 우선 | 다중 Editor import 비용과 asset 상태 충돌을 피함 |
| UI/Scene 전담 | 스킬과 lane은 즉시 분리, Editor는 병목 확인 후 확대 | 역할 분리 이점은 바로 얻고 다중 Editor 비용은 늦춤 |
| ScriptableObject `.asset` | 초기에는 Human-only 또는 Data worker 단일 소유 | serialized asset 충돌과 의도치 않은 밸런스 변경 방지 |
| Localization table | UI worker는 key만 추가, table 수정은 후속 단일 owner | UI 병렬화와 localization 충돌 방지의 절충 |
| 결과 관리 | POC는 로컬 브랜치 merge, 안정화 후 중요한 작업은 PR | 초반 속도와 이후 리뷰 기록 사이의 절충 |
| OrPAD | POC 이후 evidence/handoff board로 도입 | 실행 오케스트레이션 안정화 전 복잡도 증가 방지 |

## 권장 작업 단위

안전한 병렬 lane:

| Lane | 주요 경로 | 적합한 작업 |
|------|----------|------------|
| Board | `Assets/_Project/Scripts/Board` | 매치, 스왑, 낙하, 셔플, 타일 로직 |
| Combat | `Assets/_Project/Scripts/Combat` | 턴, HP, 스킬, 상태이상, 적 행동 |
| Roguelike | `Assets/_Project/Scripts/Roguelike` | 런, 맵, 보상, 유물, 상점 |
| UI | `Assets/_Project/Scripts/UI` | HUD, 팝업, 오버레이, 표시 로직 |
| Scene | `Assets/_Project/Scenes`, `Assets/_Project/Prefabs`, `Assets/_Project/ScriptableObjects` | 단일 소유 scene/prefab/SO asset 변경 |
| Data | `Assets/_Project/Scripts/Data` | enum, SO 스키마, config 모델 |
| Tests | `Assets/Tests` | EditMode/PlayMode 테스트 |
| Docs | `documents`, `AGENTS.md`, `.agents` | 문서, 스킬, 운영 규칙 |
| Verify | `.agents/evidence`, `.agents/runtime`, `documents/dev` | Unity 검증, evidence, OrPAD 보드 |

단일 소유 lane:

| Lane | 이유 |
|------|------|
| Scenes / Prefabs | Unity 직렬화 충돌과 merge 난도가 높음 |
| ScriptableObject `.asset` | GUID/meta와 값 변경 충돌 가능 |
| `.meta` | GUID 충돌 위험 |
| `Packages`, `ProjectSettings` | 전체 프로젝트 상태에 영향 |
| Localization table asset | 키 충돌과 serialized asset 충돌 가능 |

## 전담 스킬 구성

| 스킬 | 사용 시점 | 소유 범위 | 검증/출력 |
|------|----------|----------|-----------|
| `match3-ui-agent` | UI 코드, HUD, overlay, reward UI, localization projection | `Assets/_Project/Scripts/UI/**`, UI tests, 필요한 EventBus events | PlayMode 테스트, console 확인 요청, 시각 검증 follow-up |
| `match3-scene-agent` | scene, prefab, SO asset, serialized layout 변경 | 지정된 scene/prefab/SO asset과 관련 `.meta` | Unity Editor/MCP console, diff stat, visual note |
| `match3-verify-agent` | merge 검증, batchmode, Game View, OrPAD/evidence | `.agents/evidence/**`, runtime board, 검증 문서 | evidence file, test XML/log path, residual risk |

운영 기본값은 `다수 코드 worker + 단일 verify Editor`다. UI와 Scene worker는 스킬상 분리하지만, 자기 Editor를 여는 것은 병목이 확인된 뒤 task 단위로 허용한다.

## Worktree 운영

권장 경로:

```text
C:\Unity\Match3LogueLike
C:\Unity\agents\match3-board
C:\Unity\agents\match3-combat
C:\Unity\agents\match3-ui
C:\Unity\agents\match3-scene
C:\Unity\agents\match3-verify
C:\Unity\agents\match3-tests
```

권장 브랜치:

```text
agent/board/<short-task>
agent/combat/<short-task>
agent/ui/<short-task>
agent/scene/<short-task>
agent/verify/<short-task>
agent/tests/<short-task>
```

각 worker는 시작 시 다음을 확인한다.

```powershell
git status --short
git branch --show-current
```

작업자는 자기 lane 밖의 변경을 만들지 않는다. lane 밖 수정이 필요하면 handoff에 `Required follow-up`으로 남긴다.

초기 POC용 스크립트:

```powershell
powershell -ExecutionPolicy Bypass -File .agents/scripts/new-agent-task.ps1 -Lane docs -Task docs-poc -Goal "Validate docs worker handoff flow"
powershell -ExecutionPolicy Bypass -File .agents/scripts/new-worker-worktree.ps1 -Lane combat -Task small-combat-poc -DryRun
powershell -ExecutionPolicy Bypass -File .agents/scripts/new-worker-worktree.ps1 -Lane combat -Task small-combat-poc
powershell -ExecutionPolicy Bypass -File .agents/scripts/show-team-status.ps1
powershell -ExecutionPolicy Bypass -File .agents/scripts/show-agent-board.ps1
powershell -ExecutionPolicy Bypass -File .agents/scripts/new-handoff.ps1 -Lane combat -Task small-combat-poc
powershell -ExecutionPolicy Bypass -File .agents/scripts/test-agent-paths.ps1 -Task docs-docs-poc
powershell -ExecutionPolicy Bypass -File .agents/scripts/validate-agent-branch.ps1 -Task docs-docs-poc
powershell -ExecutionPolicy Bypass -File .agents/scripts/prepare-agent-merge.ps1 -Task docs-docs-poc
```

이 스크립트는 보조 도구다. worktree를 만들기 전에 현재 변경분이 커밋되어 있는지 확인하고, dirty 상태면 중단한다.

## Unity MCP 방침

기본 transport는 `stdio`다.

```text
uvx --from mcpforunityserver mcp-for-unity --transport stdio
```

현재 확인된 상태:

- `stdio`: MCP 서버 초기화, tool list, `read_console` 호출 성공.
- `http local`: Unity 콘솔에 local HTTP/WebSocket 실패 로그가 있었으므로 기본값으로 쓰지 않는다.
- `http remote`: 인증/TLS/권한 설계 전에는 사용하지 않는다.

병렬 작업에서는 worker마다 별도 stdio MCP 프로세스를 둔다. 하나의 Unity Editor를 여러 worker가 동시에 조작하는 구조는 기본 금지다.

### Batchmode와 Editor 검증 구분

- Batchmode: 반복 가능한 PlayMode/EditMode 테스트와 CI식 증거에 사용한다.
- Editor MCP/Game View: 시각 배치, scene 상태, 입력 흐름, hierarchy 확인에 사용한다.
- 기본은 `match3-verify-agent`가 clean merge workspace에서 Editor 1개를 소유한다.
- `match3-ui-agent` 또는 `match3-scene-agent`가 전용 Editor를 쓰려면 task manifest에 그 사실과 단일 소유 파일을 명시한다.

## Team Workflow

1. Coordinator가 목표와 성공 기준을 쓴다.
2. `new-agent-task.ps1`로 task manifest를 만든다.
3. 작업을 lane 단위로 쪼갠다.
4. 고충돌 파일을 먼저 식별하고 단일 소유자로 배정한다.
5. `new-worker-worktree.ps1`로 worker worktree를 만든다.
6. 각 worker에게 다음 정보를 준다.
   - 목표
   - 허용 경로
   - 금지 경로
   - 참조 문서
   - 검증 명령
   - 미결 질문을 남길 형식
7. 필요하면 `start-codex-worker.ps1`로 Codex worker를 실행한다.
8. Worker는 `match3-parallel-agent` 스킬을 따른다.
9. Worker는 handoff block을 남긴다.
10. `validate-agent-branch.ps1`로 path guard와 architecture scan을 실행한다.
11. `prepare-agent-merge.ps1`로 worker branch 검증과 merge preview를 실행한다.
12. 병합 순서는 Data/Event -> Domain -> UI -> Tests/Docs 순서로 잡는다.
13. 최종 merge workspace에서 Unity console/test를 확인한다.
14. POC 동안에는 `show-agent-board.ps1` 출력으로 task/worker/handoff 상태를 추적하고, 필요성이 확인되면 OrPAD에 evidence board로 옮긴다.

## Editor 확장 기준

다음 중 하나가 반복되면 UI 또는 Scene 전용 Editor/MCP를 연다.

- Verify lane 대기 때문에 UI/Scene 작업이 하루 2회 이상 막힌다.
- Game View 확인 없이는 같은 유형의 결함이 반복된다.
- scene/prefab/SO asset 변경이 코드 변경과 독립적으로 2개 이상 병렬 진행된다.

전용 Editor를 열 때도 같은 scene, prefab, SO asset은 단일 owner만 수정한다.

## Handoff 형식

```text
Lane:
Branch/worktree:
Files changed:
Behavior changed:
Verification:
Known risks:
Required follow-up:
Open questions:
Suggested next owner:
```

## Tradeoffs

### Emdash/dux 같은 외부 오케스트레이터 vs 직접 스크립트

외부 도구:

- 장점: worktree 관리, 세션 UI, 작업 추적이 빠르게 갖춰짐.
- 단점: Unity 고충돌 파일 정책은 결국 별도 규칙이 필요함.

직접 스크립트:

- 장점: 프로젝트 규칙에 맞게 작게 시작 가능.
- 단점: 세션 모니터링, 로그 수집, 실패 복구를 직접 만들어야 함.

추천: 처음 1~2주는 직접 worktree 규칙과 스킬로 운영하고, 병목이 세션 관리로 확인되면 dux 또는 Emdash를 붙인다.

### Codex 스킬 중심 vs OrPAD 보드 중심

Codex 스킬 중심:

- 장점: 작업자가 바로 쓰는 실행 규칙이 된다.
- 단점: 전체 진행 상황 시각화는 약하다.

OrPAD 보드 중심:

- 장점: 작업 보드, handoff, evidence 기록에 좋다.
- 단점: Codex 다중 실행과 worktree 병합은 별도 구현이 필요하다.

추천: Codex 스킬과 `AGENTS.md`를 1차 운영 기준으로 두고, OrPAD는 작업 보드/핸드오프 기록 레이어로 붙인다.

### Unity Editor 공유 vs worktree별 Editor

공유 Editor:

- 장점: 리소스 사용량이 낮고 빠르다.
- 단점: 요청 순서, 상태, asset import 충돌을 통제하기 어렵다.

worktree별 Editor:

- 장점: 격리가 명확하다.
- 단점: 디스크/메모리 사용량이 크고 import 시간이 늘어난다.

추천: 코드/문서 작업은 Editor 없이 병렬 처리한다. Unity 검증은 한 번에 하나의 merge workspace에서 수행한다. 꼭 필요한 경우에만 worktree별 Editor를 연다.

## 추천 1차 구현

1. 현재 패키지/문서/스킬 변경분을 먼저 커밋한다.
2. `AGENTS.md`와 `.agents/skills`를 Codex 공통 규칙으로 사용한다.
3. `match3-team-orchestration`을 Coordinator 스킬로 사용한다.
4. `match3-parallel-agent`를 Worker 스킬로 사용한다.
5. 직접 PowerShell 스크립트로 worker worktree를 만든다.
6. 첫 병렬 POC는 코드 lane 1개 + docs/tests lane 1개 + review lane 1개로 제한한다.

권장 POC:

```text
Worker A: docs/tests only
Worker B: small Combat code task
Worker C: review/arch scan only
```

POC 성공 기준:

- worker별 변경 파일이 lane 밖으로 새지 않는다.
- handoff block만 보고 병합 순서를 정할 수 있다.
- task manifest의 allowed/blocked path 검사에 통과한다.
- Unity MCP stdio로 console 확인이 가능하다.
- 고충돌 파일이 동시에 수정되지 않는다.

## Open Questions

- Codex CLI 실행 명령과 인증 방식은 모든 worker에서 동일하게 재현 가능한가?
- SO asset 수정은 POC 동안 Human-only로 고정할 것인가, Data worker 단일 소유까지 허용할 것인가?
- Localization table 후속 owner를 Human, UI worker, 별도 localization worker 중 누구로 둘 것인가?
- 안정화 후 PR 전환 기준을 어느 변경 규모부터 적용할 것인가?
- POC 성공 기준에 PlayMode 테스트 통과를 필수로 둘 것인가, 아니면 `read_console` + arch scan으로 시작할 것인가?
