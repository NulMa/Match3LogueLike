# Match3.Meta

**역할**: 런 외부 영구 데이터. 세이브·불러오기, 메타 성장, 잠금 해제.

## 핵심 클래스
| 클래스 | 역할 |
|--------|------|
| `SaveManager` | JSON 직렬화 → PlayerPrefs 저장·불러오기 |
| `MetaProgressManager` | 성좌 포인트, 영구 스탯 강화 |
| `UnlockManager` | 직업·모드 잠금 해제 조건 체크 |

## 세이브 스키마 분리
```
RunSaveData   — 런 중 상태 (Act, Node, HP, Gold, 스킬/유물 목록, 가중치)
MetaSaveData  — 영구 데이터 (성좌, 잠금 해제, 광고 제거 여부)
```
두 스키마는 별도 키로 저장. 런 초기화 시 RunSaveData만 삭제.

## 주의
- SO 에셋 파일 직접 수정 금지 — 런타임 인스턴스 오버라이드만
- `Application.persistentDataPath` 파일 저장 금지 — PlayerPrefs만 사용 (초기 단계)
