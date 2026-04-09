# 아키텍처

## 어셈블리 의존성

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

## EventBus

```csharp
EventBus.Emit(new GemMatchedEvent { Color = GemColor.Red, Count = 4 });
EventBus.Subscribe<GemMatchedEvent>(OnGemMatched);   // OnEnable
EventBus.Unsubscribe<GemMatchedEvent>(OnGemMatched); // OnDisable
```

구독 해제 누락 = 메모리 누수 + 씬 재로드 후 중복 호출.

## 데이터 우선순위

```
원격 JSON > 로컬 캐시 > SO 기본값
```

SO 에셋 파일 직접 수정 금지 — 런타임 인스턴스 오버라이드만.

## 부트 초기화 순서

```
Firebase → Remote Config → Addressables → SOOverride → Localization → MainMenu
```

Boot 씬에서만 원격 초기화 수행.
