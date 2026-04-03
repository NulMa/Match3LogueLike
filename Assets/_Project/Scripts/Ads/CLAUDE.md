# Match3.Ads

**역할**: AdMob 미디에이션 래퍼. 광고 노출 타이밍 조율.

## 핵심 클래스
| 클래스 | 역할 |
|--------|------|
| `AdManager` | 초기화, 미디에이션 설정 |
| `RewardedAdHandler` | 보상형 광고 요청·콜백 |
| `InterstitialAdHandler` | 쿨타임 체크, 전면 광고 노출 |
| `BannerAdHandler` | 씬 진입·퇴장 시 Show/Hide |

## 허용 노출 시점
| 광고 | 시점 |
|------|------|
| 보상형 | 런 실패(부활), 상점 방문, 스테이지 클리어, 일일 보상 |
| 전면 | 런 종료 → 메뉴 전환 (3런에 1회, 최소 5분 간격) |
| 배너 | 메인메뉴·맵 화면. 전투 씬 진입 시 즉시 Hide |

## 규칙
- 보상형 버튼은 항상 선택형, 강제 노출 금지
- 광고 로드 실패 시 버튼 비활성화 (오류 팝업 금지)
- BM 방향 확정 전까지 전면·배너 코드는 stub으로만 유지

## EventBus 구독 목록
```csharp
EventBus.Subscribe<NodeEnteredEvent>(OnNodeEntered);   // 배너 Hide/Show
EventBus.Subscribe<RunEndEvent>(OnRunEnd);             // 전면 광고 타이밍
```
