# Match3.Data

**역할**: 순수 데이터 정의 레이어. 다른 모든 어셈블리가 참조하는 공용 계약.

## 포함 가능한 것
- `ScriptableObject` 파생 클래스 (데이터 스키마만, 로직 없음)
- `interface` 정의 (`IDamageable`, `IPoolable`, `IStatusEffect`)
- `enum` / `[Flags] enum`
- 순수 C# 데이터 구조체 (`[Serializable]` 클래스)

## 절대 포함하면 안 되는 것
- `MonoBehaviour` — 씬 의존성 생김
- Unity 라이프사이클 메서드 (`Awake`, `Start`, `Update`)
- 다른 어셈블리 참조
- 게임 로직 (계산, 상태 변경)

## 주요 타입
```
GemColor, RelicRarity, NodeType, EnemyActionType, ItemTag (Flags)
IDamageable, IPoolable, IStatusEffect
GemColorData, SkillData, RelicData, EnemyData, EventData, ActData
```

## 파일 추가 시
SO 스키마 추가 → `Assets/_Project/ScriptableObjects/` 에 인스턴스 생성 필수.
