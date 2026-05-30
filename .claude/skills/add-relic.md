새 유물(Relic)을 설계하고 구현하는 워크플로.

## 실행 절차

1. **기획 확정** (roguelike-agent)
   - 유물명 / 등급(Common·Rare·Cursed) / 효과 설명
   - 트리거 조건: 언제 발동하는가?
   - Cursed면: 단점이 장점보다 실질적으로 큰가?

2. **SO 스키마 확인** (data-agent)
   - 기존 RelicEffectType으로 커버 가능한가?
   - 새 RelicEffectType enum 값이 필요하면 추가
   - RelicData SO 필드 확장 필요 여부 확인

3. **이벤트 연결 설계** (eventbus-agent)
   - 유물 효과 발동 트리거 이벤트는 무엇인가?
   - RelicManager 구독 방식 확인

4. **구현**
   - RelicManager에 효과 로직 추가
   - SO 에셋 생성: `Relic_[등급]_[이름].asset`
   - 네이밍: 영어, PascalCase

5. **밸런스 검토** (balance-agent)
   - 등급 대비 효과 강도가 적절한가?

6. **arch-guardian 최종 검토**
