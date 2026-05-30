---
description: Combat 모듈 규칙. Scripts/Combat/ 내 모든 파일에 적용.
globs: Assets/_Project/Scripts/Combat/**
---

# Combat 레이어 규칙

## 통신 규칙
- Board 모듈 직접 참조 **금지**. EventBus로만.
- UI 직접 참조 **금지**. EventBus로만.

## 데이터 규칙
- 데미지·HP·스킬 비용 등 모든 수치는 SO에서 읽을 것.
- 상태이상 정의는 `Scripts/Data/StatusEffectType.cs` 사용.

## 설계 규칙
- `CombatManager`: public 메서드 10개, public 필드 15개 초과 시 분리
- 상속 3단계 이상 금지 (Entity 계층 주의)
