# 스크립트 · 데이터 구조 문서

## 1. 전체 데이터 흐름

```
[ScriptableObject 정의]
        │ 읽기
        ▼
[Match3.Data] ──── 공용 인터페이스 · 열거형 · SO 베이스
        │
        ▼
[Match3.Board] ──── GemSpawner → EventBus.Emit(GemMatchedEvent)
                                          │
[Match3.Combat] ◄─────────────────────────┘ 구독
        │ DamageEvent / ShieldEvent / SkillUsedEvent
        ▼
[Match3.UI] ─────── 이벤트 구독 → 화면 갱신
        
[Match3.Roguelike] ── RunManager → Combat 셋업 / Relic·Skill 주입
[Match3.Meta] ──────── SaveManager → PlayerPrefs / JSON
[Match3.Ads] ───────── EventBus 구독 → 광고 노출 타이밍 감지
```

---

## 2. Match3.Remote — 무빌드 패치 레이어

`Match3.Core`에 포함. 부트 씬에서 가장 먼저 실행되며 이후 모든 시스템에 데이터를 제공한다.

```
Core/Remote/
├── RemoteDataService.cs     # 원격 JSON fetch + 캐시 관리
├── RemoteConfigService.cs   # Firebase Remote Config 래퍼
├── AddressablesLoader.cs    # Addressables 로드 유틸리티
├── SOOverrideSystem.cs      # JSON → SO 런타임 오버라이드
└── LocalizationManager.cs  # Unity Localization 초기화·언어 전환
```

### RemoteDataService

```csharp
public class RemoteDataService
{
    // 우선순위: 원격 JSON > 로컬 캐시 > SO 기본값
    public async Task<T> FetchAsync<T>(string remoteUrl, string cacheKey)
    {
        // 1. 네트워크 가능하면 원격 fetch
        // 2. 실패 시 로컬 캐시(PlayerPrefs JSON) 사용
        // 3. 캐시도 없으면 null 반환 → SO 기본값 유지
    }
}
```

### SOOverrideSystem

```csharp
public class SOOverrideSystem
{
    // 원격 JSON의 id 필드로 SO를 Addressables에서 찾아 수치 오버라이드
    public async Task ApplyEnemyOverridesAsync(EnemyOverrideData[] data)
    {
        foreach (var override in data)
        {
            var so = await AddressablesLoader.LoadAsync<EnemyData>(
                $"Enemies/{override.Id}");
            so.BaseHp    = override.BaseHp;
            so.GoldDrop  = override.GoldDrop;
        }
    }
}
// ※ SO 에셋 파일 자체는 변경되지 않음 — 런타임 인스턴스만 수정
```

### LocalizationManager

```csharp
public class LocalizationManager
{
    // Unity Localization Package 래퍼
    // Addressables Remote Group에서 언어 테이블 로드
    public async Task InitializeAsync()
    {
        // 시스템 언어 감지 → 해당 locale 설정
        // 원격 Localization 테이블 최신 버전 체크 → 갱신
    }

    public string Get(string key) => LocalizationSettings
        .StringDatabase.GetLocalizedString("GameText", key);
}
```

**규칙**: UI에 문자열 직접 작성 금지. 모든 텍스트는 `LocalizationManager.Get(key)` 경유.

---

## 3. Match3.Data — 공용 정의

### 열거형

```csharp
// GemColor.cs
public enum GemColor { Red, Blue, Green, Yellow, Purple, White, Rainbow }

// RelicRarity.cs
public enum RelicRarity { Common, Rare, Cursed }

// NodeType.cs
public enum NodeType { Combat, Elite, Boss, Shop, Event, Rest }

// EnemyActionType.cs
public enum EnemyActionType { Attack, BoardIntervention, Buff, Debuff }

// StatusEffectType.cs
public enum StatusEffectType { Poison, Shield, ColorSeal, ColorFlood }

// ItemTag.cs  — 드롭 시너지 가중치용
[Flags]
public enum ItemTag
{
    None     = 0,
    Attack   = 1 << 0,
    Defense  = 1 << 1,
    Poison   = 1 << 2,
    Gauge    = 1 << 3,
    Combo    = 1 << 4,
    Cursed   = 1 << 5,
    Red      = 1 << 6,
    Blue     = 1 << 7,
    Green    = 1 << 8,
    Yellow   = 1 << 9,
    Purple   = 1 << 10,
    White    = 1 << 11,
}
```

### 인터페이스

```csharp
// IDamageable.cs
public interface IDamageable
{
    int CurrentHp { get; }
    int MaxHp { get; }
    void TakeDamage(int amount);
    void Heal(int amount);
}

// IStatusEffect.cs
public interface IStatusEffect
{
    StatusEffectType Type { get; }
    void OnApply(BaseEntity target);
    void OnTick(BaseEntity target);
    void OnRemove(BaseEntity target);
}

// IPoolable.cs
public interface IPoolable
{
    void OnSpawn();
    void OnDespawn();
}
```

### ScriptableObject 스키마

```csharp
// GemColorData.cs  — 색별 전투 수치 정의
public class GemColorData : ScriptableObject
{
    public GemColor Color;
    public Sprite Icon;
    public Sprite Symbol;          // 색맹 접근성용 심볼
    public int BaseDamage;
    public int BaseHeal;
    public int BaseShield;
    public int BaseGaugeCharge;
    public int BasePoisonStack;
}

// SkillData.cs
public class SkillData : ScriptableObject
{
    public string SkillName;
    public string Description;
    public Sprite Icon;
    public int GaugeCost;
    public ItemTag Tags;
    public SkillEffectData[] Effects;       // 효과 목록 (SO 배열)
    public SkillData[] UpgradedVersions;    // 업그레이드 단계별 SO
}

// RelicData.cs
public class RelicData : ScriptableObject
{
    public string RelicName;
    public string Description;
    public Sprite Icon;
    public RelicRarity Rarity;
    public ItemTag Tags;
    public bool IsCursed;
    public RelicEffectData[] Effects;       // 패시브 효과 목록
    public RelicEffectData[] CurseEffects;  // 저주 페널티 (IsCursed일 때만)
}

// EnemyData.cs
public class EnemyData : ScriptableObject
{
    public string EnemyName;
    public Sprite Sprite;
    public int BaseHp;
    public int GoldDrop;
    public EnemyActionSequence[] ActionSequences; // 페이즈별 행동 패턴
    public ItemTag DropTagBias;    // 드롭 시너지 태그 편향
}

// EnemyActionData.cs
public class EnemyActionData : ScriptableObject
{
    public EnemyActionType ActionType;
    public string ActionDescription;
    public Sprite ActionIcon;
    public int Value;              // 피해량, 독 중첩수 등
    public int CountdownTurns;    // 다음 행동까지 턴 수
    public BoardInterventionData Intervention; // 보드 개입 상세 (nullable)
}

// EventData.cs
public class EventData : ScriptableObject
{
    public string Title;
    public string Description;
    public EventChoice[] Choices;
}

// ActData.cs
public class ActData : ScriptableObject
{
    public string ActName;
    public int ActIndex;
    public EnemyData[] NormalEnemyPool;
    public EnemyData[] EliteEnemyPool;
    public EnemyData Boss;
    public RelicData[] RelicPool;
    public SkillData[] SkillPool;
}
```

---

## 3. Match3.Core

```
Core/
├── EventBus.cs          # 제네릭 pub/sub
├── GameManager.cs       # 씬 간 상태 관리 (싱글턴)
├── SceneLoader.cs       # 비동기 씬 전환
├── ObjectPool.cs        # 제네릭 오브젝트 풀
└── Events/
    ├── GemMatchedEvent.cs      # { GemColor, Count, IsCombo }
    ├── DamageEvent.cs          # { Target, Amount, IsCrit }
    ├── ShieldEvent.cs          # { Amount }
    ├── SkillUsedEvent.cs       # { SkillData }
    ├── EnemyActionEvent.cs     # { ActionData }
    ├── RunEndEvent.cs          # { IsVictory, GoldEarned }
    └── NodeEnteredEvent.cs     # { NodeType }
```

### EventBus 사용 패턴

```csharp
// 발행
EventBus.Emit(new GemMatchedEvent { Color = GemColor.Red, Count = 4 });

// 구독 (OnEnable/OnDisable에서 등록·해제)
EventBus.Subscribe<GemMatchedEvent>(OnGemMatched);
EventBus.Unsubscribe<GemMatchedEvent>(OnGemMatched);
```

---

## 4. Match3.Board

```
Board/
├── BoardController.cs   # 그리드 상태 관리, 스왑 처리
├── Gem.cs               # MonoBehaviour — 시각 + 상태 (IPoolable)
├── GemSpawner.cs        # 가중치 풀 기반 스폰
├── MatchFinder.cs       # 매치 탐지 알고리즘
├── BoardSolver.cs       # 교착 감지, 힌트 위치 계산
├── ComboTracker.cs      # 연쇄 횟수 추적, 피버 발동
├── BoardTileState.cs    # 타일 상태 (얼음/돌/저주/시한폭탄)
└── SpecialGem/
    ├── BombGem.cs
    └── RainbowGem.cs
```

### GemSpawner — 가중치 풀

```csharp
public class GemSpawner
{
    // key: GemColor, value: 가중치 (기본 1.0)
    private Dictionary<GemColor, float> _weights;

    public void AddWeight(GemColor color, float delta) { ... }

    public GemColor PickColor()
    {
        float total = _weights.Values.Sum();
        float roll  = Random.Range(0f, total);
        // 누적합으로 색 결정
    }
}
```

---

## 5. Match3.Combat

```
Combat/
├── CombatManager.cs         # 전투 진입·종료, 상태머신 구동
├── CombatStateMachine.cs    # IState 기반 상태머신
├── States/
│   ├── PlayerInputState.cs      # 스왑 대기 + 스킬 버튼 활성화
│   ├── MatchResolveState.cs     # 매치 해결, 연쇄 처리
│   ├── PoisonTickState.cs       # 독 틱 적용
│   ├── EnemyTurnState.cs        # 적 행동 실행
│   └── CombatResultState.cs     # 승리/패배 판정
├── Entity/
│   ├── BaseEntity.cs            # IDamageable 구현, 상태이상 목록
│   ├── PlayerEntity.cs          # 스왑 횟수, 방어막, 스킬 덱
│   └── EnemyEntity.cs           # 행동 시퀀스, 카운트다운
├── Skill/
│   ├── SkillDeck.cs             # 보유 스킬 목록, 퀵슬롯 배열
│   └── SkillExecutor.cs         # SkillData → 실제 효과 실행
└── StatusEffect/
    ├── PoisonEffect.cs
    └── ShieldEffect.cs
```

### 전투 상태머신 흐름

```
PlayerInputState
  → (스왑 완료) → MatchResolveState
  → (연쇄 종료) → PoisonTickState
  → (독 틱 완료) → EnemyTurnState
  → (적 행동 완료) → CombatResultState
  → (계속) → PlayerInputState
```

---

## 6. Match3.Roguelike

```
Roguelike/
├── RunManager.cs            # 런 전체 상태 (Act, Node, Gold, 보유 아이템)
├── Map/
│   ├── MapGenerator.cs      # 시드 기반 노드 맵 생성
│   └── MapNode.cs           # NodeType, 클리어 여부
├── Relic/
│   ├── RelicManager.cs      # 보유 유물 목록, 패시브 효과 적용
│   └── RelicDropSystem.cs   # 3택1 제시, 드롭 가중치 계산
├── Drop/
│   └── ItemDropSystem.cs    # 태그 기반 시너지 가중치 풀 (유물+스킬 통합)
├── Event/
│   ├── EventData.cs         # (SO는 Data 어셈블리에 정의)
│   └── EventResolver.cs     # 선택지 결과 처리
└── Shop/
    └── ShopManager.cs       # 상점 품목 생성, 구매 처리
```

### ItemDropSystem — 태그 시너지 가중치

```csharp
public class ItemDropSystem
{
    // key: ItemTag, value: 추가 가중치 (기본 0)
    private Dictionary<ItemTag, float> _tagWeights;

    // 아이템 획득 시 호출
    public void OnItemAcquired(ItemTag tags)
    {
        foreach (ItemTag tag in GetFlags(tags))
        {
            // 보석 스폰과 동일한 풀 방식 → 수익 체감 자동 발생
            _tagWeights[tag] += 0.3f;
        }
    }

    // 드롭 풀에서 아이템 가중치 계산
    public float GetItemWeight(ItemTag itemTags)
    {
        float bonus = 0f;
        foreach (ItemTag tag in GetFlags(itemTags))
            bonus += _tagWeights.GetValueOrDefault(tag, 0f);
        return 1f + bonus; // 기본 1.0 + 태그 보너스
    }
}
```

### RunSaveData (세이브 스키마)

```csharp
[Serializable]
public class RunSaveData
{
    public int CurrentAct;
    public int CurrentNodeIndex;
    public int CurrentHp;
    public int MaxHp;
    public int Gold;
    public int MapSeed;

    public List<string> SkillDataIds;          // SO name 기준
    public List<string> RelicDataIds;
    public int[] QuickSlotIndices;             // 퀵슬롯 배치

    public SerializedWeightMap GemWeights;     // GemColor → float
    public SerializedWeightMap TagWeights;     // ItemTag → float
}
```

---

## 7. Match3.Meta

```
Meta/
├── SaveManager.cs           # JSON 직렬화 → PlayerPrefs 저장
├── MetaProgressManager.cs   # 성좌 포인트, 영구 스탯
├── UnlockManager.cs         # 직업·모드 잠금 해제 조건 체크
└── DailyChallengeManager.cs # 고정 시드 생성, 랭킹 연동
```

### MetaSaveData

```csharp
[Serializable]
public class MetaSaveData
{
    public int ConstellationPoints;
    public List<string> UnlockedClassIds;
    public int AscensionLevel;
    public bool AdsRemoved;
    public long LastDailyChallengeDate; // Unix timestamp
}
```

---

## 8. Match3.Ads

```
Ads/
├── AdManager.cs             # 초기화, 미디에이션 설정
├── RewardedAdHandler.cs     # 노출 요청, 보상 콜백
├── InterstitialAdHandler.cs # 쿨타임 체크, 노출
└── BannerAdHandler.cs       # 씬 진입·퇴장 시 Show/Hide
```

---

## 9. Match3.UI

```
UI/
├── Battle/
│   ├── BattleUIController.cs    # 전투 씬 전체 UI 조율
│   ├── EnemyHUDUI.cs            # HP바, 카운트다운, 행동 아이콘
│   ├── PlayerHUDUI.cs           # HP바, 방어막, 버프 아이콘
│   ├── SkillBarUI.cs            # 게이지 바, 퀵슬롯 버튼
│   ├── SkillDeckUI.cs           # 전체 덱 팝업
│   ├── ComboUI.cs               # 콤보 카운터, 피버 연출
│   └── DamageNumberUI.cs        # 풀링된 데미지 텍스트
├── Map/
│   ├── MapScreenUI.cs
│   └── NodeButtonUI.cs
├── Menu/
│   └── MainMenuUI.cs
└── Common/
    ├── PopupManager.cs          # 팝업 스택 관리
    └── ToastUI.cs               # 짧은 알림 메시지
```

---

## 10. ScriptableObject 파일 네이밍

```
Assets/_Project/ScriptableObjects/
├── GemColors/
│   ├── GemColor_Red.asset
│   ├── GemColor_Blue.asset
│   └── ...
├── Skills/
│   ├── Skill_FireBlast.asset
│   ├── Skill_FireBlast_Upgrade1.asset
│   └── ...
├── Relics/
│   ├── Relic_Common_FlameRing.asset
│   ├── Relic_Rare_StormCore.asset
│   └── Relic_Cursed_BloodPact.asset
├── Enemies/
│   ├── Enemy_Wolf.asset
│   ├── Enemy_Elite_Shaman.asset
│   └── Enemy_Boss_Act1.asset
├── Acts/
│   ├── Act_01_Nature.asset
│   ├── Act_02_Curse.asset
│   └── Act_03_Machine.asset
└── Events/
    ├── Event_GoldFind.asset
    ├── Event_AncientSpring.asset
    └── Event_WanderingMerchant.asset
```
