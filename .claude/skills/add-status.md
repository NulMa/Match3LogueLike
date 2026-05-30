새 상태이상(Status Effect)을 설계하고 구현하는 워크플로.

## 실행 절차

1. **기획** (combat-agent)
   - 상태이상명 / 효과 / 스택 가능 여부 / 해제 조건
   - 플레이어에게 적용 가능한가? 적에게만 가능한가?

2. **enum 추가** (data-agent)
   - `StatusEffectType`에 새 값 추가
   - `StatusEffectDisplayData` SO 생성 (아이콘·설명키)

3. **로직 구현** (combat-agent)
   - 상태이상 적용·틱·해제 로직
   - CombatManager 또는 Entity에 통합

4. **이벤트 연결** (eventbus-agent)
   - `StatusEffectEvent` 발행 확인
   - UI 구독 확인 (플레이어 상태이상 패널)

5. **UI 반영** (ui-agent)
   - PlayerHUDUI 또는 EnemyHUDUI 아이콘 표시

6. **arch-guardian 최종 검토**
