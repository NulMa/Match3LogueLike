namespace Match3.Data
{
    // 빌드 컨셉 아이덴티티 태그.
    // 같은 태그 모디파이어를 보유할수록 해당 태그 모디파이어 드롭 가중치 소폭 증가.
    // None은 공통(태그 없음) — 시너지 가중치 미적용.
    public enum BuildTag
    {
        None,       // 공통 모디파이어
        Flame,      // 화염·번 특화
        Gambler,    // 필드 리롤·색 가중치 조작 특화
    }
}
