새 ScriptableObject를 설계하고 생성하는 워크플로.

## 실행 절차

data-agent에게 다음 정보를 전달하고 스키마 설계 요청:

1. **목적**: 어떤 데이터를 담는가?
2. **사용처**: 어느 모듈이 이 SO를 읽는가?
3. **원격 패치 대상 필드**: Firebase Remote Config / Addressables로 런타임 교체 예정 필드

data-agent가 반환하는 것:
- 필드 목록 (이름·타입·기본값·범위)
- `[CreateAssetMenu]` 경로 제안
- 네이밍: `[카테고리]_[등급/Act]_[이름].asset`

## Match3.Data 규칙 확인
- [ ] ScriptableObject 상속만 사용
- [ ] MonoBehaviour 없음
- [ ] Unity 생명주기 메서드 없음

## 생성 후
- `ScriptableObjects/[카테고리]/` 폴더에 저장
- .meta 파일 git에 포함 확인
