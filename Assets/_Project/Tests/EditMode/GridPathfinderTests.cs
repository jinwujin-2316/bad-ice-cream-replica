using NUnit.Framework;
using UnityEngine;

namespace BadIceCream.Tests
{
    /// <summary>寻路测试：直走、绕墙、不可达、异常输入，以及真实关卡上的第一步。</summary>
    public class GridPathfinderTests
    {
        [Test]
        public void Corridor_ReturnsTheOnlyNextStep()
        {
            var grid = new LevelGrid(new[] { "#####", "#P.E#", "#####" });

            Assert.AreEqual(new Vector2Int(2, 1), GridPathfinder.FindNextStep(grid, new Vector2Int(3, 1), new Vector2Int(1, 1)));
            Assert.AreEqual(new Vector2Int(2, 1), GridPathfinder.FindNextStep(grid, new Vector2Int(1, 1), new Vector2Int(3, 1)));
        }

        [Test]
        public void WallInBetween_RoutesAround()
        {
            // 第一行中间是墙：只能从下面一行绕
            var grid = new LevelGrid(new[] { "#####", "#P#E#", "#...#", "#####" });

            Assert.AreEqual(new Vector2Int(3, 2), GridPathfinder.FindNextStep(grid, new Vector2Int(3, 1), new Vector2Int(1, 1)), "从 E 出发第一步应向下绕");
            Assert.AreEqual(new Vector2Int(1, 2), GridPathfinder.FindNextStep(grid, new Vector2Int(1, 1), new Vector2Int(3, 1)), "从 P 出发第一步应向下绕");
        }

        [Test]
        public void Unreachable_ReturnsNull()
        {
            // 右侧水果/敌人区域被墙完全围住
            var grid = new LevelGrid(new[] { "#####", "#P#E#", "#.#.#", "#.###", "#####" });

            Assert.IsNull(GridPathfinder.FindNextStep(grid, new Vector2Int(1, 1), new Vector2Int(3, 1)));
        }

        [Test]
        public void SameCell_BlockedEndpoint_OrNullGrid_ReturnsNull()
        {
            var grid = new LevelGrid(new[] { "#####", "#P.E#", "#####" });

            Assert.IsNull(GridPathfinder.FindNextStep(grid, new Vector2Int(2, 1), new Vector2Int(2, 1)), "同格返回 null");
            Assert.IsNull(GridPathfinder.FindNextStep(grid, new Vector2Int(1, 1), new Vector2Int(0, 1)), "目标是墙返回 null");
            Assert.IsNull(GridPathfinder.FindNextStep(grid, new Vector2Int(0, 1), new Vector2Int(2, 1)), "起点是墙返回 null");
            Assert.IsNull(GridPathfinder.FindNextStep(null, new Vector2Int(1, 1), new Vector2Int(2, 1)), "空网格返回 null");
        }

        [Test]
        public void ShippedLevel_EnemyChaseStep_MovesCloser()
        {
            var level = UnityEditor.AssetDatabase.LoadAssetAtPath<SO_LevelConfig>("Assets/_Project/Config/LV_01.asset");
            Assert.IsNotNull(level, "应能找到 LV_01.asset");
            var grid = new LevelGrid(level.grid);

            Vector2Int from = grid.EnemyStarts[0];
            Vector2Int to = grid.PlayerStart;
            Vector2Int? step = GridPathfinder.FindNextStep(grid, from, to);

            Assert.IsNotNull(step, "LV_01 上敌人应能追到玩家");
            Assert.IsTrue(grid.IsWalkable(step.Value), "第一步必须落在可通行格");

            int before = Mathf.Abs(from.x - to.x) + Mathf.Abs(from.y - to.y);
            int after = Mathf.Abs(step.Value.x - to.x) + Mathf.Abs(step.Value.y - to.y);
            Assert.Less(after, before, "最短路的每一步都应让曼哈顿距离严格减小");
        }
    }
}
