# Assembly Definition 구조

## 의존성 그래프

```
Match3.Data
    │
    ▼
Match3.Core
    │
    ├──────────────┐
    ▼              ▼
Match3.Board   Match3.Combat
    │              │
    └──────┬───────┘
           ▼
      Match3.Roguelike ◄── Match3.Meta (독립)
           │
           ▼
        Match3.UI
        Match3.Ads ◄── Match3.Core (직접)
```

## 어셈블리 목록

| 어셈블리 | 경로 | 참조 | 역할 |
|----------|------|------|------|
| `Match3.Data` | `Scripts/Data/` | (없음) | ScriptableObject 정의, 공용 인터페이스, 열거형 |
| `Match3.Core` | `Scripts/Core/` | Data | EventBus, GameManager, SceneLoader, ObjectPool |
| `Match3.Board` | `Scripts/Board/` | Core, Data | 보드 그리드, 매치 로직, 젬 오브젝트 |
| `Match3.Combat` | `Scripts/Combat/` | Core, Data | 전투 상태머신, 엔티티(플레이어/적), 스킬, 상태이상 |
| `Match3.Roguelike` | `Scripts/Roguelike/` | Core, Board, Combat, Data | 런 관리, 맵, 유물, 덱 |
| `Match3.Meta` | `Scripts/Meta/` | Core, Data | 메타 성장, 잠금해제, 저장/불러오기 |
| `Match3.UI` | `Scripts/UI/` | 전체 | 모든 화면 UI 컨트롤러 |
| `Match3.Ads` | `Scripts/Ads/` | Core | AdMob 래퍼, 광고 노출 조율 |

### 테스트 어셈블리

| 어셈블리 | 경로 | 용도 |
|----------|------|------|
| `Match3.Tests.EditMode` | `Tests/EditMode/` | 매치 로직, 데미지 계산 등 순수 단위 테스트 |
| `Match3.Tests.PlayMode` | `Tests/PlayMode/` | 씬 로드, 전투 흐름 통합 테스트 |

## 규칙

1. **Data에는 MonoBehaviour 없음** — SO, 인터페이스, enum만
2. **Board ↔ Combat 직접 참조 금지** — EventBus(`Match3.Core`)를 통해서만 통신
3. **UI는 단방향** — UI → 게임로직 호출 가능, 게임로직 → UI 직접 호출 금지 (이벤트로 알림)
4. **Ads는 Core만 참조** — 광고 노출 타이밍은 `EventBus` 이벤트로 수신
5. **autoReferenced = false** — 모든 어셈블리는 명시적 참조만 허용

## 외부 SDK 추가 시

AdMob, Firebase 등 `Plugins/` 하위 SDK는 별도 asmdef를 갖거나 `precompiledReferences`로 참조.

```json
// Match3.Ads.asmdef 에 추가 예시
"overrideReferences": true,
"precompiledReferences": [
    "GoogleMobileAds.dll"
]
```
