# Reward Choice UI Reference

## 적용 기준

- 전투 보상은 `3개 후보 중 1개 선택 + 스킵`을 기본 구조로 둔다. Slay the Spire의 카드 보상은 3개 중 1개를 고르고, 원하면 스킵할 수 있는 구조라서 덱/빌드 비대화를 플레이어가 제어하게 한다.
- 모바일 보상 카드는 카드 전체가 버튼이어야 한다. 작은 `획득` 버튼만 누르게 만들면 실수 터치와 시선 이동이 늘어난다.
- 모든 상호작용 영역은 최소 48dp 상당을 넘기고, 서로 붙은 버튼은 최소 8dp 상당의 간격을 둔다. 현재 Unity Canvas 기준에서는 실제 dp 변환을 쓰지 않으므로, 보상 카드/스킵 버튼을 100px 이상 높이로 잡아 하한을 충분히 넘긴다.
- 선택지는 한 화면에서 비교 가능해야 한다. 후보명, 희귀도, 핵심 효과 설명을 카드 안에 함께 배치하고, 스킵은 하단의 보조 액션으로 분리한다.
- 카드 보상은 탭 한 번으로 확정되는 구조를 유지하되, 터치 영역을 크게 잡아 오터치를 줄인다. 장기적으로는 선택 전 확대/상세 보기 또는 길게 눌러 상세 툴팁을 검토한다.

## 이번 구현 범위

- `RelicRewardUI`는 `ShowRelicRewardEvent.Choices`를 모두 카드로 표시하고, 카드 전체를 선택 버튼으로 만든다.
- `GameFlowController`는 엘리트/보스 보상에서 유물 후보 3개를 뽑는다.
- `ModifierRewardUI`의 스킬/모디파이어 버튼은 카드형 레이아웃, 큰 터치 영역, 자동 줄바꿈, 명확한 hover/pressed 색을 갖도록 정리한다.

## 참고

- Slay the Spire Card Rewards: https://slay-the-spire.fandom.com/wiki/Card_Rewards
- Android touch target guidance: https://support.google.com/accessibility/android/answer/7101858
