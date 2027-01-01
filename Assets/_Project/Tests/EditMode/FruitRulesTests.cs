using NUnit.Framework;
using UnityEngine;

namespace BadIceCream.Tests
{
    /// <summary>移动水果选方向规则测试（功能扩展 v6，纯逻辑）：掷骰起点、跳过墙/冰/被占格、全堵返回 null。</summary>
    public class FruitRulesTests
    {
        private static readonly string[] OpenMap =
        {
            "#######",
            "#.....#",
            "#.....#",
            "#.....#",
            "#.....#",
            "#.....#",
            "#######",
        };

        [Test]
        public void Roll_SelectsStartingDirection_InOrderUpDownLeftRight()
        {
            var grid = new LevelGrid(OpenMap);
            var cell = new Vector2Int(3, 3);

            Assert.AreEqual(new Vector2Int(3, 2), FruitRules.PickNextCell(grid, cell, 0), "roll 0 → 上");
            Assert.AreEqual(new Vector2Int(3, 4), FruitRules.PickNextCell(grid, cell, 1), "roll 1 → 下");
            Assert.AreEqual(new Vector2Int(2, 3), FruitRules.PickNextCell(grid, cell, 2), "roll 2 → 左");
            Assert.AreEqual(new Vector2Int(4, 3), FruitRules.PickNextCell(grid, cell, 3), "roll 3 → 右");
            Assert.AreEqual(new Vector2Int(3, 2), FruitRules.PickNextCell(grid, cell, 4), "roll 4 取模回到上");
            Assert.AreEqual(new Vector2Int(4, 3), FruitRules.PickNextCell(grid, cell, -1), "负 roll 归一化为 3 → 右");
        }

        [Test]
        public void SkipsWall_AndTriesNextDirectionCyclically()
        {
            var grid = new LevelGrid(OpenMap);
            var cell = new Vector2Int(1, 1); // 上、左都是边界墙

            Vector2Int? next = FruitRules.PickNextCell(grid, cell, 0); // 先试上(墙) → 再下(可走)

            Assert.AreEqual(new Vector2Int(1, 2), next, "上方是墙时应顺延尝试下一个方向（下）");
        }

        [Test]
        public void SkipsCellBlockedByActorPredicate()
        {
            var grid = new LevelGrid(OpenMap);
            var cell = new Vector2Int(1, 1);
            Vector2Int blocked = new Vector2Int(1, 2);

            // roll 0：上(墙) → 下(被其它水果/敌人占据 → 跳过) → 左(墙) → 右(2,1) 可走
            Vector2Int? next = FruitRules.PickNextCell(grid, cell, 0, c => c == blocked);

            Assert.AreEqual(new Vector2Int(2, 1), next);
        }

        [Test]
        public void SkipsIceCell()
        {
            var grid = new LevelGrid(OpenMap);
            var cell = new Vector2Int(1, 1);
            grid.SetIce(new Vector2Int(2, 1), true); // 右边是冰

            // roll 3：右(冰) → 上(墙) → 下(1,2) 可走
            Vector2Int? next = FruitRules.PickNextCell(grid, cell, 3);

            Assert.AreEqual(new Vector2Int(1, 2), next, "冰格不可走，应顺延到下方");
        }

        [Test]
        public void ReturnsNull_WhenAllDirectionsBlocked()
        {
            var grid = new LevelGrid(OpenMap);
            var center = new Vector2Int(3, 3);
            var blocked = new System.Collections.Generic.HashSet<Vector2Int>
            {
                new Vector2Int(3, 2), new Vector2Int(3, 4), new Vector2Int(2, 3), new Vector2Int(4, 3),
            };

            for (int roll = 0; roll < FruitRules.DirectionCount; roll++)
                Assert.IsNull(FruitRules.PickNextCell(grid, center, roll, c => blocked.Contains(c)),
                    $"四个方向都被占时 roll={roll} 应返回 null（原地等待）");

            var boxed = new LevelGrid(new[] { "###", "#.#", "###" });
            Assert.IsNull(FruitRules.PickNextCell(boxed, new Vector2Int(1, 1), 0), "四周全是墙时应返回 null");
        }

        [Test]
        public void NullGrid_ReturnsNull()
        {
            Assert.IsNull(FruitRules.PickNextCell(null, new Vector2Int(1, 1), 0));
        }
    }
}
