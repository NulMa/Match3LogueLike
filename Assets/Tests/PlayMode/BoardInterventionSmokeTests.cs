using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Match3.Board;
using Match3.Core;
using Match3.Data;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Match3.Tests
{
    public class BoardInterventionSmokeTests
    {
        private readonly List<Object> _createdObjects = new();

        [TearDown]
        public void TearDown()
        {
            EventBus.Clear();
            foreach (var createdObject in _createdObjects)
            {
                if (createdObject != null)
                    Object.DestroyImmediate(createdObject);
            }

            _createdObjects.Clear();
        }

        [UnityTest]
        public IEnumerator GemColorSealEventExcludesColorFromSpawnerUntilDurationExpires()
        {
            EventBus.Clear();
            var board = CreateInactiveBoardController();
            board.gameObject.SetActive(true);
            yield return null;

            EventBus.Emit(new GemColorSealedEvent
            {
                Color = GemColor.Red,
                Duration = 2,
            });

            var spawner = GetPrivateField<GemSpawner>(board, "_spawner");
            Assert.IsTrue(spawner.IsSealed(GemColor.Red));

            var spawned = InvokePrivate<Gem>(
                board,
                "SpawnGemAt",
                0,
                0,
                new Vector3(-10f, -10f, 0f));

            Assert.AreNotEqual(GemColor.Red, spawned.Color);

            EventBus.Emit(new TurnEndedEvent());
            Assert.IsTrue(spawner.IsSealed(GemColor.Red));

            EventBus.Emit(new TurnEndedEvent());
            Assert.IsFalse(spawner.IsSealed(GemColor.Red));
        }

        [UnityTest]
        public IEnumerator SpawnBoardTileEventCapsToUntiledNormalGemsWithoutOverwritingTiles()
        {
            EventBus.Clear();
            var board = CreateInactiveBoardController();
            board.gameObject.SetActive(true);
            yield return null;

            EventBus.Emit(new SpawnBoardTileEvent
            {
                TileType = BoardTileType.Ice,
                Count = 5,
            });

            Assert.AreEqual(5, CountTiles(board, BoardTileType.Ice));

            EventBus.Emit(new SpawnBoardTileEvent
            {
                TileType = BoardTileType.Rock,
                Count = BoardController.COLS * BoardController.ROWS,
            });

            Assert.AreEqual(5, CountTiles(board, BoardTileType.Ice));
            Assert.AreEqual(
                BoardController.COLS * BoardController.ROWS - 5,
                CountTiles(board, BoardTileType.Rock));
        }

        [UnityTest]
        public IEnumerator SpawnBoardTileEventAppliesConfiguredDecayCounter()
        {
            EventBus.Clear();
            var board = CreateInactiveBoardController();
            board.gameObject.SetActive(true);
            yield return null;

            EventBus.Emit(new SpawnBoardTileEvent
            {
                TileType = BoardTileType.Decay,
                Count = 1,
                InitialCounter = 1,
            });

            Assert.AreEqual(1, CountTiles(board, BoardTileType.Decay));
            Assert.AreEqual(1, FirstTileCounter(board, BoardTileType.Decay));

            EventBus.Emit(new TurnEndedEvent());
            yield return null;

            Assert.AreEqual(0, CountTiles(board, BoardTileType.Decay));
        }

        [UnityTest]
        public IEnumerator CursedTileEffectEmitsPlayerDamageForRemovedCursedTiles()
        {
            EventBus.Clear();
            var board = CreateInactiveBoardController();
            board.gameObject.SetActive(true);
            yield return null;

            var grid = GetPrivateField<Gem[,]>(board, "_grid");
            grid[0, 0].SetTile(BoardTileType.Cursed);
            grid[1, 0].SetTile(BoardTileType.Cursed);

            int damage = 0;
            void OnDamage(DamageEvent evt)
            {
                if (evt.IsToPlayer)
                    damage += evt.Amount;
            }

            EventBus.Subscribe<DamageEvent>(OnDamage);
            InvokePrivate(
                board,
                "ApplyTileEffects",
                new HashSet<Vector2Int>
                {
                    new Vector2Int(0, 0),
                    new Vector2Int(1, 0),
                });
            EventBus.Unsubscribe<DamageEvent>(OnDamage);

            Assert.AreEqual(6, damage);
        }

        [UnityTest]
        public IEnumerator AdjacentIceCracksWhenNeighboringGemIsRemoved()
        {
            EventBus.Clear();
            var board = CreateInactiveBoardController();
            board.gameObject.SetActive(true);
            yield return null;

            var grid = GetPrivateField<Gem[,]>(board, "_grid");
            grid[1, 0].SetTile(BoardTileType.Ice);

            InvokePrivate(
                board,
                "CrackAdjacentIce",
                new HashSet<Vector2Int>
                {
                    new Vector2Int(0, 0),
                });

            Assert.IsFalse(grid[1, 0].HasTile);
        }

        [UnityTest]
        public IEnumerator GemConvertRequestEventConvertsConfiguredNormalGemCount()
        {
            EventBus.Clear();
            var board = CreateInactiveBoardController();
            board.gameObject.SetActive(true);
            yield return null;

            SetAllGemsToColor(board, GemColor.Red);
            Assert.AreEqual(0, CountGems(board, GemColor.Blue));

            EventBus.Emit(new GemConvertRequestEvent
            {
                TargetColor = GemColor.Blue,
                Count = 3,
            });

            Assert.AreEqual(3, CountGems(board, GemColor.Blue));
        }

        [UnityTest]
        public IEnumerator GemConvertRequestEventDefaultsToOneConversion()
        {
            EventBus.Clear();
            var board = CreateInactiveBoardController();
            board.gameObject.SetActive(true);
            yield return null;

            SetAllGemsToColor(board, GemColor.Green);
            Assert.AreEqual(0, CountGems(board, GemColor.Red));

            EventBus.Emit(new GemConvertRequestEvent
            {
                TargetColor = GemColor.Red,
            });

            Assert.AreEqual(1, CountGems(board, GemColor.Red));
        }

        [UnityTest]
        public IEnumerator GemConvertRequestEventSkipsTiledNormalGems()
        {
            EventBus.Clear();
            var board = CreateInactiveBoardController();
            board.gameObject.SetActive(true);
            yield return null;

            SetAllGemsToColor(board, GemColor.Red);
            var grid = GetPrivateField<Gem[,]>(board, "_grid");
            var tiledCells = new[]
            {
                new Vector2Int(0, 0),
                new Vector2Int(1, 0),
                new Vector2Int(2, 0),
                new Vector2Int(3, 0),
            };
            var tileTypes = new[]
            {
                BoardTileType.Rock,
                BoardTileType.Ice,
                BoardTileType.Cursed,
                BoardTileType.Decay,
            };

            for (int i = 0; i < tiledCells.Length; i++)
            {
                var pos = tiledCells[i];
                grid[pos.x, pos.y].SetTile(tileTypes[i], 2);
            }

            EventBus.Emit(new GemConvertRequestEvent
            {
                TargetColor = GemColor.Blue,
                Count = BoardController.COLS * BoardController.ROWS,
            });

            for (int i = 0; i < tiledCells.Length; i++)
            {
                var pos = tiledCells[i];
                Assert.IsTrue(grid[pos.x, pos.y].HasTile);
                Assert.AreEqual(tileTypes[i], grid[pos.x, pos.y].TileType);
                Assert.AreEqual(GemColor.Red, grid[pos.x, pos.y].Color);
            }

            Assert.AreEqual(
                BoardController.COLS * BoardController.ROWS - tiledCells.Length,
                CountGems(board, GemColor.Blue));
        }

        private BoardController CreateInactiveBoardController()
        {
            var host = new GameObject("BoardInterventionSmokeBoard");
            host.SetActive(false);
            _createdObjects.Add(host);

            var board = host.AddComponent<BoardController>();
            SetPrivateField(board, "_gemColorData", CreateGemColorData());
            SetPrivateField(board, "_gemPrefab", CreateGemPrefab());
            SetPrivateField(board, "_swapMoveDuration", 0.01f);
            SetPrivateField(board, "_gravityMoveDuration", 0.01f);
            SetPrivateField(board, "_cascadeStepDelay", 0f);
            return board;
        }

        private GameObject CreateGemPrefab()
        {
            var prefab = new GameObject("BoardInterventionGemPrefab");
            prefab.SetActive(false);
            prefab.AddComponent<SpriteRenderer>();
            var collider = prefab.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one * 0.9f;
            prefab.AddComponent<Gem>();
            _createdObjects.Add(prefab);
            return prefab;
        }

        private GemColorData[] CreateGemColorData()
        {
            return new[]
            {
                CreateGemColor(GemColor.Red),
                CreateGemColor(GemColor.Blue),
                CreateGemColor(GemColor.Green),
            };
        }

        private GemColorData CreateGemColor(GemColor color)
        {
            var data = ScriptableObject.CreateInstance<GemColorData>();
            data.Color = color;
            data.SpawnWeight = 1f;
            _createdObjects.Add(data);
            return data;
        }

        private static int CountTiles(BoardController board, BoardTileType type)
        {
            var grid = GetPrivateField<Gem[,]>(board, "_grid");
            int count = 0;
            for (int x = 0; x < BoardController.COLS; x++)
            {
                for (int y = 0; y < BoardController.ROWS; y++)
                {
                    var gem = grid[x, y];
                    if (gem != null && gem.HasTile && gem.TileType == type)
                        count++;
                }
            }

            return count;
        }

        private static int FirstTileCounter(BoardController board, BoardTileType type)
        {
            var grid = GetPrivateField<Gem[,]>(board, "_grid");
            for (int x = 0; x < BoardController.COLS; x++)
            {
                for (int y = 0; y < BoardController.ROWS; y++)
                {
                    var gem = grid[x, y];
                    if (gem != null && gem.HasTile && gem.TileType == type)
                        return gem.TileCounter;
                }
            }

            return -1;
        }

        private static void SetAllGemsToColor(BoardController board, GemColor color)
        {
            var data = GetPrivateField<GemColorData[]>(board, "_gemColorData");
            GemColorData target = null;
            foreach (var entry in data)
            {
                if (entry.Color == color)
                {
                    target = entry;
                    break;
                }
            }

            Assert.NotNull(target);
            var grid = GetPrivateField<Gem[,]>(board, "_grid");
            for (int x = 0; x < BoardController.COLS; x++)
            {
                for (int y = 0; y < BoardController.ROWS; y++)
                {
                    grid[x, y].Initialize(target);
                }
            }
        }

        private static int CountGems(BoardController board, GemColor color)
        {
            var grid = GetPrivateField<Gem[,]>(board, "_grid");
            int count = 0;
            for (int x = 0; x < BoardController.COLS; x++)
            {
                for (int y = 0; y < BoardController.ROWS; y++)
                {
                    var gem = grid[x, y];
                    if (gem != null && gem.Color == color)
                        count++;
                }
            }

            return count;
        }

        private static void SetPrivateField<T>(object target, string name, T value)
        {
            var field = PrivateField(target, name);
            field.SetValue(target, value);
        }

        private static T GetPrivateField<T>(object target, string name)
        {
            var field = PrivateField(target, name);
            return (T)field.GetValue(target);
        }

        private static T InvokePrivate<T>(object target, string name, params object[] args)
        {
            var method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(method, $"Missing private method {name}");
            var result = method.Invoke(target, args);
            return result is T value ? value : default;
        }

        private static void InvokePrivate(object target, string name, params object[] args)
        {
            var method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(method, $"Missing private method {name}");
            method.Invoke(target, args);
        }

        private static FieldInfo PrivateField(object target, string name)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, $"Missing private field {name}");
            return field;
        }
    }
}
