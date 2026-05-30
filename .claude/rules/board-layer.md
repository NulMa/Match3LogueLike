---
description: Board 모듈 규칙. Scripts/Board/ 내 모든 파일에 적용.
globs: Assets/_Project/Scripts/Board/**
---

# Board 레이어 규칙

## 통신 규칙
- Combat 모듈 직접 참조 **금지**. `EventBus.Publish()`로만 알림.
- UI 직접 참조 **금지**. EventBus로만.

## 성능 규칙
- `Update()`에서 LINQ, string concat, `new` 할당 금지
- Gem 오브젝트는 반드시 `ObjectPool` 사용. `Instantiate()` 직접 호출 금지.

## 데이터 규칙
- 보석 스폰 가중치는 SO에서 읽을 것. 하드코딩 금지.
- 타일 타입 정의는 `Scripts/Data/`에 위치해야 함.
