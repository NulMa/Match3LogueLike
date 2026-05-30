모디파이어 시스템에 새 모디파이어를 추가하는 워크플로.

## 모디파이어 카테고리
- Attack (Strike 전용)
- Defense (Guard 전용)
- Heal (Heal 전용)
- Debuff (Poison·Weaken 전용)
- Buff (Empower 전용)
- 공통 (전 스킬)

## 실행 절차

1. **카테고리 확정** (combat-agent)
   - 어느 카테고리에 속하는가?
   - 기존 모디파이어와 중복되지 않는가?
   - 출혈 메커니즘 연관 있는가?

2. **Phase 확인** (data-agent)
   - Phase 1: 기존 필드 활용 (즉시 가능)
   - Phase 2: 새 필드 추가 필요 → ModifierData SO 스키마 확장

3. **구현** (combat-agent)
   - 해당 카테고리 스킬 발동 시 모디파이어 적용 로직
   - 수치는 SO에서 읽을 것

4. **밸런스 검토** (balance-agent)
   - 기존 모디파이어 대비 강도 적절한가?

5. **arch-guardian 검토**
