# 개발 구조 문서

## 1. 기술 스택

| 항목 | 선택 | 이유 |
|------|------|------|
| 엔진 | Unity 6 (6000.3.8f1) | 모바일 최적화, Render Graph, 최신 Addressables |
| 언어 | C# | Unity 기본 |
| 렌더링 | URP (2D) | 경량, 세이더 확장 쉬움 |
| UI | uGUI | 게임플레이·메뉴 통일 |
| 에셋 관리 | Unity Addressables | 무빌드 패치, 리소스 번들링 |
| 번역 | Unity Localization Package + Addressables | 런타임 언어 전환, 무빌드 갱신 |
| 광고 SDK | Google AdMob (Unity Plugin) | 점유율 1위, 미디에이션 지원 |
| 분석 | Firebase Analytics | 무료, Unity SDK 완비 |
| 원격 설정 | Firebase Remote Config | 기능 플래그, 단순 수치 |
| 저장 | PlayerPrefs (로컬) → 장기적으로 Firebase Firestore | 초기 빠른 개발 우선 |
| CDN | Firebase Storage (or AWS S3) | Addressables 번들, 원격 JSON 호스팅 |
| 빌드 CI | GitHub Actions + Unity Cloud Build | 자동화 |

---

## 2. 외부 라이브러리

### 채택 목록

| 라이브러리 | 버전 | 라이선스 | 도입 시점 | 용도 |
|-----------|------|----------|-----------|------|
| **LitMotion** | 2.x | MIT | Phase 0 | 젬/UI 애니메이션 (zero-allocation tween) |
| **UniTask** | 2.x | MIT | Phase 0 | async/await — Addressables 로드, Remote fetch |
| **UnityHFSM** | 2.x | MIT | Phase 0 | 전투 상태 머신 (PlayerInput→EnemyTurn→Result) |
| **Tri-Inspector** | 3.x | MIT | Phase 0 | SO 에디터 인스펙터 편집 도우미 |
| **Newtonsoft JSON** | Unity 패키지 | MIT | Phase 0 | 세이브 직렬화, 원격 JSON 파싱 |

### 설치 방법 (Package Manager → Add by git URL)

```
# LitMotion
https://github.com/AnnulusGames/LitMotion.git?path=src/LitMotion/Assets/LitMotion

# UniTask
https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask

# UnityHFSM
https://github.com/Inspiaaa/UnityHFSM.git

# Tri-Inspector
https://github.com/codewriter-packages/Tri-Inspector.git
```

```json
// Packages/manifest.json — Newtonsoft JSON (공식 Unity 배포판)
"com.unity.nuget.newtonsoft-json": "3.2.1"
```

### 미사용 / 대체 결정 이력

| 제외 라이브러리 | 대체 | 이유 |
|----------------|------|------|
| NaughtyAttributes | Tri-Inspector | Unity 6에서 ShowIf/ReadOnly 등 주요 기능 파손 (issue #392) |
| uPools | `Unity.ObjectPool<T>` (내장) | 2024년 4월 이후 유지보수 중단 |
| OdinSerializer | Newtonsoft JSON | 초기 복잡도 대비 과도한 의존성, 추후 필요 시 재검토 |
| CarterGames AudioManager | 미정 (보류) | Unity 6 호환 미확인, Phase 1 이후 재평가 |

### 사용 주의사항

- LitMotion: `LMotion.Create().Bind()` 패턴. `MonoBehaviour` 수명에 맞춰 `.AddTo(this)` 필수.
- UniTask: `using Cysharp.Threading.Tasks;`. `CancellationToken`은 반드시 `OnDestroy`에서 취소.
- UnityHFSM: `StateMachine<State, Event>` 타입 파라미터에 enum 사용 권장.
- Newtonsoft JSON: `JsonConvert.SerializeObject` / `DeserializeObject` 만 사용. LINQ to JSON(`JObject`/`JArray`)·Schema·Bson은 사용하지 않음. `[JsonIgnore]` / `[JsonProperty]` 어트리뷰트로 SO 레퍼런스 직렬화 방지.

---

## 4. 폴더 구조

```
Assets/
├── _Project/
│   ├── Scripts/
│   │   ├── Core/               # GameManager, SceneLoader, EventBus, ObjectPool
│   │   ├── Data/               # SO 정의, 인터페이스, 열거형
│   │   ├── Board/              # 매치3 보드 로직
│   │   │   └── SpecialGem/
│   │   ├── Combat/             # 전투 시스템
│   │   │   ├── Entity/
│   │   │   ├── Skill/
│   │   │   ├── States/
│   │   │   └── StatusEffect/
│   │   ├── Roguelike/          # 로그라이크 레이어
│   │   │   ├── Drop/
│   │   │   ├── Event/
│   │   │   ├── Map/
│   │   │   ├── Relic/
│   │   │   └── Shop/
│   │   ├── Remote/             # 무빌드 패치 레이어 ★
│   │   │   ├── RemoteDataService.cs
│   │   │   ├── RemoteConfigService.cs
│   │   │   ├── AddressablesLoader.cs
│   │   │   ├── SOOverrideSystem.cs
│   │   │   └── LocalizationManager.cs
│   │   ├── Meta/
│   │   ├── UI/
│   │   │   ├── Battle/
│   │   │   ├── Map/
│   │   │   ├── Menu/
│   │   │   └── Common/
│   │   └── Ads/
│   ├── ScriptableObjects/
│   │   ├── GemColors/
│   │   ├── Skills/
│   │   ├── Relics/
│   │   ├── Enemies/
│   │   ├── Acts/
│   │   └── Events/
│   ├── Prefabs/
│   │   ├── Gems/
│   │   ├── Enemies/
│   │   ├── UI/
│   │   └── Effects/
│   ├── Scenes/
│   │   ├── Boot.unity          # 초기화·원격 데이터 로드 전용
│   │   ├── MainMenu.unity
│   │   ├── MapScreen.unity
│   │   └── BattleScreen.unity
│   ├── Addressables/           # Addressables 그룹 설정
│   │   ├── Local/              # 기본 번들 (앱 내 포함)
│   │   └── Remote/             # CDN 배포 번들
│   ├── Localization/           # Unity Localization 테이블
│   ├── Sprites/
│   ├── Animations/
│   └── Audio/
├── Plugins/                    # AdMob, Firebase SDK
└── StreamingAssets/
```

---

## 5. 무빌드 패치 파이프라인

### 패치 가능 범위

| 대상 | 방식 | 비고 |
|------|------|------|
| 번역 텍스트 | Addressables Remote Group | 언어 테이블 전체 교체 가능 |
| 밸런스 수치 | 원격 JSON → SO 오버라이드 | 적 HP, 스킬 비용, 유물 효과 |
| 이벤트 콘텐츠 | 원격 JSON | 이벤트 텍스트·선택지 |
| 이미지·사운드·프리팹 | Addressables Remote Group | 신규 에셋 배포 |
| 기능 플래그·광고 설정 | Firebase Remote Config | ON/OFF, 광고 빈도 등 |
| C# 코드 | ❌ 불가 | 스토어 업데이트 필요 |

### Boot 씬 초기화 순서

```
Boot.unity 진입
  1. Firebase 초기화
  2. Remote Config fetch  → 기능 플래그·광고 설정 캐시
  3. Addressables 카탈로그 갱신 체크 → 변경 번들 다운로드
  4. 원격 JSON fetch      → SOOverrideSystem 적용
  5. Localization 초기화  → 시스템 언어 감지 후 테이블 로드
  6. MainMenu 씬 전환
```

### Addressables 그룹 전략

| 그룹 | 위치 | 내용 |
|------|------|------|
| `Default-Local` | 앱 내 | 필수 에셋 (UI, 기본 젬, Boot 리소스) |
| `Content-Remote` | CDN | 적 스프라이트, 보스 에셋, 이펙트 |
| `Localization-Remote` | CDN | 언어별 텍스트 테이블 |
| `Balance-Remote` | CDN | 밸런스 JSON (enemy_data.json, skill_data.json 등) |

### 원격 JSON 구조 예시

```json
// balance/enemy_data.json
{
  "version": "1.0.3",
  "enemies": [
    { "id": "Enemy_Wolf", "baseHp": 80, "goldDrop": 12 },
    { "id": "Enemy_Elite_Shaman", "baseHp": 200, "goldDrop": 30 }
  ]
}
```

`SOOverrideSystem`이 id로 SO를 찾아 런타임에 수치를 덮어씀. SO 에셋 자체는 변경되지 않음.

---

## 6. 아키텍처 원칙

### EventBus
Board ↔ Combat 직접 참조 금지. `EventBus`(Core)를 통해서만 통신.

### SO 데이터 주도 설계
밸런스 수치는 SO에 작성, 코드 하드코딩 금지.
원격 JSON이 있으면 런타임에 SO 값을 오버라이드 — SO가 로컬 기본값, JSON이 최신값.

### State Machine (전투)
```
PlayerInput → MatchResolve → PoisonTick → EnemyTurn → CombatResult
```

### Object Pooling
Gem, 파티클, 데미지 텍스트 전부 풀링.

---

## 7. 씬 구조 (BattleScreen)

```
BattleScreen
├── CombatArea (상단 45%)
│   ├── EnemyHUD          # HP바, 카운트다운, 행동 아이콘
│   └── PlayerHUD         # HP바, 방어막, 버프 아이콘
├── TransitionBar (10%)
│   ├── GaugeBar          # 스킬 게이지 (공유)
│   ├── QuickSkillSlots   # 퀵슬롯 3~4개
│   ├── DeckOpenButton    # 전체 덱 팝업 열기
│   └── ComboCounter
└── BoardArea (하단 45%)
    ├── BoardGrid (5×7)
    └── GemPool
```

---

## 8. 개발 단계

### Phase 0 — 프로토타입 (4주)
- [ ] 기본 매치3 보드 (스왑, 매치, 낙하, 교착 셔플)
- [ ] 보석 색 → 전투 수치 연결
- [ ] 적 1종, 턴 카운트다운
- [ ] 씬 레이아웃 확정

### Phase 1 — 코어 루프 (6주)
- [ ] 로그라이크 맵 / 노드
- [ ] 직업 1종 + 스킬·유물 시스템
- [ ] 보스 1종 (Act 1)
- [ ] 기본 UI / 사운드
- [ ] 세이브 (노드 단위)

### Phase 2 — 콘텐츠 & 수익화 (6주)
- [ ] Act 1~3 완성 (적 20종 이상)
- [ ] 특수 타일 (폭탄, 무지개, 적 개입 타일)
- [ ] Addressables + CDN 연동
- [ ] 번역 파이프라인 (Unity Localization)
- [ ] AdMob 통합 / IAP
- [ ] 메타 성장 (성좌)

### Phase 3 — 폴리시 & 출시 (4주)
- [ ] 일일 챌린지 / 랭킹
- [ ] 밸런스 조정 (원격 JSON 핫픽스 활용)
- [ ] 스토어 등록 (Google Play, App Store)
- [ ] 소프트 런치 → 글로벌 출시

---

## 9. 네이밍 컨벤션

### C# 코드

| 대상 | 규칙 | 예시 |
|------|------|------|
| 클래스 | PascalCase | `CombatManager` |
| 인터페이스 | `I` + PascalCase | `IDamageable`, `IPoolable` |
| 추상 클래스 | `Base` + PascalCase | `BaseEntity`, `BaseSkillEffect` |
| 열거형 | PascalCase | `GemColor`, `RelicRarity` |
| 열거형 값 | PascalCase | `GemColor.Red` |
| 메서드 | PascalCase | `ApplyDamage()`, `OnGemMatched()` |
| 코루틴 | PascalCase + `Routine` suffix | `SpawnGemRoutine()` |
| async 메서드 | PascalCase + `Async` suffix | `FetchRemoteDataAsync()` |
| 프로퍼티 | PascalCase | `CurrentHp`, `IsAlive` |
| private 필드 | `_camelCase` | `_currentHp`, `_gemPool` |
| public 필드 (비권장) | PascalCase | `MaxHp` |
| 상수 | `UPPER_SNAKE_CASE` | `MAX_BOARD_SIZE`, `BASE_GAUGE` |
| static readonly | PascalCase | `DefaultWeaponData` |
| 이벤트 (C# event) | PascalCase | `OnDamaged`, `OnRunEnd` |
| 이벤트 핸들러 | `On` + PascalCase | `OnGemMatched`, `OnEnemyDied` |
| UnityEvent 필드 | `on` + PascalCase | `onDamaged` |
| bool 변수·프로퍼티 | `Is/Has/Can` + PascalCase | `IsAlive`, `HasShield`, `CanSwap` |
| 네임스페이스 | 어셈블리명과 일치 | `namespace Match3.Combat` |
| 제네릭 타입 파라미터 | `T` 또는 의미 있는 단일 대문자 | `ObjectPool<T>`, `EventBus<TEvent>` |

**유니티 MonoBehaviour 메서드 작성 순서**
```
// 1. Unity 라이프사이클
Awake → OnEnable → Start → Update → LateUpdate → OnDisable → OnDestroy

// 2. 공개 메서드
// 3. 이벤트 핸들러 (On~)
// 4. private 메서드
// 5. Coroutine
```

### 파일명

| 대상 | 규칙 | 예시 |
|------|------|------|
| C# 스크립트 | PascalCase, 클래스명과 동일 | `CombatManager.cs` |
| SO 에셋 | `Type_Rarity_Name` | `Relic_Common_FlameRing.asset` |
| SO 에셋 (색) | `GemColor_Color` | `GemColor_Red.asset` |
| 씬 | PascalCase | `BattleScreen.unity` |
| 프리팹 | PascalCase | `Gem_Red.prefab`, `Enemy_Wolf.prefab` |
| 스프라이트 | `Category_Name_State` | `Gem_Red_Normal.png`, `Enemy_Wolf_Idle.png` |
| 애니메이션 클립 | `Subject_Action` | `Gem_Spawn.anim`, `Enemy_Wolf_Attack.anim` |
| 오디오 | `Category_Name` | `SFX_GemMatch.wav`, `BGM_Act1.ogg` |
| 원격 JSON | `snake_case` | `enemy_data.json`, `skill_data.json` |
| Addressables 키 | `Category/Name` | `"Enemies/Wolf"`, `"Skills/FireBlast"` |

### 폴더명

| 규칙 | 예시 |
|------|------|
| PascalCase | `Scripts/`, `Prefabs/`, `SpecialGem/` |
| 복수형 사용 | `Enemies/`, `Skills/`, `Relics/` |
| `_` prefix는 `_Project/` 최상위에만 | `Assets/_Project/` |

### 이벤트 구조체 (EventBus)

```csharp
// 파일명: [Name]Event.cs
// 구조체 이름: [Name]Event
public struct GemMatchedEvent   // ✅
public struct OnGemMatch        // ❌ On prefix는 핸들러에만
```

### 테스트

```csharp
// 파일명: [ClassName]Tests.cs
// 메서드명: [메서드명]_[조건]_[기대결과]
public void ApplyDamage_WithShield_ReducesShieldFirst()  // ✅
public void TestDamage()                                  // ❌
```

---

## 10. 브랜치 전략 & 네이밍 컨벤션

### 브랜치 구조

```
main
└── develop
    ├── feature/board-controller
    ├── feature/combat-state-machine
    ├── fix/gem-deadlock-shuffle
    └── docs/update-game-design
```

| 브랜치 | 역할 | 머지 대상 |
|--------|------|-----------|
| `main` | 배포 브랜치 — Phase 완료 시에만 머지 | — |
| `develop` | 통합 개발 브랜치 — 항상 동작하는 상태 유지 | `main` |
| `feature/*` | 기능 단위 개발 | `develop` |
| `fix/*` | 버그 수정 | `develop` |
| `hotfix/*` | main 긴급 수정 (배포 후) | `main` + `develop` |
| `docs/*` | 문서 작업만 | `develop` |
| `test/*` | 실험적 시도, 머지 보장 없음 | `develop` |

### 브랜치 네이밍 규칙

```
{type}/{kebab-case-설명}
```

- 소문자 + 하이픈(`-`) 구분, 언더스코어 금지
- 최대 40자 이내
- 이슈 번호 있으면 prefix로 추가 (`feature/12-board-controller`)

**예시**

```
feature/board-controller        ✅
feature/combat-state-machine    ✅
feature/gemspawner-weight-pool  ✅
fix/gem-swap-revert-bug         ✅
fix/shield-overflow-damage      ✅
hotfix/crash-on-deadlock        ✅
docs/update-gdd-act-structure   ✅
test/fever-mode-prototype       ✅

feature/BoardController         ❌  (대문자)
feature/board_controller        ❌  (언더스코어)
feature/update                  ❌  (너무 모호)
fix                             ❌  (설명 없음)
```

### 커밋 메시지 규칙

```
{type}: {설명} (50자 이내)
```

| type | 용도 |
|------|------|
| `feat` | 새 기능 |
| `fix` | 버그 수정 |
| `refactor` | 동작 변경 없는 코드 개선 |
| `docs` | 문서 작업 |
| `test` | 테스트 추가·수정 |
| `chore` | 빌드·설정·패키지 |
| `perf` | 성능 개선 |

**예시**

```
feat: GemSpawner 가중치 풀 스폰 구현
fix: 교착 상태 셔플 후 콤보 카운터 초기화 누락
refactor: CombatStateMachine IState 인터페이스 분리
docs: GDD 스킬 게이지 구조 항목 추가
chore: Match3.Board asmdef 의존성 수정
```

### PR 규칙

- `feature/*` → `develop`: PR 필수, 셀프 리뷰 후 머지
- `develop` → `main`: Phase 완료 시점에만, 플레이테스트 체크리스트 통과 후
