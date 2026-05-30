---
description: UI 모듈 규칙. Scripts/UI/ 내 모든 파일에 적용.
globs: Assets/_Project/Scripts/UI/**
---

# UI 레이어 규칙

## 통신 규칙
- UI 클래스가 게임 상태(HP·자원·유물 목록 등)를 직접 소유 **금지**
- 게임 로직 직접 참조 **금지**. EventBus 구독으로만 상태 갱신.

## 문자열 규칙
- 플레이어에게 노출되는 모든 문자열: `LocalizationManager.Get(key)` 사용
- string 리터럴 직접 할당 **금지**

## 구독 규칙
- EventBus Subscribe는 반드시 OnEnable 또는 Start에서
- Unsubscribe는 반드시 OnDisable 또는 OnDestroy에서
