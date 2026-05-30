---
description: Core 모듈 규칙. Scripts/Core/ 내 모든 파일에 적용.
globs: Assets/_Project/Scripts/Core/**
---

# Core 레이어 규칙

Core는 모든 레이어가 의존하는 기반이다. 변경 비용이 가장 크다.

## 설계 규칙
- 핫패스(Update 호출 경로)에서 zero-allocation 유지
- API는 하위 호환성 유지 (다른 레이어 전체에 영향)
- `static` 사용은 `EventBus`, `ObjectPool` 등 진짜 전역 유틸리티에만

## EventBus 규칙
- 이벤트 구조체는 값 타입(`struct`) 우선
- 큰 객체 참조 대신 필요한 데이터만 페이로드에 포함

## 금지
- Core가 Board·Combat·UI·Roguelike를 직접 참조하는 상향 의존성
