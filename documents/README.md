# Match3 Roguelike — 프로젝트 개요

## 문서 목록

| 문서 | 설명 |
|------|------|
| [game-design.md](game-design.md) | 게임 기획 (전체 루프, 시스템 설계) |
| [dev-structure.md](dev-structure.md) | 개발 구조 (폴더, 아키텍처, 기술 스택) |
| [asmdef-structure.md](asmdef-structure.md) | Assembly Definition 의존성 구조 |
| [script-structure.md](script-structure.md) | 스크립트·데이터·SO 스키마 상세 구조 |
| [dev-plan.md](dev-plan.md) | 개발 계획 (Phase별 태스크, 체크리스트, 미결 트래킹) |
| [business-model.md](business-model.md) | 수익 모델 (광고, IAP — 라이트 유저 중심) |

## 한 줄 요약

**세로 화면 매치3 퍼즐**이 하단에서 진행되고, 그 결과가 상단 **전투 씬**에 실시간 반영되는 로그라이크 모바일 게임.

## 핵심 필러

1. **퍼즐 → 전투 연동** : 매치한 보석의 색·수량이 공격/스킬/방어로 즉시 변환
2. **로그라이크 성장** : 런마다 덱(스킬), 유물(패시브), 맵 구조가 변화
3. **짧은 세션** : 1런 15~25분, 스테이지 1개 1~3분
