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
        [SerializeField] private GameObject _gemPrefab;
        [SerializeField] private float _cellSize = 1f;
        [SerializeField] private float _hintDelay = 3f;

        private readonly Gem[,] _grid = new Gem[COLS, ROWS];
        private GemSpawner _spawner;
        private MatchFinder _matchFinder;
        private BoardSolver _solver;
        private ComboTracker _comboTracker;
        private ObjectPool<Gem> _gemPool;

        private bool _isProcessing;
        private Gem _selectedGem;
        private Vector2Int _selectedPos;
        private float _idleTimer;

        private void Awake()
        {
            _spawner     = new GemSpawner(_gemColorData);
            _matchFinder = new MatchFinder();
            _solver      = new BoardSolver(_matchFinder);
            _comboTracker = new ComboTracker();
            _gemPool = new ObjectPool<Gem>(
                () => Instantiate(_gemPrefab).GetComponent<Gem>(),
                defaultCapacity: COLS * ROWS + 10
            );
        }

        private void Start()
        {
            FillBoard();
        }

        private void Update()
        {
            if (_isProcessing) return;
            HandleInput();
            TrackIdleHint();
        }

        // ── Input ──────────────────────────────────────────────────────────

        private void HandleInput()
        {
            if (!TryGetInputPosition(out var screenPos)) return;

            var ray = Camera.main.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, 0f));
            var hit = Physics2D.Raycast(new Vector2(ray.x, ray.y), Vector2.zero);
            if (hit.collider == null) return;

            var gem = hit.collider.GetComponent<Gem>();
            if (gem == null) return;

            _idleTimer = 0f;
            var pos = WorldToGrid(gem.transform.position);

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

        // ── Swap ───────────────────────────────────────────────────────────

        private IEnumerator TrySwapRoutine(Vector2Int a, Vector2Int b)
        {
            _isProcessing = true;

            SwapGems(a, b);
            yield return null; // 애니메이션 자리

            if (_matchFinder.FindAllMatches(_grid, COLS, ROWS).Count == 0)
            {
                SwapGems(a, b); // 매치 없음 → 되돌리기 (스왑 횟수 소비 없음)
            }
            else
            {
                EventBus.Emit(new SwapExecutedEvent()); // 성공한 스왑만 횟수 소비
                _comboTracker.Reset();
                yield return StartCoroutine(ResolveChainRoutine());
            }

            _isProcessing = false;
        }

        private IEnumerator ResolveChainRoutine()
        {
            while (true)
            {
                var matched = _matchFinder.FindAllMatches(_grid, COLS, ROWS);
                if (matched.Count == 0) break;

                _comboTracker.OnMatchResolved();
                EmitMatchEvents(matched);

                RemoveGems(matched);
                yield return null; // 제거 애니메이션 자리

                ApplyGravity();
                yield return null; // 낙하 애니메이션 자리

                FillEmpty();
                yield return null; // 스폰 애니메이션 자리
            }

            _comboTracker.Reset();
            CheckDeadlock();
            EventBus.Emit(new BoardChainCompletedEvent());
        }

        // ── Grid ───────────────────────────────────────────────────────────

        private void FillBoard()
        {
            for (int col = 0; col < COLS; col++)
                for (int row = 0; row < ROWS; row++)
                    SpawnGem(col, row);

            // 초기 매치 제거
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

        // row 0 = 하단, row 6 = 상단. 빈 칸 아래로 채움.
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
            _grid[a.x, a.y].transform.position = GridToWorld(a.x, a.y);
            _grid[b.x, b.y].transform.position = GridToWorld(b.x, b.y);
        }

        // ── Deadlock ───────────────────────────────────────────────────────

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
                Debug.Log($"[Hint] {hint.Value.a} ↔ {hint.Value.b}"); // TODO: 시각 연출
        }

        // ── EventBus ──────────────────────────────────────────────────────

        // matched는 RemoveGems 호출 전에 전달받아야 함
        private void EmitMatchEvents(HashSet<Vector2Int> matched)
        {
            var colorCounts = new Dictionary<GemColor, int>();
            foreach (var pos in matched)
            {
                var color = _grid[pos.x, pos.y]?.Color;
                if (color == null) continue;
                colorCounts.TryGetValue(color.Value, out int prev);
                colorCounts[color.Value] = prev + 1;
            }

            foreach (var kvp in colorCounts)
            {
                EventBus.Emit(new GemMatchedEvent
                {
                    Color      = kvp.Key,
                    Count      = kvp.Value,
                    ChainIndex = _comboTracker.ComboCount - 1, // 0=첫 매치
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
