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

        private static FieldInfo PrivateField(object target, string name)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, $"Missing private field {name}");
            return field;
        }
    }
}
