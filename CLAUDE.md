# Match3 Roguelike — Claude Code 가이드

## 프로젝트

Unity 6 (6000.3.8f1) + URP 2D, Android 우선, 세로(Portrait) 고정.  
5×7 매치3 보드(하단 45%) + 전투(상단 45%) + 스킬 게이지(중간 10%).

- 기획 문서: `documents/planning/`
- 개발 참조: `documents/dev/`
- 모듈 규칙: 각 `Scripts/*/CLAUDE.md`

---

## 아키텍처

```
Match3.Data → Match3.Core → Match3.Board
                          → Match3.Combat
                          → Match3.Roguelike
                          → Match3.Meta
                          → Match3.UI
                          → Match3.Ads
```

- Board ↔ Combat 직접 참조 금지 — EventBus만
- 게임로직 → UI 직접 호출 금지 — EventBus로 알림
- `Match3.Data`: MonoBehaviour 없음, SO·interface·enum 전용

### EventBus

```csharp
EventBus.Emit(new GemMatchedEvent { Color = GemColor.Red, Count = 4 });
EventBus.Subscribe<GemMatchedEvent>(OnGemMatched);   // OnEnable
EventBus.Unsubscribe<GemMatchedEvent>(OnGemMatched); // OnDisable
```

### 데이터 우선순위

```
원격 JSON > 로컬 캐시 > SO 기본값
```

SO 에셋 파일 직접 수정 금지 — 런타임 인스턴스 오버라이드만.

---

## 네이밍

| 대상 | 규칙 | 예시 |
|------|------|------|
| 클래스·메서드·프로퍼티 | PascalCase | `CombatManager` |
| 인터페이스 | `I` + PascalCase | `IDamageable` |
| 추상 클래스 | `Base` + PascalCase | `BaseEntity` |
| private 필드 | `_camelCase` | `_currentHp` |
| bool | `Is/Has/Can` + PascalCase | `IsAlive` |
| 상수 | `UPPER_SNAKE` | `MAX_BOARD_SIZE` |
| 코루틴 | + `Routine` suffix | `SpawnGemRoutine()` |
| async | + `Async` suffix | `FetchRemoteDataAsync()` |
| 이벤트 핸들러 | `On` + PascalCase | `OnGemMatched` |
| SO 파일 | `Type_Rarity_Name.asset` | `Relic_Common_FlameRing.asset` |
| 브랜치 | `type/kebab-case` | `feature/board-controller` |
| 커밋 | `type: 설명` | `feat: GemSpawner 가중치 풀 구현` |

---

## 금지 사항

**참조**
- `Find()`, `FindObjectOfType()` 런타임 호출 금지
- Board/Combat에서 UI 직접 참조 금지

**성능**
- `Update()`에서 LINQ·string concat·`new` 할당 금지
- Gem·파티클·데미지텍스트 반드시 ObjectPool

**데이터**
- 수치 하드코딩 금지 → SO
- UI 문자열 리터럴 금지 → `LocalizationManager.Get(key)`
- 원격 fetch 실패 시 예외 금지 → 폴백 처리

**광고**
- 전투 씬 중 배너 활성화 금지
- 보상형 광고 강제 노출 금지

---

## 설계 안티패턴

- **God Object**: public 메서드 10개·필드 15개 초과 시 분리
- **Manager 남용**: 씬·화면 단위로 분리 (`BattleUIController` 등)
- **상속 3단계 이상**: 컴포넌트 방식으로 대체
- **static 남용**: 전역 유틸리티에만 (`EventBus`, `ObjectPool`)

---

## 커밋·브랜치

- 한 커밋 = 한 가지 이유
- `feature/*` 브랜치 3일 이상 develop과 멀어지면 rebase
- develop은 항상 컴파일·실행 가능 상태
- develop → main: Phase 완료 + 플레이테스트 통과 후만

---

## 부트 초기화 순서

```
Firebase → Remote Config → Addressables → SOOverride → Localization → MainMenu
```

Boot 씬에서만 원격 초기화 수행.

---

## 검증 원칙

복잡도 높은 작업(교착 감지, 상태머신, 저장 직렬화, EventBus 구독 흐름 등)은 구현 후 반례 검토 1회 수행.
단순 보일러플레이트·SO 스키마·이벤트 구조체는 생략.
