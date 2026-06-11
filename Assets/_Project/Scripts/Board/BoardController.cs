using System.Collections;
using System.Collections.Generic;
using System.Text;
using Match3.Core;
using Match3.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Match3.Board
{
    public class BoardController : MonoBehaviour
    {
        private static readonly bool DebugBoardInput = false;

        public const int COLS = 7;
        public const int ROWS = 6;

        [SerializeField] private GemColorData[]   _gemColorData;
        [SerializeField] private GemSpecialData[] _gemSpecialData;
        [SerializeField] private GameObject       _gemPrefab;
        [SerializeField] private float            _cellSize  = 1f;
        [SerializeField] private float            _hintDelay = 3f;
        [SerializeField] private float            _swapMoveDuration = 0.12f;
        [SerializeField] private float            _gravityMoveDuration = 0.16f;
        [SerializeField] private float            _specialFlashDuration = 0.18f;
        [SerializeField] private float            _cascadeFlashDuration = 0.16f;
        [SerializeField] private float            _cascadeStepDelay = 0.04f;
        [SerializeField] private bool             _logBlockedSwapDiagnostics = true;

        [Header("Portrait Viewport Fit")]
        [SerializeField] private bool  _fitPortraitViewport = true;
        [SerializeField] private float _portraitBottomWorldMargin = 0.395f;
        [SerializeField] private float _gemVisualHalfExtent = 0.58f;

        [Header("타일")]
        [SerializeField] private int _cursedTileDamage  = 3;
        [SerializeField] private int _decayTileDamage   = 8;
        [SerializeField] private int _decayInitialTurns = 3;

        private readonly Gem[,] _grid = new Gem[COLS, ROWS];
        private GemSpawner   _spawner;
        private MatchFinder  _matchFinder;
        private BoardSolver  _solver;
        private ComboTracker _comboTracker;
        private ObjectPool<Gem> _gemPool;
        private Camera _mainCamera;

        private bool       _isProcessing;
        private Gem        _dragGem;
        private Vector2Int _dragStartPos;
        private bool       _isDragging;
        private float      _idleTimer;
        private Vector2Int _hintPosA;
        private Vector2Int _hintPosB;
        private bool       _hintActive;
        private int        _swapsRemaining = int.MaxValue; // SwapUsedEvent로 동기화
        private readonly HashSet<string> _inputBlockers = new HashSet<string>();
        private float      _processingStartedAt = -1f;
        private string     _processingReason = string.Empty;
        private bool       _processingWatchdogLogged;
        private float      _lastBlockedInputLogTime = -10f;
        private const float ProcessingWatchdogSeconds = 5f;
        private const float BlockedInputLogCooldownSeconds = 1f;

        private readonly Collider2D[] _inputHitBuffer = new Collider2D[8];
        private ContactFilter2D _inputContactFilter = ContactFilter2D.noFilter;
        private int _lastFitScreenWidth = -1;
        private int _lastFitScreenHeight = -1;
        private float _lastFitCameraY;
        private float _lastFitCameraSize;

        private void Awake()
        {
            _spawner      = new GemSpawner(_gemColorData);
            _matchFinder  = new MatchFinder();
            _solver       = new BoardSolver(_matchFinder);
            _comboTracker = new ComboTracker();
            _gemPool      = new ObjectPool<Gem>(
                () => Instantiate(_gemPrefab, transform).GetComponent<Gem>(),
                onGet:     gem => gem.OnSpawn(),
                onRelease: gem => gem.OnDespawn(),
                defaultCapacity: COLS * ROWS + 10
            );
        }

        private void OnEnable()
        {
            EventBus.Subscribe<GemColorSealedEvent>(OnGemColorSealed);
            EventBus.Subscribe<TurnEndedEvent>(OnTurnEnded);
            EventBus.Subscribe<GemWeightChangedEvent>(OnGemWeightChanged);
            EventBus.Subscribe<SwapUsedEvent>(OnSwapUsed);
            EventBus.Subscribe<GemConvertRequestEvent>(OnGemConvertRequest);
            EventBus.Subscribe<SpawnBoardTileEvent>(OnSpawnBoardTile);
            EventBus.Subscribe<GameplayInputBlockChangedEvent>(OnGameplayInputBlockChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<GemColorSealedEvent>(OnGemColorSealed);
            EventBus.Unsubscribe<TurnEndedEvent>(OnTurnEnded);
            EventBus.Unsubscribe<GemWeightChangedEvent>(OnGemWeightChanged);
            EventBus.Unsubscribe<SwapUsedEvent>(OnSwapUsed);
            EventBus.Unsubscribe<GemConvertRequestEvent>(OnGemConvertRequest);
            EventBus.Unsubscribe<SpawnBoardTileEvent>(OnSpawnBoardTile);
            EventBus.Unsubscribe<GameplayInputBlockChangedEvent>(OnGameplayInputBlockChanged);
            _inputBlockers.Clear();
        }

        private void OnGemColorSealed(GemColorSealedEvent evt) =>
            _spawner.SealColor(evt.Color, evt.Duration);

        private void OnTurnEnded(TurnEndedEvent _)
        {
            if (DebugBoardInput)
                Debug.Log($"[BoardInput] TurnEnded received. processing={_isProcessing}, dragging={_isDragging}, swaps={_swapsRemaining}");
            _isDragging = false;
            _swapsRemaining = 0;
            _spawner.TickSeals();
            TickDecayTiles();
            if (DebugBoardInput)
                Debug.Log($"[BoardInput] TurnEnded applied. processing={_isProcessing}, dragging={_isDragging}, swaps={_swapsRemaining}");
        }

        private void OnGemWeightChanged(GemWeightChangedEvent evt) =>
            _spawner.AddWeight(evt.Color, evt.Delta);

        private void OnGemConvertRequest(GemConvertRequestEvent evt)
        {
            int count = Mathf.Max(1, evt.Count);
            GemColorData data = null;
            foreach (var d in _gemColorData)
            {
                if (d.Color == evt.TargetColor)
                {
                    data = d;
                    break;
                }
            }
            if (data == null) return;

            for (int converted = 0; converted < count; converted++)
            {
                var candidates = new List<Vector2Int>();
                for (int x = 0; x < COLS; x++)
                    for (int y = 0; y < ROWS; y++)
                    {
                        var gem = _grid[x, y];
                        if (gem != null && gem.GemType == GemType.Normal && !gem.HasTile && gem.Color != evt.TargetColor)
                            candidates.Add(new Vector2Int(x, y));
                    }
                if (candidates.Count == 0) return;

                var pick = candidates[UnityEngine.Random.Range(0, candidates.Count)];
                _grid[pick.x, pick.y].Initialize(data);
            }
        }

        private void OnSwapUsed(SwapUsedEvent evt)
        {
            if (DebugBoardInput)
                Debug.Log($"[BoardInput] SwapUsed received. remaining={evt.SwapsRemaining}, perTurn={evt.SwapsPerTurn}, processingBefore={_isProcessing}, dragging={_isDragging}");
            _swapsRemaining = evt.SwapsRemaining;
            if (DebugBoardInput)
                Debug.Log($"[BoardInput] SwapUsed applied. processing={_isProcessing}, dragging={_isDragging}, swaps={_swapsRemaining}");
        }

        private void OnSpawnBoardTile(SpawnBoardTileEvent evt)
        {
            var candidates = new List<Vector2Int>();
            for (int x = 0; x < COLS; x++)
                for (int y = 0; y < ROWS; y++)
                {
                    var gem = _grid[x, y];
                    if (gem != null && gem.GemType == GemType.Normal && !gem.HasTile)
                        candidates.Add(new Vector2Int(x, y));
                }

            int count = Mathf.Min(evt.Count, candidates.Count);
            for (int i = 0; i < count; i++)
            {
                int j = Random.Range(i, candidates.Count);
                (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
            }
            int counter = evt.TileType == BoardTileType.Decay
                ? (evt.InitialCounter > 0 ? evt.InitialCounter : _decayInitialTurns)
                : 0;
            for (int i = 0; i < count; i++)
                _grid[candidates[i].x, candidates[i].y].SetTile(evt.TileType, counter);
        }

        private void OnGameplayInputBlockChanged(GameplayInputBlockChangedEvent evt)
        {
            if (string.IsNullOrEmpty(evt.Source))
                return;

            if (evt.IsBlocked)
                _inputBlockers.Add(evt.Source);
            else
                _inputBlockers.Remove(evt.Source);

            _isDragging = false;
        }

        private void Start()
        {
            if (_mainCamera == null)
                _mainCamera = Camera.main;
            ApplyViewportFitIfNeeded(true);

            // 유물 보석 가중치 적용 (CombatSetup 브릿지)
            if (CombatSetup.GemWeights != null)
            {
                foreach (var kvp in CombatSetup.GemWeights)
                    _spawner.AddWeight(kvp.Key, kvp.Value);
                CombatSetup.GemWeights = null;
            }
            FillBoard();
        }

        private void Update()
        {
            ApplyViewportFitIfNeeded(false);

            if (_isProcessing)
            {
                LogProcessingWatchdogIfNeeded();
                if (IsPressingThisFrame(out var blockedPos))
                    LogBlockedSwapInput("board_processing", blockedPos);
                return;
            }
            if (_inputBlockers.Count > 0)
            {
                if (IsPressingThisFrame(out var blockedPos))
                    LogBlockedSwapInput("gameplay_input_blocked", blockedPos);
                _isDragging = false;
                return;
            }
            HandleInput();
            TrackIdleHint();
        }

        // ── Input ─────────────────────────────────────────────────────────

        private void HandleInput()
        {
            bool pressed  = IsPressingThisFrame(out var screenPos);
            bool held     = IsHeld(out var heldPos);
            bool released = IsReleasedThisFrame();

            if (pressed)
            {
                var gem = GemAtScreen(screenPos);
                if (gem == null)
                {
                    if (DebugBoardInput)
                        Debug.Log($"[BoardInput] Press miss. screen={screenPos}, swaps={_swapsRemaining}, processing={_isProcessing}");
                }
                else if (!WorldToGrid(gem.transform.position, out var pos))
                {
                    if (DebugBoardInput)
                        Debug.Log($"[BoardInput] Press hit gem but grid lookup failed. gem={gem.name}, world={gem.transform.position}, swaps={_swapsRemaining}");
                }
                else if (_swapsRemaining <= 0)
                {
                    if (DebugBoardInput)
                        Debug.Log($"[BoardInput] Press blocked: no swaps. gem={gem.name}, grid={pos}, swaps={_swapsRemaining}");
                }
                else
                {
                    _dragGem      = gem;
                    _dragStartPos = pos;
                    _isDragging   = true;
                    _idleTimer    = 0f;
                    ClearHint();
                    if (DebugBoardInput)
                        Debug.Log($"[BoardInput] Drag started. gem={gem.name}, grid={pos}, swaps={_swapsRemaining}");
                }
            }

            if (_isDragging && held)
            {
                var target = GemAtScreen(heldPos);
                if (target != null && target != _dragGem
                    && WorldToGrid(target.transform.position, out var targetPos)
                    && IsAdjacent(_dragStartPos, targetPos))
                {
                    if (DebugBoardInput)
                        Debug.Log($"[BoardInput] Swap drag accepted. from={_dragStartPos}, to={targetPos}, swaps={_swapsRemaining}");
                    _isDragging = false;
                    StartCoroutine(TrySwapRoutine(_dragStartPos, targetPos));
                }
            }

            if (released)
                _isDragging = false;
        }

        private Gem GemAtScreen(Vector2 screenPos)
        {
            if (_mainCamera == null)
                _mainCamera = Camera.main;
            if (_mainCamera == null)
                return null;

            var world = _mainCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, 0f));
            var point = new Vector2(world.x, world.y);
            var hit   = Physics2D.Raycast(point, Vector2.zero);
            if (hit.collider != null)
            {
                var gem = hit.collider.GetComponentInParent<Gem>();
                if (gem != null)
                    return gem;
            }

            int hitCount = Physics2D.OverlapPoint(point, _inputContactFilter, _inputHitBuffer);
            for (int i = 0; i < hitCount; i++)
            {
                var gem = _inputHitBuffer[i] != null ? _inputHitBuffer[i].GetComponentInParent<Gem>() : null;
                if (gem != null)
                    return gem;
            }

            return null;
        }

        private static bool IsPressingThisFrame(out Vector2 screenPos)
        {
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
            { screenPos = touch.primaryTouch.position.ReadValue(); return true; }
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            { screenPos = mouse.position.ReadValue(); return true; }
            screenPos = default;
            return false;
        }

        private static bool IsHeld(out Vector2 screenPos)
        {
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.isPressed)
            { screenPos = touch.primaryTouch.position.ReadValue(); return true; }
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.isPressed)
            { screenPos = mouse.position.ReadValue(); return true; }
            screenPos = default;
            return false;
        }

        private static bool IsReleasedThisFrame()
        {
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.wasReleasedThisFrame) return true;
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasReleasedThisFrame) return true;
            return false;
        }

        // ── Swap ──────────────────────────────────────────────────────────

        private IEnumerator TrySwapRoutine(Vector2Int a, Vector2Int b)
        {
            if (DebugBoardInput)
                Debug.Log($"[BoardInput] TrySwap start. from={a}, to={b}, swaps={_swapsRemaining}");
            BeginProcessing($"swap {a}->{b}");
            ClearHint();
            try
            {

            var gemA = _grid[a.x, a.y];
            var gemB = _grid[b.x, b.y];

            bool aSpecial = gemA != null && gemA.GemType != GemType.Normal;
            bool bSpecial = gemB != null && gemB.GemType != GemType.Normal;

            // ── 특수 + 특수 콤보 ──────────────────────────────────────────
            if (aSpecial && bSpecial)
            {
                EventBus.Emit(new SwapExecutedEvent());
                yield return StartCoroutine(SwapGemsAnimated(a, b));

                _comboTracker.Reset();
                _comboTracker.OnMatchResolved();
                var gemANewPos = b;
                var gemBNewPos = a;
                var comboPos = GetComboPositions(
                    gemA.GemType,
                    gemB.GemType,
                    gemANewPos,
                    gemBNewPos,
                    gemA.Color,
                    gemB.Color);
                PlaySpecialActivationEffect(gemANewPos, gemA.GemType);
                PlaySpecialActivationEffect(gemBNewPos, gemB.GemType);
                ApplyTileEffects(comboPos);
                CrackAdjacentIce(comboPos);
                EmitMatchEvents(comboPos);
                yield return StartCoroutine(RemoveGemsAnimated(comboPos, comboPos.Count, _comboTracker.ComboCount - 1));

                yield return StartCoroutine(SettleBoardRoutine());

                yield return StartCoroutine(ResolveChainRoutine());
                EndProcessing("special_special_complete");
                if (DebugBoardInput)
                    Debug.Log($"[BoardInput] TrySwap complete: special-special. swaps={_swapsRemaining}");
                yield break;
            }

            // ── Rainbow + 일반 젬 ─────────────────────────────────────────
            bool aRainbow = gemA != null && gemA.GemType == GemType.Rainbow;
            bool bRainbow = gemB != null && gemB.GemType == GemType.Rainbow;
            if (aRainbow || bRainbow)
            {
                var normal    = aRainbow ? gemB : gemA;
                var rainbowAt = aRainbow ? a : b;

                if (normal != null)
                {
                    EventBus.Emit(new SwapExecutedEvent());
                    yield return StartCoroutine(SwapGemsAnimated(a, b));

                    _comboTracker.Reset();
                    _comboTracker.OnMatchResolved();

                    var toRemove = GetColorPositions(normal.Color);
                    // 스왑 후 Rainbow는 반대 위치에 있음
                    var rainbowNewPos = rainbowAt == a ? b : a;
                    toRemove.Add(rainbowNewPos);
                    PlaySpecialActivationEffect(rainbowNewPos, GemType.Rainbow);

                    ApplyTileEffects(toRemove);
                    CrackAdjacentIce(toRemove);
                    EmitMatchEvents(toRemove);
                    yield return StartCoroutine(RemoveGemsAnimated(toRemove, toRemove.Count, _comboTracker.ComboCount - 1));

                    yield return StartCoroutine(SettleBoardRoutine());

                    yield return StartCoroutine(ResolveChainRoutine());
                }
                EndProcessing("rainbow_complete");
                if (DebugBoardInput)
                    Debug.Log($"[BoardInput] TrySwap complete: rainbow. swaps={_swapsRemaining}");
                yield break;
            }

            // ── 활성 특수 젬 + 일반 젬 (색 매치 불필요) ──────────────────
            // 여기까지 오면 Rainbow는 없고, 특수+특수도 아님 → 최대 하나만 특수
            bool aActivatable = gemA != null && IsActivatableSpecial(gemA.GemType);
            bool bActivatable = gemB != null && IsActivatableSpecial(gemB.GemType);

            if (aActivatable || bActivatable)
            {
                EventBus.Emit(new SwapExecutedEvent());
                yield return StartCoroutine(SwapGemsAnimated(a, b));

                _comboTracker.Reset();
                _comboTracker.OnMatchResolved();

                // 스왑 후 위치: gemA → b, gemB → a
                var toActivate = new HashSet<Vector2Int>();
                if (aActivatable)
                {
                    toActivate.Add(b);
                    foreach (var ep in ActivateSpecial(b, gemA.GemType, gemA.Color))
                        toActivate.Add(ep);
                    PlaySpecialActivationEffect(b, gemA.GemType);
                }
                if (bActivatable)
                {
                    toActivate.Add(a);
                    foreach (var ep in ActivateSpecial(a, gemB.GemType, gemB.Color))
                        toActivate.Add(ep);
                    PlaySpecialActivationEffect(a, gemB.GemType);
                }

                ApplyTileEffects(toActivate);
                CrackAdjacentIce(toActivate);
                EmitMatchEvents(toActivate);
                yield return StartCoroutine(RemoveGemsAnimated(toActivate, toActivate.Count, _comboTracker.ComboCount - 1));

                yield return StartCoroutine(SettleBoardRoutine());

                yield return StartCoroutine(ResolveChainRoutine());
                EndProcessing("activatable_special_complete");
                if (DebugBoardInput)
                    Debug.Log($"[BoardInput] TrySwap complete: activatable special. swaps={_swapsRemaining}");
                yield break;
            }

            // ── 일반 스왑 ─────────────────────────────────────────────────
            yield return StartCoroutine(SwapGemsAnimated(a, b));

            if (_matchFinder.FindAllMatches(_grid, COLS, ROWS).Count == 0)
            {
                yield return StartCoroutine(SwapGemsAnimated(a, b)); // 매치 없음 → 되돌리기 (스왑 횟수 소비 없음)
            }
            else
            {
                EventBus.Emit(new SwapExecutedEvent());
                _comboTracker.Reset();
                yield return StartCoroutine(ResolveChainRoutine());
            }

            EndProcessing("swap_complete");
            if (DebugBoardInput)
                Debug.Log($"[BoardInput] TrySwap complete. processing={_isProcessing}, swaps={_swapsRemaining}");
            }
            finally
            {
                if (_isProcessing)
                    EndProcessing("swap_routine_finally");
            }
        }

        private static bool IsActivatableSpecial(GemType t)
            => t == GemType.CrossH || t == GemType.CrossV;

        // ── Chain resolve ─────────────────────────────────────────────────

        private IEnumerator ResolveChainRoutine()
        {
            while (true)
            {
                var groups = _matchFinder.FindMatchGroups(_grid, COLS, ROWS);
                if (groups.Count == 0) break;

                _comboTracker.OnMatchResolved();
                int chainIndex = _comboTracker.ComboCount - 1;
                PlayCascadeEffect(chainIndex);

                // 1. 기본 매치 위치 수집 (Rock/Ice 면역 처리)
                var toRemove   = new HashSet<Vector2Int>();
                var iceToCrack = new HashSet<Vector2Int>();
                foreach (var g in groups)
                {
                    foreach (var p in g.Positions)
                    {
                        var gem = _grid[p.x, p.y];
                        if (gem != null && gem.HasTile)
                        {
                            if (gem.TileType == BoardTileType.Rock) continue;
                            if (gem.TileType == BoardTileType.Ice)  { iceToCrack.Add(p); continue; }
                        }
                        toRemove.Add(p);
                    }
                }

                // 2. 특수 젬 활성화 확장
                // 2a. 매치 집합 내 특수 젬
                var activated = new List<(Vector2Int pos, GemType type, GemColor color)>();
                foreach (var p in new List<Vector2Int>(toRemove))
                {
                    var gem = _grid[p.x, p.y];
                    if (gem == null || gem.GemType == GemType.Normal) continue;
                    activated.Add((p, gem.GemType, gem.Color));
                }
                // 2b. 매치 집합에 인접한 특수 젬 (색 매치 불필요 — CrossH, CrossV)
                foreach (var p in new List<Vector2Int>(toRemove))
                {
                    var neighbors = new[]
                    {
                        new Vector2Int(p.x - 1, p.y), new Vector2Int(p.x + 1, p.y),
                        new Vector2Int(p.x, p.y - 1), new Vector2Int(p.x, p.y + 1),
                    };
                    foreach (var n in neighbors)
                    {
                        if (!InBounds(n) || toRemove.Contains(n)) continue;
                        var ng = _grid[n.x, n.y];
                        if (ng == null || !IsActivatableSpecial(ng.GemType)) continue;
                        activated.Add((n, ng.GemType, ng.Color));
                        toRemove.Add(n);
                    }
                }

                foreach (var (pos, type, color) in activated)
                {
                    PlaySpecialActivationEffect(pos, type);
                    foreach (var ep in ActivateSpecial(pos, type, color))
                    {
                        // 무지개는 폭발 범위에 있어도 제거하지 않음
                        var g = _grid[ep.x, ep.y];
                        if (g != null && g.GemType == GemType.Rainbow) continue;
                        toRemove.Add(ep);
                    }
                }

                // 2c. Ice 균열: 직접 매치된 Ice + toRemove 인접 Ice
                CrackAdjacentIce(toRemove);
                foreach (var p in iceToCrack)
                {
                    var gem = _grid[p.x, p.y];
                    if (gem != null)
                        gem.ClearTile();
                }

                // 2d. Cursed 타일 피해 발동
                ApplyTileEffects(toRemove);

                // 3. 특수 젬 생성 예약 (제거 집합에서 스폰 위치 제외)
                // 이벤트 발행용 스냅샷 — 스폰 위치 제외 전에 캡처
                var matchedForEvent = new HashSet<Vector2Int>(toRemove);

                var spawns = new List<(Vector2Int pos, GemType type, GemColor color)>();
                foreach (var g in groups)
                {
                    if (g.SpecialToSpawn == GemType.Normal) continue;
                    if (!toRemove.Contains(g.SpecialSpawnPos)) continue;

                    var existing = _grid[g.SpecialSpawnPos.x, g.SpecialSpawnPos.y];
                    if (existing == null || existing.GemType != GemType.Normal) continue;

                    spawns.Add((g.SpecialSpawnPos, g.SpecialToSpawn, g.Color));
                    toRemove.Remove(g.SpecialSpawnPos);
                }

                // 4. 제거 + 이벤트 (스폰 위치 포함 카운트)
                EmitMatchEvents(matchedForEvent);
                yield return StartCoroutine(RemoveGemsAnimated(toRemove, matchedForEvent.Count, chainIndex));
                if (chainIndex > 0)
                    yield return WaitForCascadeTempo(chainIndex);

                // 5. 특수 젬 변환 (제거 후 살아남은 위치)
                foreach (var (pos, type, _) in spawns)
                {
                    var gem = _grid[pos.x, pos.y];
                    if (gem != null)
                        gem.SetSpecialType(type, GetSpecialIcon(type));
                }

                yield return StartCoroutine(SettleBoardRoutine());
            }

            _comboTracker.Reset();

            // 교착 시 셔플 후 매치가 생길 수 있으므로 루프로 재검사
            while (!_solver.HasValidMove(_grid, COLS, ROWS))
            {
                ShuffleBoard();
                yield return null;
                var afterShuffle = _matchFinder.FindMatchGroups(_grid, COLS, ROWS);
                if (afterShuffle.Count > 0)
                {
                    yield return StartCoroutine(ResolveChainRoutine());
                    yield break;
                }
            }

            EventBus.Emit(new BoardChainCompletedEvent());
        }

        // ── Special gem effects ───────────────────────────────────────────

        private HashSet<Vector2Int> ActivateSpecial(Vector2Int pos, GemType type, GemColor color)
        {
            return type switch
            {
                GemType.CrossH  => GetCrossHPositions(pos.y),
                GemType.CrossV  => GetCrossVPositions(pos.x),

                GemType.Rainbow => GetColorPositions(color),
                _               => new HashSet<Vector2Int>(),
            };
        }

        // Phase 2 special combinations: rainbow/rainbow, rainbow/cross, and cross/cross.
        private HashSet<Vector2Int> GetComboPositions(
            GemType a, GemType b, Vector2Int posA, Vector2Int posB,
            GemColor colorA, GemColor colorB)
        {
            var result = new HashSet<Vector2Int>();

            if (a == GemType.Rainbow && b == GemType.Rainbow)
            {
                // 보드 전체 제거
                for (int c = 0; c < COLS; c++)
                    for (int r = 0; r < ROWS; r++)
                        if (_grid[c, r] != null) result.Add(new Vector2Int(c, r));
                return result;
            }

            if (a == GemType.Rainbow && IsCross(b))
                return GetRainbowCrossPositions(posA, posB, b, colorB);

            if (b == GemType.Rainbow && IsCross(a))
                return GetRainbowCrossPositions(posB, posA, a, colorA);

            if (IsCross(a) && IsCross(b))
            {
                foreach (var p in GetCrossHPositions(posA.y)) result.Add(p);
                foreach (var p in GetCrossVPositions(posA.x)) result.Add(p);
                foreach (var p in GetCrossHPositions(posB.y)) result.Add(p);
                foreach (var p in GetCrossVPositions(posB.x)) result.Add(p);
                return result;
            }

            // 기타 조합: 각각 단독 활성화
            foreach (var p in ActivateSpecial(posA, a, colorA)) result.Add(p);
            foreach (var p in ActivateSpecial(posB, b, colorB)) result.Add(p);
            result.Add(posA);
            result.Add(posB);
            return result;
        }

        private HashSet<Vector2Int> GetRainbowCrossPositions(
            Vector2Int rainbowPos,
            Vector2Int crossPos,
            GemType crossType,
            GemColor crossColor)
        {
            var result = GetColorPositions(crossColor);
            foreach (var p in ActivateSpecial(crossPos, crossType, crossColor))
                result.Add(p);
            result.Add(rainbowPos);
            result.Add(crossPos);
            return result;
        }

        private HashSet<Vector2Int> GetCrossHPositions(int row)
        {
            var s = new HashSet<Vector2Int>();
            for (int c = 0; c < COLS; c++) s.Add(new Vector2Int(c, row));
            return s;
        }

        private HashSet<Vector2Int> GetCrossVPositions(int col)
        {
            var s = new HashSet<Vector2Int>();
            for (int r = 0; r < ROWS; r++) s.Add(new Vector2Int(col, r));
            return s;
        }

        private HashSet<Vector2Int> GetColorPositions(GemColor color)
        {
            var s = new HashSet<Vector2Int>();
            for (int c = 0; c < COLS; c++)
            {
                for (int r = 0; r < ROWS; r++)
                {
                    var gem = _grid[c, r];
                    if (gem != null && gem.Color == color) s.Add(new Vector2Int(c, r));
                }
            }
            return s;
        }

        private bool InBounds(Vector2Int p)
            => p.x >= 0 && p.x < COLS && p.y >= 0 && p.y < ROWS;

        private static bool IsCross(GemType t)
            => t == GemType.CrossH || t == GemType.CrossV;


        // ── Grid ──────────────────────────────────────────────────────────

        private void FillBoard()
        {
            for (int col = 0; col < COLS; col++)
                for (int row = 0; row < ROWS; row++)
                    SpawnGem(col, row);

            int safety = 0;
            while (_matchFinder.FindAllMatches(_grid, COLS, ROWS).Count > 0 && safety++ < 50)
            {
                RemoveGems(_matchFinder.FindAllMatches(_grid, COLS, ROWS));
                FillEmpty();
            }
        }

        private void FillEmpty()
        {
            for (int col = 0; col < COLS; col++)
                for (int row = 0; row < ROWS; row++)
                    if (_grid[col, row] == null)
                        SpawnGem(col, row);
        }

        private void SpawnGem(int col, int row)
        {
            var color = _spawner.PickColor();
            var data  = _spawner.GetData(color);
            var gem   = _gemPool.Get();
            gem.Initialize(data);
            gem.transform.position = GridToWorld(col, row);
            _grid[col, row] = gem;
        }

        private Gem SpawnGemAt(int col, int row, Vector3 position)
        {
            var color = _spawner.PickColor();
            var data  = _spawner.GetData(color);
            var gem   = _gemPool.Get();
            gem.Initialize(data);
            gem.transform.position = position;
            _grid[col, row] = gem;
            return gem;
        }

        private void RemoveGems(HashSet<Vector2Int> positions)
        {
            foreach (var pos in positions)
            {
                if (_grid[pos.x, pos.y] == null) continue;
                _gemPool.Release(_grid[pos.x, pos.y]);
                _grid[pos.x, pos.y] = null;
            }
        }

        private IEnumerator RemoveGemsAnimated(HashSet<Vector2Int> positions, int matchSize, int chainIndex)
        {
            int remaining = 0;
            foreach (var pos in positions)
            {
                var gem = _grid[pos.x, pos.y];
                if (gem == null) continue;
                _grid[pos.x, pos.y] = null;
                remaining++;
                gem.PlayDestroyAnimation(() =>
                {
                    _gemPool.Release(gem);
                    remaining--;
                }, matchSize, Mathf.Max(0, chainIndex));
            }
            while (remaining > 0)
                yield return null;
        }

        private void ApplyGravity()
        {
            for (int col = 0; col < COLS; col++)
            {
                int writeRow = 0;
                for (int row = 0; row < ROWS; row++)
                {
                    if (_grid[col, row] == null) continue;
                    _grid[col, writeRow] = _grid[col, row];
                    if (writeRow != row) _grid[col, row] = null;
                    _grid[col, writeRow].transform.position = GridToWorld(col, writeRow);
                    writeRow++;
                }
            }
        }

        private IEnumerator SettleBoardRoutine()
        {
            yield return StartCoroutine(ApplyGravityAnimated());
            yield return StartCoroutine(FillEmptyAnimated());
        }

        private IEnumerator ApplyGravityAnimated()
        {
            var moves = new List<GemMove>();

            for (int col = 0; col < COLS; col++)
            {
                int writeRow = 0;
                for (int row = 0; row < ROWS; row++)
                {
                    var gem = _grid[col, row];
                    if (gem == null) continue;

                    _grid[col, writeRow] = gem;
                    if (writeRow != row)
                    {
                        _grid[col, row] = null;
                        moves.Add(new GemMove(gem, gem.transform.position, GridToWorld(col, writeRow)));
                    }
                    writeRow++;
                }
            }

            yield return StartCoroutine(AnimateGemMoves(moves, _gravityMoveDuration));
        }

        private IEnumerator FillEmptyAnimated()
        {
            var moves = new List<GemMove>();

            for (int col = 0; col < COLS; col++)
            {
                int spawnIndex = 0;
                for (int row = 0; row < ROWS; row++)
                {
                    if (_grid[col, row] != null) continue;

                    var end   = GridToWorld(col, row);
                    var start = GridToWorld(col, ROWS + spawnIndex);
                    var gem   = SpawnGemAt(col, row, start);
                    moves.Add(new GemMove(gem, start, end));
                    spawnIndex++;
                }
            }

            yield return StartCoroutine(AnimateGemMoves(moves, _gravityMoveDuration));
        }

        private IEnumerator AnimateGemMoves(List<GemMove> moves, float baseDuration)
        {
            if (moves.Count == 0) yield break;

            float duration = Mathf.Max(0.01f, baseDuration);
            float elapsed  = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float e = EaseOut(t);

                for (int i = 0; i < moves.Count; i++)
                {
                    var move = moves[i];
                    if (move.Gem != null)
                        move.Gem.transform.position = Vector3.Lerp(move.Start, move.End, e);
                }

                yield return null;
            }

            for (int i = 0; i < moves.Count; i++)
            {
                var move = moves[i];
                if (move.Gem != null)
                    move.Gem.transform.position = move.End;
            }
        }

        private void SwapGems(Vector2Int a, Vector2Int b)
        {
            (_grid[a.x, a.y], _grid[b.x, b.y]) = (_grid[b.x, b.y], _grid[a.x, a.y]);
            _grid[a.x, a.y].transform.position  = GridToWorld(a.x, a.y);
            _grid[b.x, b.y].transform.position  = GridToWorld(b.x, b.y);
        }

        private void PlaySpecialActivationEffect(Vector2Int pos, GemType type)
        {
            EventBus.Emit(new SpecialGemActivatedEvent { Type = type });

            switch (type)
            {
                case GemType.CrossH:
                    SpawnBoardFlash(
                        new Vector3(transform.position.x, GridToWorld(0, pos.y).y, transform.position.z),
                        new Vector3(COLS * _cellSize, _cellSize * 0.42f, 1f),
                        new Color(1f, 0.95f, 0.45f, 0.48f));
                    break;

                case GemType.CrossV:
                    SpawnBoardFlash(
                        new Vector3(GridToWorld(pos.x, 0).x, transform.position.y, transform.position.z),
                        new Vector3(_cellSize * 0.42f, ROWS * _cellSize, 1f),
                        new Color(1f, 0.95f, 0.45f, 0.48f));
                    break;

                case GemType.Rainbow:
                    SpawnBoardFlash(
                        transform.position,
                        new Vector3(COLS * _cellSize, ROWS * _cellSize, 1f),
                        new Color(0.85f, 0.9f, 1f, 0.32f),
                        1.12f,
                        _specialFlashDuration);
                    break;
            }
        }

        private void PlayCascadeEffect(int chainIndex)
        {
            if (chainIndex <= 0) return;

            float alpha  = Mathf.Clamp(0.16f + chainIndex * 0.07f, 0.16f, 0.42f);
            float expand = Mathf.Clamp(1.02f + chainIndex * 0.02f, 1.02f, 1.10f);
            SpawnBoardFlash(
                transform.position,
                new Vector3(COLS * _cellSize, ROWS * _cellSize, 1f),
                new Color(1f, 0.72f, 0.22f, alpha),
                expand,
                _cascadeFlashDuration);
        }

        private YieldInstruction WaitForCascadeTempo(int chainIndex)
        {
            float delay = Mathf.Clamp(_cascadeStepDelay * chainIndex, 0f, 0.12f);
            return delay > 0f ? new WaitForSeconds(delay) : null;
        }

        private void SpawnBoardFlash(Vector3 position, Vector3 scale, Color color, float expand = 1.04f, float duration = -1f)
        {
            var go = new GameObject("SpecialGemFlash");
            go.transform.SetParent(transform, false);
            go.transform.position   = position;
            go.transform.localScale = scale;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite       = FlashSprite;
            sr.color        = color;
            sr.sortingOrder = 30;

            var flash = go.AddComponent<BoardFlashEffect>();
            flash.Initialize(color, duration > 0f ? duration : _specialFlashDuration, expand);
        }

        private IEnumerator SwapGemsAnimated(Vector2Int a, Vector2Int b)
        {
            var gemA = _grid[a.x, a.y];
            var gemB = _grid[b.x, b.y];
            if (gemA == null || gemB == null)
                yield break;

            (_grid[a.x, a.y], _grid[b.x, b.y]) = (gemB, gemA);

            var startA = gemA.transform.position;
            var startB = gemB.transform.position;
            var endA   = GridToWorld(b.x, b.y);
            var endB   = GridToWorld(a.x, a.y);
            float duration = Mathf.Max(0.01f, _swapMoveDuration);
            float elapsed  = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float e = EaseOut(t);
                gemA.transform.position = Vector3.Lerp(startA, endA, e);
                gemB.transform.position = Vector3.Lerp(startB, endB, e);
                yield return null;
            }

            gemA.transform.position = endA;
            gemB.transform.position = endB;
        }

        // ── Deadlock ──────────────────────────────────────────────────────


        private void ShuffleBoard()
        {
            // 특수 젬은 제자리 유지, 일반 젬만 섞기
            var normalPositions = new List<Vector2Int>();
            var normalGems      = new List<Gem>();

            for (int col = 0; col < COLS; col++)
                for (int row = 0; row < ROWS; row++)
                {
                    var gem = _grid[col, row];
                    if (gem == null || gem.GemType != GemType.Normal) continue;
                    normalPositions.Add(new Vector2Int(col, row));
                    normalGems.Add(gem);
                }

            for (int i = normalGems.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (normalGems[i], normalGems[j]) = (normalGems[j], normalGems[i]);
            }

            for (int i = 0; i < normalPositions.Count; i++)
            {
                var pos = normalPositions[i];
                _grid[pos.x, pos.y] = normalGems[i];
                _grid[pos.x, pos.y].transform.position = GridToWorld(pos.x, pos.y);
            }

            if (!_solver.HasValidMove(_grid, COLS, ROWS))
                ShuffleBoard();
        }

        // ── Hint ──────────────────────────────────────────────────────────

        private void TrackIdleHint()
        {
            _idleTimer += Time.deltaTime;
            if (_idleTimer < _hintDelay) return;

            _idleTimer = 0f;
            if (_hintActive) return;

            var hint = _solver.FindHint(_grid, COLS, ROWS);
            if (hint.HasValue)
                ShowHint(hint.Value.a, hint.Value.b);
        }

        private void ShowHint(Vector2Int a, Vector2Int b)
        {
            ClearHint();
            _hintPosA  = a;
            _hintPosB  = b;
            _hintActive = true;
            var gemA = _grid[a.x, a.y];
            if (gemA != null)
                gemA.SetHighlight(true);
            var gemB = _grid[b.x, b.y];
            if (gemB != null)
                gemB.SetHighlight(true);
        }

        private void ClearHint()
        {
            if (!_hintActive) return;
            var gemA = _grid[_hintPosA.x, _hintPosA.y];
            if (gemA != null)
                gemA.SetHighlight(false);
            var gemB = _grid[_hintPosB.x, _hintPosB.y];
            if (gemB != null)
                gemB.SetHighlight(false);
            _hintActive = false;
        }

        // ── Tile helpers ──────────────────────────────────────────────────

        private void ApplyTileEffects(HashSet<Vector2Int> positions)
        {
            int cursed = 0;
            foreach (var p in positions)
            {
                var gem = _grid[p.x, p.y];
                if (gem != null && gem.HasTile && gem.TileType == BoardTileType.Cursed)
                    cursed++;
            }
            if (cursed > 0)
                EventBus.Emit(new DamageEvent { IsToPlayer = true, Amount = cursed * _cursedTileDamage });
        }

        private void CrackAdjacentIce(HashSet<Vector2Int> positions)
        {
            foreach (var p in positions)
            {
                foreach (var n in AdjacentPositions(p))
                {
                    if (positions.Contains(n)) continue;
                    var ng = _grid[n.x, n.y];
                    if (ng != null && ng.HasTile && ng.TileType == BoardTileType.Ice)
                        ng.ClearTile();
                }
            }
        }

        private System.Collections.Generic.IEnumerable<Vector2Int> AdjacentPositions(Vector2Int p)
        {
            if (p.x > 0)        yield return new Vector2Int(p.x - 1, p.y);
            if (p.x < COLS - 1) yield return new Vector2Int(p.x + 1, p.y);
            if (p.y > 0)        yield return new Vector2Int(p.x, p.y - 1);
            if (p.y < ROWS - 1) yield return new Vector2Int(p.x, p.y + 1);
        }

        private void TickDecayTiles()
        {
            bool anyExpired = false;
            for (int x = 0; x < COLS; x++)
            {
                for (int y = 0; y < ROWS; y++)
                {
                    var gem = _grid[x, y];
                    if (gem == null || !gem.HasTile || gem.TileType != BoardTileType.Decay) continue;
                    if (!gem.TickDecay()) continue;
                    EventBus.Emit(new DamageEvent { IsToPlayer = true, Amount = _decayTileDamage });
                    _gemPool.Release(gem);
                    _grid[x, y] = null;
                    anyExpired  = true;
                }
            }
            if (!anyExpired) return;
            StartCoroutine(DecaySettleRoutine());
        }

        private IEnumerator DecaySettleRoutine()
        {
            if (DebugBoardInput)
                Debug.Log("[BoardInput] Decay settle start.");
            BeginProcessing("decay_settle");
            try
            {
                yield return StartCoroutine(SettleBoardRoutine());
                EndProcessing("decay_settle_complete");
                if (DebugBoardInput)
                    Debug.Log("[BoardInput] Decay settle complete.");
            }
            finally
            {
                if (_isProcessing)
                    EndProcessing("decay_settle_finally");
            }
        }

        // ── Events ────────────────────────────────────────────────────────

        private void BeginProcessing(string reason)
        {
            _isProcessing = true;
            _processingReason = reason ?? string.Empty;
            _processingStartedAt = Time.unscaledTime;
            _processingWatchdogLogged = false;
        }

        private void EndProcessing(string reason)
        {
            _isProcessing = false;
            _processingReason = string.Empty;
            _processingStartedAt = -1f;
            _processingWatchdogLogged = false;
        }

        private void LogProcessingWatchdogIfNeeded()
        {
            if (!_logBlockedSwapDiagnostics || _processingWatchdogLogged || _processingStartedAt < 0f)
                return;

            if (Time.unscaledTime - _processingStartedAt < ProcessingWatchdogSeconds)
                return;

            _processingWatchdogLogged = true;
            Debug.LogWarning(BuildBlockedSwapDiagnostic("processing_watchdog", default));
        }

        private void LogBlockedSwapInput(string reason, Vector2 screenPos)
        {
            if (!_logBlockedSwapDiagnostics)
                return;

            if (Time.unscaledTime - _lastBlockedInputLogTime < BlockedInputLogCooldownSeconds)
                return;

            _lastBlockedInputLogTime = Time.unscaledTime;
            Debug.LogWarning(BuildBlockedSwapDiagnostic(reason, screenPos));
        }

        private string BuildBlockedSwapDiagnostic(string reason, Vector2 screenPos)
        {
            float processingFor = _processingStartedAt >= 0f ? Time.unscaledTime - _processingStartedAt : 0f;
            return $"[BoardInputDiag] Swap input blocked. reason={reason}, screen={screenPos}, "
                + $"processing={_isProcessing}, processingReason={_processingReason}, processingFor={processingFor:0.00}s, "
                + $"dragging={_isDragging}, swaps={_swapsRemaining}, blockers={FormatInputBlockers()}, "
                + $"nullCells={CountNullCells()}, hasValidMove={HasValidMoveSafe()}";
        }

        private string FormatInputBlockers()
        {
            if (_inputBlockers.Count == 0)
                return "none";

            var builder = new StringBuilder();
            foreach (string blocker in _inputBlockers)
            {
                if (builder.Length > 0)
                    builder.Append('|');
                builder.Append(blocker);
            }
            return builder.ToString();
        }

        private int CountNullCells()
        {
            int count = 0;
            for (int x = 0; x < COLS; x++)
                for (int y = 0; y < ROWS; y++)
                    if (_grid[x, y] == null)
                        count++;
            return count;
        }

        private bool HasValidMoveSafe()
        {
            return _solver != null && _solver.HasValidMove(_grid, COLS, ROWS);
        }

        private void EmitMatchEvents(HashSet<Vector2Int> matched)
        {
            var colorCounts = new Dictionary<GemColor, int>();
            foreach (var pos in matched)
            {
                var gem = _grid[pos.x, pos.y];
                if (gem == null || gem.Color == GemColor.Rainbow) continue;
                colorCounts.TryGetValue(gem.Color, out int prev);
                colorCounts[gem.Color] = prev + 1;
            }

            foreach (var kvp in colorCounts)
            {
                EventBus.Emit(new GemMatchedEvent
                {
                    Color      = kvp.Key,
                    Count      = kvp.Value,
                    ChainIndex = _comboTracker.ComboCount - 1,
                });
            }
        }

        // ── Utilities ─────────────────────────────────────────────────────

        private Vector3 GridToWorld(int col, int row)
        {
            float offsetX = (COLS - 1) * _cellSize * 0.5f;
            float offsetY = (ROWS - 1) * _cellSize * 0.5f;
            return transform.position + new Vector3(col * _cellSize - offsetX, row * _cellSize - offsetY, 0f);
        }

        private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);

        private void ApplyViewportFitIfNeeded(bool force)
        {
            if (!_fitPortraitViewport || _mainCamera == null || !_mainCamera.orthographic)
                return;

            int width = Screen.width;
            int height = Screen.height;
            float cameraY = _mainCamera.transform.position.y;
            float cameraSize = _mainCamera.orthographicSize;

            if (width <= 0 || height <= 0 || cameraSize <= 0f)
                return;

            if (!force &&
                _lastFitScreenWidth == width &&
                _lastFitScreenHeight == height &&
                Mathf.Approximately(_lastFitCameraY, cameraY) &&
                Mathf.Approximately(_lastFitCameraSize, cameraSize))
            {
                return;
            }

            _lastFitScreenWidth = width;
            _lastFitScreenHeight = height;
            _lastFitCameraY = cameraY;
            _lastFitCameraSize = cameraSize;

            var position = transform.position;
            float fittedY = CalculatePortraitViewportFittedY(
                position.y,
                cameraY,
                cameraSize,
                width,
                height,
                _cellSize,
                _gemVisualHalfExtent,
                _portraitBottomWorldMargin);

            if (!Mathf.Approximately(position.y, fittedY))
                transform.position = new Vector3(position.x, fittedY, position.z);
        }

        private static float CalculatePortraitViewportFittedY(
            float currentY,
            float cameraY,
            float orthographicSize,
            int screenWidth,
            int screenHeight,
            float cellSize,
            float gemVisualHalfExtent,
            float bottomWorldMargin)
        {
            if (screenWidth <= 0 || screenHeight <= 0 || screenHeight < screenWidth || orthographicSize <= 0f)
                return currentY;

            float boardCenterHalfHeight = (ROWS - 1) * cellSize * 0.5f;
            float boardVisualBottom = currentY - boardCenterHalfHeight - Mathf.Max(0f, gemVisualHalfExtent);
            float minimumBottom = cameraY - orthographicSize + Mathf.Max(0f, bottomWorldMargin);
            if (boardVisualBottom >= minimumBottom)
                return currentY;

            return currentY + (minimumBottom - boardVisualBottom);
        }

        private bool WorldToGrid(Vector3 world, out Vector2Int result)
        {
            float offsetX = (COLS - 1) * _cellSize * 0.5f;
            float offsetY = (ROWS - 1) * _cellSize * 0.5f;
            var local = world - transform.position;
            int col = Mathf.RoundToInt((local.x + offsetX) / _cellSize);
            int row = Mathf.RoundToInt((local.y + offsetY) / _cellSize);
            result = new Vector2Int(col, row);
            return col >= 0 && col < COLS && row >= 0 && row < ROWS;
        }

        private static bool IsAdjacent(Vector2Int a, Vector2Int b)
            => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y) == 1;

        private Sprite GetSpecialIcon(GemType type)
        {
            if (_gemSpecialData == null) return null;
            foreach (var d in _gemSpecialData)
                if (d.Type == type) return d.Icon;
            return null;
        }

        private static Sprite _flashSprite;

        private static Sprite FlashSprite
        {
            get
            {
                if (_flashSprite != null) return _flashSprite;
                var tex    = new Texture2D(16, 16) { filterMode = FilterMode.Point };
                var pixels = new Color32[16 * 16];
                System.Array.Fill(pixels, (Color32)Color.white);
                tex.SetPixels32(pixels);
                tex.Apply();
                _flashSprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), Vector2.one * 0.5f, 16f);
                return _flashSprite;
            }
        }

        private readonly struct GemMove
        {
            public readonly Gem     Gem;
            public readonly Vector3 Start;
            public readonly Vector3 End;

            public GemMove(Gem gem, Vector3 start, Vector3 end)
            {
                Gem   = gem;
                Start = start;
                End   = end;
            }
        }

        private sealed class BoardFlashEffect : MonoBehaviour
        {
            private SpriteRenderer _renderer;
            private Color          _startColor;
            private Vector3        _startScale;
            private float          _duration;
            private float          _expand;
            private float          _elapsed;

            public void Initialize(Color startColor, float duration, float expand)
            {
                _renderer   = GetComponent<SpriteRenderer>();
                _startColor = startColor;
                _startScale = transform.localScale;
                _duration   = Mathf.Max(0.01f, duration);
                _expand     = Mathf.Max(1f, expand);
            }

            private void Update()
            {
                _elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_elapsed / _duration);
                transform.localScale = Vector3.Lerp(_startScale, _startScale * _expand, t);

                if (_renderer != null)
                {
                    var c = _startColor;
                    c.a *= 1f - t;
                    _renderer.color = c;
                }

                if (t >= 1f)
                    Destroy(gameObject);
            }
        }
    }
}
