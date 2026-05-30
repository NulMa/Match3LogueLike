새 UI 컴포넌트를 설계하고 구현하는 워크플로.

## 실행 절차

1. **요구사항 파악** (ui-agent)
   - 어떤 정보를 표시하는가?
   - 어떤 이벤트를 구독해야 하는가?
   - 화면 레이아웃 어느 영역에 배치하는가?
     - 상단 45%: 전투 영역
     - 중간 10%: 스킬 게이지
     - 하단 45%: 보드 영역

2. **이벤트 설계** (eventbus-agent)
   - 어떤 EventBus 이벤트를 구독할지 확정
   - 기존 이벤트 재사용 가능한가? 새로 만들어야 하는가?

3. **데이터 구조** (data-agent)
   - DisplayData SO가 필요한가?
   - 예: StatusEffectDisplayData, HUDDisplayRegistry

4. **구현** (ui-agent)
   - EventBus Subscribe → OnEnable/Start
   - Unsubscribe → OnDisable/OnDestroy
   - 문자열: LocalizationManager.Get(key)
   - 수치: SO에서 읽기

5. **arch-guardian 검토**
   - UI가 게임 상태를 직접 소유하지 않는가?
   - 로직 직접 참조 없는가?
