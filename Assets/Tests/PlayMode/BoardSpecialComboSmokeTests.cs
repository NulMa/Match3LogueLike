using System.Collections.Generic;
using System.Reflection;
using Match3.Board;
using Match3.Data;
using NUnit.Framework;
using UnityEngine;

namespace Match3.Tests
{
    public class BoardSpecialComboSmokeTests
    {
        private readonly List<Object> _createdObjects = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var createdObject in _createdObjects)
            {
                if (createdObject != null)
                    Object.DestroyImmediate(createdObject);
            }

            _createdObjects.Clear();
        }

        [Test]
        public void SingleSpecialHelpersCoverRainbowAndCrossNormalTargets()
        {
            var board = CreateBoardWithPattern();
            var bluePositions = PositionsMatching(board, gem => gem.Color == GemColor.Blue);

            var rainbowTargets = InvokePositions(board, "GetColorPositions", GemColor.Blue);
            Assert.That(rainbowTargets, Is.EquivalentTo(bluePositions));

            var crossH = InvokePositions(board, "ActivateSpecial", new Vector2Int(3, 2), GemType.CrossH, GemColor.Red);
            Assert.That(crossH, Is.EquivalentTo(Row(2)));

            var crossV = InvokePositions(board, "ActivateSpecial", new Vector2Int(3, 2), GemType.CrossV, GemColor.Red);
            Assert.That(crossV, Is.EquivalentTo(Column(3)));
        }

        [Test]
        public void CrossCrossComboClearsRowsAndColumnsFromPostSwapPositions()
        {
            var board = CreateBoardWithPattern();
            var crossHPostSwap = new Vector2Int(4, 5);
            var crossVPostSwap = new Vector2Int(1, 2);

            var expected = new HashSet<Vector2Int>();
            AddAll(expected, Row(crossHPostSwap.y));
            AddAll(expected, Column(crossHPostSwap.x));
            AddAll(expected, Row(crossVPostSwap.y));
            AddAll(expected, Column(crossVPostSwap.x));

            var result = InvokePositions(
                board,
                "GetComboPositions",
                GemType.CrossH,
                GemType.CrossV,
                crossHPostSwap,
                crossVPostSwap,
                GemColor.Red,
                GemColor.Blue);

            Assert.That(result, Is.EquivalentTo(expected));
        }

        [Test]
        public void RainbowRainbowComboClearsWholeBoard()
        {
            var board = CreateBoardWithPattern();

            var result = InvokePositions(
                board,
                "GetComboPositions",
                GemType.Rainbow,
                GemType.Rainbow,
                new Vector2Int(0, 0),
                new Vector2Int(6, 5),
                GemColor.Red,
                GemColor.Blue);

            Assert.That(result, Is.EquivalentTo(AllPositions()));
        }

        [Test]
        public void RainbowCrossComboUsesCrossColorAndPostSwapCrossLine()
        {
            var board = CreateBoardWithPattern();
            var rainbowPostSwap = new Vector2Int(4, 3);
            var crossPostSwap = new Vector2Int(1, 1);

            var expected = PositionsMatching(board, gem => gem.Color == GemColor.Blue);
            AddAll(expected, Row(crossPostSwap.y));
            expected.Add(rainbowPostSwap);
            expected.Add(crossPostSwap);

            var result = InvokePositions(
                board,
                "GetComboPositions",
                GemType.Rainbow,
                GemType.CrossH,
                rainbowPostSwap,
                crossPostSwap,
                GemColor.Red,
                GemColor.Blue);

            Assert.That(result, Is.EquivalentTo(expected));
        }

        [Test]
        public void CrossRainbowComboUsesCrossColorAndPostSwapCrossLine()
        {
            var board = CreateBoardWithPattern();
            var crossPostSwap = new Vector2Int(5, 4);
            var rainbowPostSwap = new Vector2Int(2, 0);

            var expected = PositionsMatching(board, gem => gem.Color == GemColor.Green);
            AddAll(expected, Column(crossPostSwap.x));
            expected.Add(crossPostSwap);
            expected.Add(rainbowPostSwap);

            var result = InvokePositions(
                board,
                "GetComboPositions",
                GemType.CrossV,
                GemType.Rainbow,
                crossPostSwap,
                rainbowPostSwap,
                GemColor.Green,
                GemColor.Red);

            Assert.That(result, Is.EquivalentTo(expected));
        }

        [Test]
        public void SameCrossComboStillClearsRowsAndColumnsFromBothPostSwapPositions()
        {
            var board = CreateBoardWithPattern();
            var firstPostSwap = new Vector2Int(0, 6);
            var secondPostSwap = new Vector2Int(6, 0);

            var expected = new HashSet<Vector2Int>();
            AddAll(expected, Row(firstPostSwap.y));
            AddAll(expected, Column(firstPostSwap.x));
            AddAll(expected, Row(secondPostSwap.y));
            AddAll(expected, Column(secondPostSwap.x));

            var result = InvokePositions(
                board,
                "GetComboPositions",
                GemType.CrossH,
                GemType.CrossH,
                firstPostSwap,
                secondPostSwap,
                GemColor.Red,
                GemColor.Blue);

            Assert.That(result, Is.EquivalentTo(expected));
        }

        private BoardController CreateBoardWithPattern()
        {
            var host = new GameObject("BoardSpecialComboSmokeBoard");
            host.SetActive(false);
            _createdObjects.Add(host);

            var board = host.AddComponent<BoardController>();
            var grid = (Gem[,])PrivateField(board, "_grid").GetValue(board);

            for (int x = 0; x < BoardController.COLS; x++)
            {
                for (int y = 0; y < BoardController.ROWS; y++)
                {
                    var color = PatternColor(x, y);
                    grid[x, y] = CreateGem(color);
                }
            }

            return board;
        }

        private Gem CreateGem(GemColor color)
        {
            var data = ScriptableObject.CreateInstance<GemColorData>();
            data.Color = color;
            data.SpawnWeight = 1f;
            _createdObjects.Add(data);

            var go = new GameObject("BoardSpecialComboSmokeGem");
            go.AddComponent<SpriteRenderer>();
            go.AddComponent<BoxCollider2D>();
            var gem = go.AddComponent<Gem>();
            gem.Initialize(data);
            _createdObjects.Add(go);
            return gem;
        }

        private static GemColor PatternColor(int x, int y)
        {
            int index = (x + y * 2) % 3;
            return index switch
            {
                0 => GemColor.Red,
                1 => GemColor.Blue,
                _ => GemColor.Green,
            };
        }

        private static HashSet<Vector2Int> InvokePositions(object target, string name, params object[] args)
        {
            var method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(method, $"Missing private method {name}");
            return (HashSet<Vector2Int>)method.Invoke(target, args);
        }

        private static FieldInfo PrivateField(object target, string name)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, $"Missing private field {name}");
            return field;
        }

        private static HashSet<Vector2Int> PositionsMatching(BoardController board, System.Func<Gem, bool> predicate)
        {
            var grid = (Gem[,])PrivateField(board, "_grid").GetValue(board);
            var positions = new HashSet<Vector2Int>();
            for (int x = 0; x < BoardController.COLS; x++)
            {
                for (int y = 0; y < BoardController.ROWS; y++)
                {
                    if (predicate(grid[x, y]))
                        positions.Add(new Vector2Int(x, y));
                }
            }

            return positions;
        }

        private static HashSet<Vector2Int> AllPositions()
        {
            var positions = new HashSet<Vector2Int>();
            for (int x = 0; x < BoardController.COLS; x++)
                for (int y = 0; y < BoardController.ROWS; y++)
                    positions.Add(new Vector2Int(x, y));
            return positions;
        }

        private static HashSet<Vector2Int> Row(int y)
        {
            var positions = new HashSet<Vector2Int>();
            for (int x = 0; x < BoardController.COLS; x++)
                positions.Add(new Vector2Int(x, y));
            return positions;
        }

        private static HashSet<Vector2Int> Column(int x)
        {
            var positions = new HashSet<Vector2Int>();
            for (int y = 0; y < BoardController.ROWS; y++)
                positions.Add(new Vector2Int(x, y));
            return positions;
        }

        private static void AddAll(HashSet<Vector2Int> target, HashSet<Vector2Int> source)
        {
            foreach (var position in source)
                target.Add(position);
        }
    }
}
