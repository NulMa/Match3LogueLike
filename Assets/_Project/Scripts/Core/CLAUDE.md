# Match3.Core

**역할**: 전역 인프라. 게임 로직 없음, 시스템 간 통신·생명주기·풀링만 담당.

## 핵심 클래스
| 클래스 | 역할 |
|--------|------|
| `EventBus` | 제네릭 pub/sub. Board↔Combat 유일한 통신 수단 |
| `GameManager` | 씬 전환 조율, 싱글턴 |
| `ObjectPool<T>` | Gem·파티클·데미지텍스트 풀링 |
| `SceneLoader` | 비동기 씬 전환 |

## Remote/ 서브폴더
부트 씬에서만 실행. 다른 씬에서 직접 fetch 금지.
```
RemoteDataService   → 원격 JSON fetch + 캐시
SOOverrideSystem    → JSON → SO 런타임 오버라이드
LocalizationManager → 번역 테이블 로드
RemoteConfigService → Firebase Remote Config 래퍼
```

## EventBus 사용 규칙
```csharp
// OnEnable에서 구독, OnDisable에서 반드시 해제
EventBus.Subscribe<GemMatchedEvent>(OnGemMatched);
EventBus.Unsubscribe<GemMatchedEvent>(OnGemMatched);
```
구독 해제 누락 = 메모리 누수 + 씬 재로드 후 중복 호출.

## 이 어셈블리에 게임 로직 추가 금지
Core가 비대해지면 God Object. 로직은 해당 도메인 어셈블리로.
