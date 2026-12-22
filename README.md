# Match3LogueLike

세로 화면 매치3 퍼즐(하단)이 상단 전투에 실시간으로 반영되는 **매치3 × 로그라이크** 모바일 게임입니다. 현재 개발 중입니다.

**▶ 플레이 영상: https://youtu.be/mGgBsoj-2JA**

- 엔진: Unity 6 (6000.3.8f1) · URP 2D
- 플랫폼: Android 우선 · 세로 화면
- 솔로 개발

## 게임 구조

```
┌─────────────┐
│   전투 45%   │  적 HP·행동 카운트다운, 플레이어 HP·방어막
├─────────────┤
│ 스킬 게이지 10% │  공유 게이지 + 퀵슬롯
├─────────────┤
│ 5×7 보드 45% │  6색 보석 매치 → 전투 수치로 변환
└─────────────┘
```

- **보드**: 5×7 그리드, 스왑·매치·낙하 보충, 교착 감지 후 자동 셔플, 특수 보석(폭탄·가로/세로·무지개)
- **전투**: 보석 색별 효과, 콤보 배율, 독, 적 행동 카운트다운
- **로그라이크**: 시드 기반 3막 맵(전투·엘리트·이벤트·상점·휴식·보스), 스킬과 모디파이어 빌드, 노드 단위 자동 저장

## AI 협업을 위한 설계

AI에게 구현을 맡기기 전에 AI가 스스로 판단할 수 있는 맥락부터 문서화했습니다.

- [`CLAUDE.md`](CLAUDE.md), [`AGENTS.md`](AGENTS.md), 모듈별 `CLAUDE.md`에 아키텍처·금지 사항·네이밍을 명시
- 모듈마다 asmdef로 분리하고 **Board ↔ Combat은 EventBus로만** 통신
  ```
  Match3.Data → Match3.Core → Match3.Board / Combat / Roguelike / Meta / UI / Ads
  ```
- `.claude/agents/`: 레이어별 서브에이전트 (board, combat, roguelike, ui, arch-guardian 등)
- `.claude/hooks/arch-check.js`: 레이어 간 금지된 참조를 자동 검사
- EditMode·PlayMode 테스트 (`Assets/Tests/`)

## 문서

| 경로 | 내용 |
|---|---|
| [`documents/planning/game-design.md`](documents/planning/game-design.md) | GDD: 보드 규칙, 전투, 로그라이크 구조 |
| [`documents/dev/dev-plan.md`](documents/dev/dev-plan.md) | Phase 0~3 개발 계획 |
| [`documents/dev/architecture.md`](documents/dev/architecture.md) | 아키텍처·EventBus·부트 순서 |
| [`documents/dev/rules.md`](documents/dev/rules.md) | 금지 사항·커밋 규칙 |
| [`documents/dev/naming.md`](documents/dev/naming.md) | 네이밍 컨벤션 |
