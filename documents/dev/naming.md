# 네이밍 컨벤션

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
