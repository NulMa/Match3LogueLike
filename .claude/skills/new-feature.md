새 기능을 추가할 때 아키텍처를 지키며 안전하게 구현하는 워크플로.

## 실행 절차

1. **요구사항 파악**
   - 어떤 모듈에 영향을 주는가? (Board / Combat / Roguelike / UI / Data)
   - EventBus 이벤트가 새로 필요한가?
   - 새 SO 스키마가 필요한가?

2. **arch-guardian 호출**
   - 제안하는 설계를 arch-guardian에게 검토 요청
   - 위반 항목이 있으면 수정 후 재검토

3. **도메인 에이전트 설계**
   - 해당 모듈의 domain agent에게 구현 방식 설계 요청
   - EventBus 이벤트 필요 시 eventbus-agent 협의
   - 새 SO 필요 시 data-agent 협의

4. **구현**
   - 설계 확정 후 코드 작성
   - 수치는 SO, 문자열은 LocalizationManager.Get(key)

5. **최종 검토**
   - arch-guardian 재검토
   - EventBus 연결 확인
