# AI 협업 구조 설계 계획

> "AI와 협업하는 방식 자체를 설계한 프로젝트"  
> Match3LogueLike 포트폴리오 핵심 포인트

---

## 1. 레퍼런스 분석: Claude Code Game Studios

### 규모 & 반응
- **Stars: 15,000 / Forks: 2,100** (2026-04 기준) — AI 협업 구조에 대한 강력한 시장 수요 검증
- 활발한 커뮤니티, v1 출시 준비 중 (2026-03-31 공지)

### 구조 요약
```
49 agents / 72 skills / 12 hooks / 11 rules

Tier 1 Directors (Opus)  : creative-director, technical-director, producer
Tier 2 Leads (Sonnet)    : game-designer, lead-programmer, qa-lead ...
Tier 3 Specialists       : 30개+
```

### 핵심 철학
- **Collaborative, not autonomous** — AI가 옵션 제시, 결정은 항상 사람
- **Path-scoped rules** — 디렉터리별 자동 코딩 기준 적용
- **Template, not framework** — 커스터마이징 전제

### 우리 프로젝트와의 차이 (핵심)
| 항목 | CCGS | 우리 프로젝트 |
|------|------|--------------|
| 목적 | 범용 게임 개발 템플릿 | 실제 출시 게임에 밀착한 협업 설계 |
| 에이전트 수 | 49개 (포괄성) | **8개** (정밀성 — 모듈 1:1 대응) |
| 스킬 수 | 72개 | **15~18개** (실제 반복 워크플로만) |
| 규칙 | 일반 게임 개발 관행 | EventBus·SO·Match3 아키텍처 특화 |
| 포트폴리오 각도 | "이 구조를 만들었다" | **"실제 게임과 함께 진화한 시스템"** |

---

## 2. 프로젝트 규모 기반 설계

### 실제 모듈 구조 (Scripts/)
```
Board/       GemSpawner, 매치 로직, 특수 보석, 타일 타입
Combat/      CombatManager, Entity, 상태이상, 스킬 시스템, 모디파이어
Roguelike/   유물(33종), 맵, 런 흐름, 직업
UI/          HUD, 툴팁, 팝업, EventBus 구독 UI
Data/        SO, enum (MonoBehaviour 금지 영역)
Core/        EventBus, ObjectPool, LocalizationManager
```

### 콘텐츠 규모 (Phase 2 목표 기준)
- 적: 20종 일반 + 엘리트 5종 + 보스 3종 (3 Act)
- 유물: Common 16 / Rare 11 / Cursed 6 = **33종**
- 스킬: 15종 + 모디파이어 시스템
- 특수 타일: 얼음·돌·시한폭탄·저주 + 색 조작·구조 조작
- 메타: 성좌·직업 잠금·몬스터 도감·일일 챌린지

---

## 3. 에이전트 설계 (8개)

### Tier 1 — 아키텍처 가드 (1개)
| 에이전트 | 핵심 책임 |
|---------|----------|
| `arch-guardian` | 레이어 위반 / 직접 참조 / Find() / 하드코딩 / God Object 감지·거부 |

> rules.md + architecture.md 전체를 컨텍스트로 보유. 모든 Tier 2 작업의 선행 검토자.

### Tier 2 — 도메인 에이전트 (6개, 모듈 1:1)
| 에이전트 | 담당 모듈 | 핵심 책임 |
|---------|---------|----------|
| `board-agent` | Board/ | 매치 로직·GemSpawner·특수 보석·타일 타입 구현 |
| `combat-agent` | Combat/ | CombatManager·Entity·상태이상·스킬·모디파이어 |
| `roguelike-agent` | Roguelike/ | 유물·맵·런 흐름·직업·경제 시스템 |
| `ui-agent` | UI/ | HUD·팝업·툴팁·EventBus UI 구독 |
| `data-agent` | Data/ | SO 스키마·enum 설계·데이터 구조 (MonoBehaviour 금지 강제) |
| `balance-agent` | SO 수치 전반 | 밸런스 분석·플레이테스트 기반 SO 수치 제안 |

### Tier 3 — 크로스커팅 스페셜리스트 (1개)
| 에이전트 | 핵심 책임 |
|---------|----------|
| `eventbus-agent` | 모듈 간 이벤트 설계·연결 (Board↔Combat 경계 전담) |

---

## 4. 스킬 설계 (17개)

### 기능 추가
```
/new-feature     arch-guardian 검토 → 도메인 에이전트 설계 → 구현
/add-enemy       roguelike-agent + combat-agent 협력 → SO 생성
/add-relic       roguelike-agent 설계 → data-agent SO → eventbus-agent 연결
/add-skill       combat-agent 설계 → data-agent SO → eventbus-agent 연결
/add-modifier    combat-agent (모디파이어 시스템에 추가)
/add-tile        board-agent 설계 → 구현
/add-status      combat-agent 설계 → eventbus-agent 연결
```

### 버그 & 품질
```
/fix-bug         재현 → 도메인 에이전트 수정 → arch-guardian 검토
/review-arch     arch-guardian 전체 레이어 감사 (규칙 위반 스캔)
/eventbus-audit  eventbus-agent — 구독 누락·중복 감지
```

### 밸런스 & 콘텐츠
```
/balance-pass    balance-agent — SO 수치 전체 검토 + 조정 제안
/phase-check     Phase 전환 체크리스트 실행 (진입 조건 검증)
```

### 인프라 & 로컬라이제이션
```
/english-pass    UI 문자열 전체 스캔 → LocalizationManager.Get(key) 미사용 검출
/so-create       data-agent — SO 스키마 설계 → 파일 생성 가이드
/addressable-setup   Addressables 그룹 구성 가이드 (Phase 2 인프라)
```

### 워크플로
```
/ui-component    ui-agent — 새 UI 요소 설계 → EventBus 구독 패턴 제시
/session-start   현재 Phase / git status / 미결 항목 자동 브리핑
```

---

## 5. 훅 설계 (6개)

| 훅 | 트리거 | 감지 대상 |
|----|--------|----------|
| `check-monobehaviour` | pre-write | `Scripts/Data/` 내 MonoBehaviour 상속 |
| `check-find` | pre-write | `Find(` / `FindObjectOfType(` 런타임 호출 |
| `check-update-alloc` | pre-write | Update() 내 LINQ·string concat·`new` |
| `check-hardcode` | pre-write | 매직 넘버 (SO 필드 없이 float/int 리터럴) |
| `check-string-literal` | pre-write | UI 문자열 리터럴 (LocalizationManager 미사용) |
| `check-god-object` | pre-write | public 메서드 10개 초과 or public 필드 15개 초과 |

---

## 6. 규칙 설계 (Path-Scoped, 6개)

| 경로 | 강제 기준 |
|------|----------|
| `Scripts/Data/**` | MonoBehaviour 금지, SO/interface/enum 전용 |
| `Scripts/Board/**` | EventBus 통신만, CombatManager 직접참조 금지 |
| `Scripts/Combat/**` | EventBus 통신만, Board 직접참조 금지 |
| `Scripts/UI/**` | 게임 상태 소유 금지, LocalizationManager.Get() 강제 |
| `Scripts/Core/**` | Zero-allocation 핫패스, API 안정성 유지 |
| `ScriptableObjects/**` | 수치 원격 패치 전제 (Addressables 그룹 명시) |

---

## 7. 구현 로드맵

### Phase 0 — 설계 (현재)
- [x] 레퍼런스 분석 (CCGS)
- [x] 프로젝트 규모 기반 에이전트/스킬/훅/규칙 설계
- [ ] 피드백 반영 후 설계 확정

### Phase 1 — 핵심 구현 (다음)
- [ ] `arch-guardian` 에이전트 작성
- [ ] Tier 2 도메인 에이전트 6개 작성
- [ ] 핵심 스킬: /new-feature, /add-relic, /fix-bug, /review-arch
- [ ] 핵심 훅 3개: check-monobehaviour, check-find, check-update-alloc

### Phase 2 — 확장
- [ ] `eventbus-agent` 작성
- [ ] 나머지 스킬 및 훅 구현
- [ ] Path-scoped rules 설정

### Phase 3 — 포트폴리오 문서화
- [ ] `ai-collab-decisions.md` — AI와 함께한 주요 의사결정 로그
- [ ] README 섹션: "AI Collaboration Design"
- [ ] 에이전트 동작 예시 (스크린샷/GIF)

---

## 8. 포트폴리오 각도

**주장**: "49개짜리 범용 템플릿을 가져다 쓴 게 아니라,  
실제 출시 게임의 아키텍처·도메인·규칙에 맞춘 AI 협업 시스템을 직접 설계하고 운용했다."

**증거**:
- EventBus 제약을 AI가 자동 인식·강제하는 훅 동작 기록
- 실제 버그·기능 추가 시 에이전트 개입 의사결정 로그
- arch-guardian이 아키텍처 위반을 잡아낸 실제 케이스
- 게임 Phase 진행에 따라 에이전트/스킬이 진화한 커밋 히스토리

---

*작성: 2026-04-22 | 다음 단계: 설계 확정 후 Phase 1 구현*
