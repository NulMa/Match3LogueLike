using System.Collections;
using System.Collections.Generic;
using Match3.Core;
using Match3.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Match3.Board
{
    public class BoardController : MonoBehaviour
    {
        public const int COLS = 5;
        public const int ROWS = 7;

        [SerializeField] private GemColorData[] _gemColorData;
        [SerializeField] private GameObject     _gemPrefab;
        [SerializeField] private float          _cellSize  = 1f;
        [SerializeField] private float          _hintDelay = 3f;

        private readonly Gem[,] _grid = new Gem[COLS, ROWS];
        private GemSpawner   _spawner;
        private MatchFinder  _matchFinder;
        private BoardSolver  _solver;
        private ComboTracker _comboTracker;
        private ObjectPool<Gem> _gemPool;

        private bool       _isProcessing;
        private Gem        _selectedGem;
        private Vector2Int _selectedPos;
        private float      _idleTimer;

        private void Awake()
        {
            _spawner      = new GemSpawner(_gemColorData);
            _matchFinder  = new MatchFinder();
            _solver       = new BoardSolver(_matchFinder);
            _comboTracker = new ComboTracker();
            _gemPool      = new ObjectPool<Gem>(
                () => Instantiate(_gemPrefab).GetComponent<Gem>(),
                defaultCapacity: COLS * ROWS + 10
            );
        }

        private void Start()  => FillBoard();

        private void Update()
        {
            if (_isProcessing) return;
            HandleInput();
            TrackIdleHint();
        }

        // ── Input ─────────────────────────────────────────────────────────

        private void HandleInput()
        {
            if (!TryGetInputPosition(out var screenPos)) return;

            var ray = Camera.main.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, 0f));
            var hit = Physics2D.Raycast(new Vector2(ray.x, ray.y), Vector2.zero);
            if (hit.collider == null) return;

            var gem = hit.collider.GetComponent<Gem>();
            if (gem == null) return;

            _idleTimer = 0f;
            var pos    = WorldToGrid(gem.transform.position);

            if (_selectedGem == null)
            {
                _selectedGem = gem;
                _selectedPos = pos;
            }
            else
            {
                if (IsAdjacent(_selectedPos, pos))
                    StartCoroutine(TrySwapRoutine(_selectedPos, pos));
                _selectedGem = null;
            }
        }

        private static bool TryGetInputPosition(out Vector2 screenPos)
        {
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
            {
                screenPos = touch.primaryTouch.position.ReadValue();
                return true;
            }
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                screenPos = mouse.position.ReadValue();
                return true;
            }
            screenPos = default;
            return false;
        }

        // ── Swap ──────────────────────────────────────────────────────────

        private IEnumerator TrySwapRoutine(Vector2Int a, Vector2Int b)
        {
            _isProcessing = true;

            var gemA = _grid[a.x, a.y];
            var gemB = _grid[b.x, b.y];

            bool aSpecial = gemA != null && gemA.GemType != GemType.Normal;
            bool bSpecial = gemB != null && gemB.GemType != GemType.Normal;

            // ── 특수 + 특수 콤보 ──────────────────────────────────────────
            if (aSpecial && bSpecial)
            {
                EventBus.Emit(new SwapExecutedEvent());
                SwapGems(a, b);
                yield return null;

                _comboTracker.Reset();
                _comboTracker.OnMatchResolved();
                var comboPos = GetComboPositions(gemA.GemType, gemB.GemType, a, b, gemA.Color, gemB.Color);
                EmitMatchEvents(comboPos);
                RemoveGems(comboPos);
                yield return null;

                ApplyGravity();
                yield return null;
                FillEmpty();
                yield return null;

                yield return StartCoroutine(ResolveChainRoutine());
                _isProcessing = false;
                yield break;
            }

            // ── Rainbow + 일반 젬 ─────────────────────────────────────────
            if (gemA?.GemType == GemType.Rainbow || gemB?.GemType == GemType.Rainbow)
            {
                var normal    = gemA?.GemType == GemType.Rainbow ? gemB : gemA;
                var rainbowAt = gemA?.GemType == GemType.Rainbow ? a : b;

                if (normal != null)
                {
                    EventBus.Emit(new SwapExecutedEvent());
                    SwapGems(a, b);
                    yield return null;

                    _comboTracker.Reset();
                    _comboTracker.OnMatchResolved();

                    var toRemove = GetColorPositions(normal.Color);
                    // 스왑 후 Rainbow는 반대 위치에 있음
                    var rainbowNewPos = rainbowAt == a ? b : a;
                    toRemove.Add(rainbowNewPos);

                    EmitMatchEvents(toRemove);
                    RemoveGems(toRemove);
                    yield return null;

                    ApplyGravity();
                    yield return null;
                    FillEmpty();
                    yield return null;

                    yield return StartCoroutine(ResolveChainRoutine());
                }
                _isProcessing = false;
                yield break;
            }

            // ── 일반 스왑 ─────────────────────────────────────────────────
            SwapGems(a, b);
            yield return null;

            if (_matchFinder.FindAllMatches(_grid, COLS, ROWS).Count == 0)
            {
                SwapGems(a, b); // 매치 없음 → 되돌리기 (스왑 횟수 소비 없음)
            }
            else
            {
                EventBus.Emit(new SwapExecutedEvent());
                _comboTracker.Reset();
                yield return StartCoroutine(ResolveChainRoutine());
            }

            _isProcessing = false;
        }

        // ── Chain resolve ─────────────────────────────────────────────────

        private IEnumerator ResolveChainRoutine()
        {
            while (true)
            {
                var groups = _matchFinder.FindMatchGroups(_grid, COLS, ROWS);
                if (groups.Count == 0) break;

                _comboTracker.OnMatchResolved();

                // 1. 기본 매치 위치 수집
                var toRemove = new HashSet<Vector2Int>();
                foreach (var g in groups)
                    foreach (var p in g.Positions)
                        toRemove.Add(p);

                // 2. 특수 젬 활성화 확장
                var activated = new List<(Vector2Int pos, GemType type, GemColor color)>();
                foreach (var p in new List<Vector2Int>(toRemove))
                {
                    var gem = _grid[p.x, p.y];
                    if (gem == null || gem.GemType == GemType.Normal) continue;
                    activated.Add((p, gem.GemType, gem.Color));
                }
                foreach (var (pos, type, color) in activated)
                {
                    foreach (var ep in ActivateSpecial(pos, type, color))
                        toRemove.Add(ep);
                }

                // 3. 특수 젬 생성 예약 (제거 집합에서 스폰 위치 제외)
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

                // 4. 제거 + 이벤트
                EmitMatchEvents(toRemove);
                RemoveGems(toRemove);

                // 5. 특수 젬 변환 (제거 후 살아남은 위치)
                foreach (var (pos, type, _) in spawns)
                    _grid[pos.x, pos.y]?.SetSpecialType(type);

                yield return null;
                ApplyGravity();
                yield return null;
                FillEmpty();
                yield return null;
            }

            _comboTracker.Reset();
            CheckDeadlock();
            EventBus.Emit(new BoardChainCompletedEvent());
        }

        // ── Special gem effects ───────────────────────────────────────────

        private HashSet<Vector2Int> ActivateSpecial(Vector2Int pos, GemType type, GemColor color)
        {
            return type switch
            {
                GemType.CrossH  => GetCrossHPositions(pos.y),
                GemType.CrossV  => GetCrossVPositions(pos.x),
                GemType.Bomb    => GetBombPositions(pos),
                GemType.Rainbow => GetColorPositions(color),
                _               => new HashSet<Vector2Int>(),
            };
        }

        // TODO Phase 2: 모든 조합 구현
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

            if (IsBomb(a) && IsBomb(b))
            {
                // 5×5 (두 폭탄 사이 중심)
                var center = new Vector2Int((posA.x + posB.x) / 2, (posA.y + posB.y) / 2);
                for (int dc = -2; dc <= 2; dc++)
                    for (int dr = -2; dr <= 2; dr++)
                    {
                        var p = new Vector2Int(center.x + dc, center.y + dr);
                        if (InBounds(p)) result.Add(p);
                    }
                return result;
            }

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

        private HashSet<Vector2Int> GetBombPositions(Vector2Int center)
        {
            var s = new HashSet<Vector2Int>();
            for (int dc = -1; dc <= 1; dc++)
                for (int dr = -1; dr <= 1; dr++)
                {
                    var p = new Vector2Int(center.x + dc, center.y + dr);
                    if (InBounds(p)) s.Add(p);
                }
            return s;
        }

        private HashSet<Vector2Int> GetColorPositions(GemColor color)
        {
            var s = new HashSet<Vector2Int>();
            for (int c = 0; c < COLS; c++)
                for (int r = 0; r < ROWS; r++)
                    if (_grid[c, r]?.Color == color) s.Add(new Vector2Int(c, r));
            return s;
        }

        private bool InBounds(Vector2Int p)
            => p.x >= 0 && p.x < COLS && p.y >= 0 && p.y < ROWS;

        private static bool IsCross(GemType t)
            => t == GemType.CrossH || t == GemType.CrossV;

        private static bool IsBomb(GemType t)
            => t == GemType.Bomb;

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

        private void RemoveGems(HashSet<Vector2Int> positions)
        {
            foreach (var pos in positions)
            {
                if (_grid[pos.x, pos.y] == null) continue;
                _gemPool.Release(_grid[pos.x, pos.y]);
                _grid[pos.x, pos.y] = null;
            }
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

        private void SwapGems(Vector2Int a, Vector2Int b)
        {
            (_grid[a.x, a.y], _grid[b.x, b.y]) = (_grid[b.x, b.y], _grid[a.x, a.y]);
            _grid[a.x, a.y].transform.position  = GridToWorld(a.x, a.y);
            _grid[b.x, b.y].transform.position  = GridToWorld(b.x, b.y);
        }

        // ── Deadlock ──────────────────────────────────────────────────────

        private void CheckDeadlock()
        {
            if (!_solver.HasValidMove(_grid, COLS, ROWS))
                ShuffleBoard();
        }

        private void ShuffleBoard()
        {
            var gems = new List<Gem>(COLS * ROWS);
            for (int col = 0; col < COLS; col++)
                for (int row = 0; row < ROWS; row++)
                    if (_grid[col, row] != null) gems.Add(_grid[col, row]);

            for (int i = gems.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (gems[i], gems[j]) = (gems[j], gems[i]);
            }

            int idx = 0;
            for (int col = 0; col < COLS; col++)
                for (int row = 0; row < ROWS; row++)
                {
                    _grid[col, row] = gems[idx];
                    _grid[col, row].transform.position = GridToWorld(col, row);
                    idx++;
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
            var hint = _solver.FindHint(_grid, COLS, ROWS);
            if (hint.HasValue)
                Debug.Log($"[Hint] {hint.Value.a} ↔ {hint.Value.b}");
        }

        // ── Events ────────────────────────────────────────────────────────

        private void EmitMatchEvents(HashSet<Vector2Int> matched)
        {
            var colorCounts = new Dictionary<GemColor, int>();
            foreach (var pos in matched)
            {
                var color = _grid[pos.x, pos.y]?.Color;
                if (color == null || color == GemColor.Rainbow) continue;
                colorCounts.TryGetValue(color.Value, out int prev);
                colorCounts[color.Value] = prev + 1;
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
            => transform.position + new Vector3(col * _cellSize, row * _cellSize, 0f);

        private Vector2Int WorldToGrid(Vector3 world)
        {
            var local = world - transform.position;
            return new Vector2Int(
                Mathf.RoundToInt(local.x / _cellSize),
                Mathf.RoundToInt(local.y / _cellSize));
        }

        private static bool IsAdjacent(Vector2Int a, Vector2Int b)
            => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y) == 1;
    }
}
