# Match3 Roguelike — Claude Code 가이드

Unity 6 (6000.3.8f1) + URP 2D, Android 우선, 세로(Portrait).  
5×7 매치3(하단 45%) + 전투(상단 45%) + 스킬 게이지(중간 10%).

## 문서 목차

| 내용 | 경로 |
|------|------|
| 아키텍처·EventBus·데이터 우선순위·부트 순서 | `documents/dev/architecture.md` |
| 네이밍 컨벤션 | `documents/dev/naming.md` |
| 금지 사항·안티패턴·커밋 규칙·검증 원칙 | `documents/dev/rules.md` |
| 개발 계획 (Phase 0~3) | `documents/dev/dev-plan.md` |
| 기획 문서 | `documents/planning/` |
| 모듈별 규칙 | `Assets/_Project/Scripts/*/CLAUDE.md` |

## 아키텍처 (핵심만)

```
Match3.Data → Match3.Core → Match3.Board / Combat / Roguelike / Meta / UI / Ads
```

- Board ↔ Combat: EventBus만. 직접 참조 금지.
- 게임로직 → UI: EventBus로만 알림.
- `Match3.Data`: MonoBehaviour 금지, SO·interface·enum 전용.

## 절대 금지

- `Find()` / `FindObjectOfType()` 런타임 호출
- `Update()`에서 LINQ·string concat·`new` 할당
- 수치 하드코딩 → SO, UI 문자열 리터럴 → `LocalizationManager.Get(key)`
