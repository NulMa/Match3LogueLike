# Match3 Roguelike — Claude Code 가이드

## 프로젝트 개요

Unity 6 (6000.3.8f1) + URP 2D 기반 모바일 매치3 로그라이크. Android 우선, 세로(Portrait) 고정.  
화면 하단 45%는 6×7 매치3 보드, 상단 45%는 전투 씬, 중간 10%는 스킬 게이지·콤보 UI.  
전체 문서: `documents/` — GDD, 개발 구조, asmdef, 스크립트 구조, BM

---

## 아키텍처 핵심 규칙

### 모듈 경계 (asmdef)

```
Match3.Data → Match3.Core → Match3.Board
                         → Match3.Combat
                         → Match3.Roguelike (Board + Combat 참조)
                         → Match3.Meta
                         → Match3.UI (전체 참조)
                         → Match3.Ads
```

- **Board ↔ Combat 직접 참조 금지** — `EventBus`(Core)로만 통신
- **게임로직 → UI 직접 호출 금지** — EventBus 이벤트로 알림, UI가 구독
- `Match3.Data`에는 `MonoBehaviour` 없음 — SO / interface / enum 전용

### EventBus

```csharp
EventBus.Emit(new GemMatchedEvent { Color = GemColor.Red, Count = 4 });
EventBus.Subscribe<GemMatchedEvent>(OnGemMatched);   // OnEnable
EventBus.Unsubscribe<GemMatchedEvent>(OnGemMatched); // OnDisable
```

### 데이터 우선순위

```
원격 JSON (CDN) > 로컬 캐시 (PlayerPrefs) > SO 기본값
```

SO는 로컬 기본값. `SOOverrideSystem`이 원격 JSON을 런타임에 적용.  
SO 에셋 파일 자체는 수정하지 않음 — 런타임 인스턴스만 오버라이드.

---

## 네이밍 규칙 (핵심 요약)

| 대상 | 규칙 | 예시 |
|------|------|------|
| 클래스 | PascalCase | `CombatManager` |
| 인터페이스 | `I` + PascalCase | `IDamageable` |
| 추상 클래스 | `Base` + PascalCase | `BaseEntity` |
| 메서드·프로퍼티 | PascalCase | `ApplyDamage()`, `CurrentHp` |
| private 필드 | `_camelCase` | `_currentHp` |
| bool | `Is/Has/Can` + PascalCase | `IsAlive`, `CanSwap` |
| 상수 | `UPPER_SNAKE` | `MAX_BOARD_SIZE` |
| 코루틴 | PascalCase + `Routine` | `SpawnGemRoutine()` |
| async 메서드 | PascalCase + `Async` | `FetchRemoteDataAsync()` |
| 이벤트 핸들러 | `On` + PascalCase | `OnGemMatched` |
| EventBus 구조체 | PascalCase + `Event` | `GemMatchedEvent` |
| SO 파일명 | `Type_Rarity_Name.asset` | `Relic_Common_FlameRing.asset` |
| 프리팹 | PascalCase | `Gem_Red.prefab` |
| 스프라이트 | `Category_Name_State` | `Gem_Red_Normal.png` |
| 오디오 | `Category_Name` | `SFX_GemMatch.wav` |
| 원격 JSON | `snake_case` | `enemy_data.json` |
| Addressables 키 | `Category/Name` | `"Enemies/Wolf"` |
| 네임스페이스 | 어셈블리명과 동일 | `namespace Match3.Combat` |
| 테스트 메서드 | `메서드_조건_기대결과` | `ApplyDamage_WithShield_ReducesShieldFirst` |

---

## 파일 위치

```
Scripts/Data/       — SO 정의, interface, enum
Scripts/Core/       — EventBus, GameManager, SceneLoader, ObjectPool
Scripts/Core/Remote/— RemoteDataService, SOOverrideSystem, LocalizationManager
Scripts/Board/      — BoardController, Gem, MatchFinder, GemSpawner
Scripts/Combat/     — CombatManager, StateMachine, Entity, Skill, StatusEffect
Scripts/Roguelike/  — RunManager, Map, Relic, Drop, Event, Shop
Scripts/Meta/       — MetaProgressManager, SaveManager, UnlockManager
Scripts/UI/         — Battle/, Map/, Menu/, Common/
Scripts/Ads/        — AdManager, Rewarded/Interstitial/BannerAdHandler
ScriptableObjects/  — 실제 SO 에셋 인스턴스 (GemColors/, Skills/, Relics/ 등)
```

---

## 하지 말아야 할 것

**참조·탐색**
- `Find()`, `FindObjectOfType()` 런타임 호출 금지 — 의존성 주입 또는 직접 직렬화
- Board / Combat 스크립트에서 UI 컴포넌트 직접 참조 금지

**성능**
- `Update()`에서 LINQ, string concat, `new` 할당 금지 — GC 스파이크 원인
- Gem, 파티클, 데미지 텍스트는 반드시 ObjectPool 사용

**데이터**
- 수치·텍스트를 코드에 하드코딩 금지 (수치 → SO, 텍스트 → LocalizationManager)
- UI에 문자열 리터럴 직접 작성 금지 — `LocalizationManager.Get(key)` 경유
- SO 에셋을 런타임에 `SaveAssets()` 또는 직접 수정 금지 — 인스턴스 오버라이드만

**광고**
- 전투 씬 진입 중 배너 광고 활성화 금지
- 보상형 광고 버튼은 항상 선택형 — 강제 노출 금지

**원격 데이터**
- 원격 fetch 실패 시 예외 던지지 말고 로컬 캐시 → SO 기본값 순으로 폴백
- 원격 데이터 없이도 게임이 완전히 동작해야 함 (오프라인 플레이 보장)

---

## 전투 상태머신

```
PlayerInputState → MatchResolveState → PoisonTickState → EnemyTurnState → CombatResultState
```

`Scripts/Combat/CombatStateMachine.cs` — `IState` 구현체 패턴.

---

## 부트 초기화 순서 (Boot.unity)

```
1. Firebase 초기화
2. Remote Config fetch
3. Addressables 카탈로그 갱신
4. 원격 JSON fetch → SOOverrideSystem 적용
5. LocalizationManager 초기화
6. MainMenu 씬 전환
```

Boot 씬에서만 원격 초기화 수행. 다른 씬에서 직접 fetch 금지.

---

## 광고 노출 시점

| 광고 | 허용 시점 |
|------|-----------|
| 보상형 | 런 실패(부활), 상점 방문, 스테이지 클리어, 메인메뉴 일일보상 |
| 전면 | 런 종료 → 메뉴 전환 시 (3런에 1회, 최소 5분 간격) |
| 배너 | 메인메뉴·맵 화면만. 전투 씬 진입 시 즉시 Hide |

---

## 개발 단계

- [ ] Phase 0 (4주): 매치3 보드 + 기초 전투 프로토타입
- [ ] Phase 1 (6주): 로그라이크 코어 루프 + 세이브
- [ ] Phase 2 (6주): 콘텐츠 + Addressables + AdMob
- [ ] Phase 3 (4주): 폴리시 + 출시
