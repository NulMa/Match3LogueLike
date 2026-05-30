---
description: Match3.Data 레이어 규칙. Scripts/Data/ 내 모든 파일에 적용.
globs: Assets/_Project/Scripts/Data/**
---

# Data 레이어 규칙

이 디렉터리는 `Match3.Data` 레이어다. 순수 데이터 정의만 허용된다.

## 허용
- `ScriptableObject` 상속 클래스
- `interface` 정의
- `enum` 정의
- `[Serializable]` 순수 C# 데이터 클래스

## 절대 금지
- `MonoBehaviour` 상속
- `GameObject`, `Transform`, `Component` 참조
- `Update()`, `Start()`, `Awake()`, `OnEnable()` 등 Unity 생명주기 메서드
- 다른 레이어(Board·Combat·UI)에 대한 using/참조
