# Claude Code 훅 & AI 협업 구조 가이드

## 개요

이 프로젝트는 Claude Code의 PreToolUse 훅을 활용해 아키텍처 위반을 실시간 차단한다.
Claude가 파일을 쓰거나 수정하기 **전** `arch-check.js`가 실행되어, 규칙 위반이 감지되면 편집 자체를 막는다.

---

## 훅 구조

```
~/.claude/settings.json          ← 글로벌 설정 (훅 등록 위치)
.claude/hooks/arch-check.js      ← 실제 검사 로직
```

### 왜 글로벌 settings에 등록하나?

프로젝트 `.claude/settings.json`에 훅을 넣으면 `/hooks` 다이얼로그에 표시되지 않고 실제로도 발동하지 않는 버그가 있음(확인: 2026-04-22).  
→ `~/.claude/settings.json`에 등록해야 정상 작동.

### 훅 명령어 (Windows)

```json
"command": "\"/c/Program Files/nodejs/node\" \"/c/Users/NullMa/Match3LogueLike/.claude/hooks/arch-check.js\""
```

**주의사항**:
- `"shell": "powershell"` 사용 불가 — `pwsh`(PowerShell Core) 미설치
- bash 기본값 사용, node **절대경로** 필수 (node만 쓰면 bash PATH 미인식)
- `"Write|Edit"` 단일 매처 미작동 → `"Write"` / `"Edit"` 분리 등록

### 차단 메커니즘

```
exit code 2 + stderr 메시지 → Claude Code가 툴 호출 차단
exit code 0                 → 통과
```

---

## 현재 검사 항목 (arch-check.js)

검사는 `.cs` 파일에만 적용됨.

| # | 규칙 | 대상 | 심각도 |
|---|------|------|--------|
| 1 | MonoBehaviour 상속 금지 | `Scripts/Data/**` | 🚨 차단 |
| 2 | Find 계열 런타임 호출 금지 | 전체 | 🚨 차단 |
| 3 | Update 내 LINQ 사용 금지 | 전체 | ⚠️ 경고 |
| 4 | UI 문자열 리터럴 금지 | `Scripts/UI/**` | ⚠️ 경고 |
| 5 | Board → Combat 직접 참조 금지 | `Scripts/Board/**` | 🚨 차단 |
| 6 | Combat → Board 직접 참조 금지 | `Scripts/Combat/**` | 🚨 차단 |

---

## 새 검사 항목 추가 방법

`arch-check.js`의 `warnings` 배열에 push한다.

```js
// 예: Roguelike에서 UI 직접 참조 금지
if (filePath.includes('Scripts/Roguelike') && /using\s+Match3\.UI\b/.test(content)) {
  warnings.push('🚨 [arch] Roguelike에서 UI 직접 참조 금지 → EventBus 사용');
}
```

---

## AI 협업 구조 현황

### 에이전트 (`.claude/agents/`)

| 에이전트 | 역할 |
|----------|------|
| `arch-guardian` | 아키텍처 수호자. 코드 변경 전 레이어 위반 검출 |
| `board-agent` | Board 모듈 전담 |
| `combat-agent` | Combat 모듈 전담 |
| `data-agent` | Data 레이어 전담 |
| `ui-agent` | UI 모듈 전담 |
| `roguelike-agent` | 유물/맵/런 전담 |
| `balance-agent` | 밸런스 수치 분석 |
| `eventbus-agent` | EventBus 설계·연결 |

### 스킬

| 스킬 | 기능 |
|------|------|
| `update-config` | settings.json 수정 |
| `simplify` | 코드 품질 개선 |
| `fewer-permission-prompts` | 권한 프롬프트 최소화 |
| `context-mode` | 컨텍스트 절약 모드 |

### 훅 (자동 실행)

| 이벤트 | 훅 | 역할 |
|--------|-----|------|
| `PreToolUse(Edit)` | `arch-check.js` | 아키텍처 위반 차단 |
| `PreToolUse(Write)` | `arch-check.js` | 아키텍처 위반 차단 |
| `PreToolUse(Read)` | context-mode 플러그인 | 컨텍스트 절약 가이드 |

---

## 트러블슈팅 기록

| 증상 | 원인 | 해결 |
|------|------|------|
| 훅 등록해도 발동 안 됨 | 프로젝트 settings.json 훅 버그 | 글로벌 settings로 이동 |
| powershell 훅 발동 안 됨 | pwsh 미설치 | bash + node 절대경로 |
| Write\|Edit 매처 미인식 | 파이프 매처 버그 | Write / Edit 분리 등록 |
| Update 한 줄이면 LINQ 미감지 | 정규식 한계 | 브레이스 카운팅 방식으로 교체 |
| md 파일도 훅 차단 | 확장자 미체크 | .cs 파일만 검사하도록 수정 |
