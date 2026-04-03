# Match3.Roguelike

**역할**: 런 단위 로그라이크 레이어. 맵·유물·드롭·이벤트·상점·세이브.

## 핵심 클래스
| 클래스 | 역할 |
|--------|------|
| `RunManager` | 런 전체 상태 (Act, Node, HP, Gold, 보유 아이템) |
| `MapGenerator` | 시드 기반 노드 맵 생성 |
| `RelicManager` | 보유 유물 패시브 효과 적용 |
| `ItemDropSystem` | 태그 기반 시너지 드롭 가중치 풀 |
| `EventResolver` | 이벤트 노드 선택지 처리 |
| `ShopManager` | 상점 품목 생성·구매 |

## 드롭 시너지 가중치
아이템 획득 시 같은 태그의 아이템 드롭 확률 상승. GemSpawner와 동일한 풀 방식으로 수익 체감.
```csharp
_dropSystem.OnItemAcquired(relic.Tags); // 유물 획득 시 호출
```

## 세이브 규칙
노드 진입 시점 자동저장. `RunSaveData` JSON → PlayerPrefs.
전투 중간 상태는 저장하지 않음 — 노드 단위가 최소 단위.

## 맵 구조 (3 Act)
```
Act 1 (자연): 일반×2 → 분기(엘리트/이벤트/상점) → 보스
Act 2 (저주): 일반×2 → 분기 → 보스
Act 3 (기계): 일반×2 → 분기 → 휴식 → 보스
```
목표 런 타임: 15~20분. 플레이테스트로 검증.
