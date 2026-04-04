# Match3.Board

**역할**: 5×7 매치3 보드 전체. 스왑·매치·낙하·스폰·교착·힌트.

## 핵심 클래스
| 클래스 | 역할 |
|--------|------|
| `BoardController` | 그리드 상태 관리, 스왑 처리 |
| `Gem` | MonoBehaviour — 시각+상태, IPoolable 구현 |
| `GemSpawner` | 가중치 풀 기반 스폰 |
| `MatchFinder` | 3매치 이상 탐지 알고리즘 |
| `BoardSolver` | 교착 감지, 힌트 위치 계산 |
| `ComboTracker` | 연쇄 횟수 추적, 피버 발동 |

## 보드 규칙 요약
- 인접 두 칸만 스왑, 매치 없으면 즉시 되돌리기
- 교착 시 자동 셔플 (패널티 없음, 가중치 유지)
- 새 보석은 위에서 낙하

## Combat과의 통신
Board는 Combat을 직접 참조하지 않는다. 매치 결과는 EventBus로만 전달.
```csharp
EventBus.Emit(new GemMatchedEvent { Color = color, Count = count, ChainIndex = chainIndex });
// ChainIndex: 0=첫 매치, 1+=연쇄 단계. SwapExecutedEvent는 성공한 스왑 1회마다 발행.
```

## 가중치 풀 (GemSpawner)
```csharp
_spawner.AddWeight(GemColor.Red, 1.0f); // 유물 획득 시
GemColor next = _spawner.PickColor();   // 스폰 시
```
가중치 합산으로 수익 체감 자동 발생 — 별도 공식 불필요.

## 성능 주의
Gem은 반드시 ObjectPool 사용. 매 턴 대량 생성/소멸 발생.
