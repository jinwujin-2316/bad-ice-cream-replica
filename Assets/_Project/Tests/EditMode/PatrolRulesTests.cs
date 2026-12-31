using NUnit.Framework;
using UnityEngine;

namespace BadIceCream.Tests
{
    /// <summary>
    /// 敌人巡逻规则测试（功能扩展）：追击路被封死时，优先左右巡逻、走不动再上下巡逻；
    /// 走到通道尽头或遇新冰会掉头；两轴都堵死则停在原地；网格恢复后 Reset 可重新开始。
    /// </summary>
    public class PatrolRulesTests
    {
        private static PatrolState Fresh() => new PatrolState();

        [Test]
        public void TryActivate_PrefersHorizontal_WhenBothAxesOpen()
        {
            var grid = new LevelGrid(new[]
            {
                "#####",
                "#...#",
                "#...#",
                "#...#",
                "#####",
            });
            PatrolState s = Fresh();

            bool ok = PatrolRules.TryActivate(grid, new Vector2Int(2, 2), ref s);

            Assert.IsTrue(ok);
            Assert.IsTrue(s.Active);
            Assert.AreEqual(PatrolAxis.Horizontal, s.Axis);
            Assert.AreEqual(1, s.Direction, "左右都通时默认向右");
        }

        [Test]
        public void TryActivate_PicksOpenSide_WhenOneSideIsBlocked()
        {
            // 一行走廊 (1..2)，右侧 (3,1) 是墙
            var grid = new LevelGrid(new[]
            {
                "#####",
                "#..##",
                "#..##",
                "#####",
            });
            PatrolState s = Fresh();

            PatrolRules.TryActivate(grid, new Vector2Int(2, 1), ref s);

            Assert.AreEqual(PatrolAxis.Horizontal, s.Axis);
            Assert.AreEqual(-1, s.Direction, "只能往左走，方向应为 -1");
        }

        [Test]
        public void Patrol_MovesBackAndForth_BetweenCorridorEnds()
        {
            // 3×1 的竖直走廊：水平完全走不动 → 应改为上下巡逻
            var grid = new LevelGrid(new[]
            {
                "###",
                "#.#",
                "#.#",
                "#.#",
                "###",
            });
            var cell = new Vector2Int(1, 2);
            PatrolState s = Fresh();

            // 第一次：水平两侧都是墙 → 自动切到竖直
            Vector2Int? first = PatrolRules.NextStep(grid, cell, ref s);
            Assert.AreEqual(PatrolAxis.Vertical, s.Axis, "水平无路时应改走上下");
            Assert.AreEqual(new Vector2Int(1, 3), first, "默认向下走");

            // 一路走到头再下一步会掉头
            Vector2Int c = first.Value;
            Vector2Int? second = PatrolRules.NextStep(grid, c, ref s);
            Assert.AreEqual(new Vector2Int(1, 2), second, "到底后应掉头向上");

            Vector2Int? third = PatrolRules.NextStep(grid, second.Value, ref s);
            Assert.AreEqual(new Vector2Int(1, 1), third, "继续向上");

            Vector2Int? fourth = PatrolRules.NextStep(grid, third.Value, ref s);
            Assert.AreEqual(new Vector2Int(1, 2), fourth, "到顶后再次掉头");
        }

        [Test]
        public void Patrol_Horizontal_ReversesAtBothEnds()
        {
            // 3×3 房间，中间 (2,2) 站人：左右各有一格
            var grid = new LevelGrid(new[]
            {
                "#####",
                "#...#",
                "#...#",
                "#...#",
                "#####",
            });
            var cell = new Vector2Int(2, 2);
            PatrolState s = Fresh();
            PatrolRules.TryActivate(grid, cell, ref s);
            Assert.IsTrue(s.Active);
            Assert.AreEqual(PatrolAxis.Horizontal, s.Axis);

            // 向右到 (3,2)，再下一步到边 (4,2) 是墙（地图是 5 宽，内圈 col 1..3）
            Vector2Int? step1 = PatrolRules.NextStep(grid, cell, ref s);
            Assert.AreEqual(new Vector2Int(3, 2), step1);
            Vector2Int? step2 = PatrolRules.NextStep(grid, step1.Value, ref s);
            Assert.AreEqual(new Vector2Int(2, 2), step2, "贴墙后掉头向左");
            Vector2Int? step3 = PatrolRules.NextStep(grid, step2.Value, ref s);
            Assert.AreEqual(new Vector2Int(1, 2), step3, "继续向左");
            Vector2Int? step4 = PatrolRules.NextStep(grid, step3.Value, ref s);
            Assert.AreEqual(new Vector2Int(2, 2), step4, "到最左后再次掉头");
        }

        [Test]
        public void Patrol_TurnsAround_WhenNewIceBlocksAhead()
        {
            var grid = new LevelGrid(new[]
            {
                "#####",
                "#...#",
                "#...#",
                "#...#",
                "#####",
            });
            var cell = new Vector2Int(2, 2);
            PatrolState s = Fresh();
            PatrolRules.NextStep(grid, cell, ref s); // 激活：向右

            // 玩家在正前方造了一块冰 (3,2)
            grid.SetIce(new Vector2Int(3, 2), true);

            Vector2Int? next = PatrolRules.NextStep(grid, cell, ref s);
            Assert.AreEqual(new Vector2Int(1, 2), next, "前方被新冰挡住应掉头");
            Assert.AreEqual(PatrolAxis.Horizontal, s.Axis, "另一侧仍可走时保持同一轴");
            Assert.AreEqual(-1, s.Direction);
        }

        [Test]
        public void Patrol_SwitchesAxis_WhenCurrentAxisGetsSealed()
        {
            // 十字形：中心 (2,2) 的上下左右各一格（四角是墙）
            var grid = new LevelGrid(new[]
            {
                "#####",
                "##.##",
                "#...#",
                "##.##",
                "#####",
            });
            var cell = new Vector2Int(2, 2);
            PatrolState s = Fresh();
            PatrolRules.TryActivate(grid, cell, ref s);
            Assert.AreEqual(PatrolAxis.Horizontal, s.Axis);

            // 左右都被冰封死（玩家造冰把横向堵住）
            grid.SetIce(new Vector2Int(1, 2), true);
            grid.SetIce(new Vector2Int(3, 2), true);

            Vector2Int? next = PatrolRules.NextStep(grid, cell, ref s);
            Assert.AreEqual(PatrolAxis.Vertical, s.Axis, "横向两端都堵死时应切到上下巡逻");
            Assert.IsTrue(s.Active);
            Assert.AreEqual(new Vector2Int(2, 3), next, "优先取正向（下）可走的一侧");
        }

        [Test]
        public void Patrol_Stops_WhenFullyBoxedIn()
        {
            var grid = new LevelGrid(new[]
            {
                "#####",
                "##.##",
                "#...#",
                "##.##",
                "#####",
            });
            var cell = new Vector2Int(2, 2);

            // 四个方向全封死
            foreach (Vector2Int d in new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) })
                grid.SetIce(cell + d, true);

            PatrolState s = Fresh();
            bool activated = PatrolRules.TryActivate(grid, cell, ref s);

            Assert.IsFalse(activated, "四面都被堵死不应进入巡逻");
            Assert.IsFalse(s.Active);
            Assert.IsNull(PatrolRules.NextStep(grid, cell, ref s), "完全封死时没有下一步");
            Assert.IsFalse(s.Active);
        }

        [Test]
        public void Reset_ThenReactivate_WorksFromScratch()
        {
            var grid = new LevelGrid(new[]
            {
                "#####",
                "#...#",
                "#...#",
                "#...#",
                "#####",
            });
            var cell = new Vector2Int(2, 2);
            PatrolState s = Fresh();
            PatrolRules.NextStep(grid, cell, ref s);
            Assert.IsTrue(s.Active);

            s.Reset();
            Assert.IsFalse(s.Active);

            // 路恢复（例如玩家破冰）后再次被封死：重新激活仍能正常工作
            Vector2Int? next = PatrolRules.NextStep(grid, cell, ref s);
            Assert.IsTrue(s.Active, "重置后再次调用应重新激活巡逻");
            Assert.AreEqual(new Vector2Int(3, 2), next);
        }

        [Test]
        public void NextStep_NullGridOrBlocked_IsSafe()
        {
            PatrolState s = Fresh();
            Assert.IsNull(PatrolRules.NextStep(null, new Vector2Int(1, 1), ref s));
            Assert.IsFalse(PatrolRules.TryActivate(null, new Vector2Int(1, 1), ref s));
        }
    }
}
