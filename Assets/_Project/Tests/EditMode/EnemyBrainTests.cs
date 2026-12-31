using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace BadIceCream.Tests
{
    /// <summary>
    /// 敌人 Brain 纯逻辑测试（功能扩展 v4）：
    /// 范围追击（范围内追 / 范围外巡逻 / 封路巡逻）、纯巡逻（不追人）、
    /// 巡逻哨兵（面前看见玩家冲锋、背后/超距/被冰挡视线不冲锋、追不到回到巡逻）。
    /// </summary>
    public class EnemyBrainTests
    {
        private static readonly string[] OpenMap =
        {
            "#########",
            "#.......#",
            "#.......#",
            "#.......#",
            "#.......#",
            "#.......#",
            "#########",
        };

        private readonly List<SO_EnemyConfig> _created = new List<SO_EnemyConfig>();

        [TearDown]
        public void TearDown()
        {
            foreach (SO_EnemyConfig c in _created)
                if (c != null) Object.DestroyImmediate(c);
            _created.Clear();
        }

        private SO_EnemyConfig MakeConfig(EnemyBehavior behavior, int aggroRange = 0, int viewRange = 0)
        {
            var c = ScriptableObject.CreateInstance<SO_EnemyConfig>();
            c.behavior = behavior;
            c.aggroRange = aggroRange;
            c.viewRange = viewRange;
            _created.Add(c);
            return c;
        }

        private static EnemyBrainContext Ctx(LevelGrid grid, Vector2Int cell, Vector2Int playerCell, SO_EnemyConfig config)
        {
            return new EnemyBrainContext(grid, cell, playerCell, config);
        }

        private static int Manhattan(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);

        // ---------- 范围追击 ----------

        [Test]
        public void RangeChaser_InRange_ChasesPlayer()
        {
            var grid = new LevelGrid(OpenMap);
            var cfg = MakeConfig(EnemyBehavior.RangeChaser, aggroRange: 5);
            var brain = new ChaserBrain(cfg);
            var cell = new Vector2Int(5, 4);
            var player = new Vector2Int(2, 2); // 曼哈顿距离 5，正好在范围内

            Vector2Int? next = brain.Decide(Ctx(grid, cell, player, cfg));

            Assert.IsTrue(next.HasValue, "范围内应能追击");
            Assert.AreEqual(Manhattan(cell, player) - 1, Manhattan(next.Value, player), "追击应让距离减少 1");
            Assert.AreEqual("追击中", brain.StateLabel);
        }

        [Test]
        public void RangeChaser_OutOfRange_PatrolsInsteadOfChasing()
        {
            var grid = new LevelGrid(OpenMap);
            var cfg = MakeConfig(EnemyBehavior.RangeChaser, aggroRange: 3);
            var brain = new ChaserBrain(cfg);
            var cell = new Vector2Int(6, 4);
            var player = new Vector2Int(2, 1); // 曼哈顿距离 7 > 3

            Vector2Int? first = brain.Decide(Ctx(grid, cell, player, cfg));
            Assert.AreEqual(new Vector2Int(7, 4), first, "范围外应沿左右巡逻（向右到通道尽头前）");
            Assert.IsTrue(brain.StateLabel.Contains("巡逻"), $"应显示巡逻状态，实际：{brain.StateLabel}");
            Assert.IsFalse(brain.StateLabel.Contains("追击"));

            Vector2Int? second = brain.Decide(Ctx(grid, first.Value, player, cfg));
            Assert.AreEqual(new Vector2Int(6, 4), second, "到边界前掉头往返巡逻");
        }

        [Test]
        public void RangeChaser_ZeroAggroRange_MeansUnlimited()
        {
            var grid = new LevelGrid(OpenMap);
            var cfg = MakeConfig(EnemyBehavior.RangeChaser, aggroRange: 0);
            var brain = new ChaserBrain(cfg);
            var cell = new Vector2Int(6, 4);
            var player = new Vector2Int(1, 1); // 距离 8

            Vector2Int? next = brain.Decide(Ctx(grid, cell, player, cfg));

            Assert.IsTrue(next.HasValue);
            Assert.AreEqual("追击中", brain.StateLabel, "aggroRange=0 表示不限距离");
        }

        [Test]
        public void RangeChaser_PathBlockedByIce_PatrolsInsteadOfWaiting()
        {
            var grid = new LevelGrid(OpenMap);
            var cell = new Vector2Int(3, 3);
            // 把敌人封进 2 格死胡同口袋：从 (3,3) 只能走到 (4,3)，其余方向全被冰封住
            grid.SetIce(new Vector2Int(2, 3), true);
            grid.SetIce(new Vector2Int(3, 2), true);
            grid.SetIce(new Vector2Int(3, 4), true);
            grid.SetIce(new Vector2Int(5, 3), true);
            grid.SetIce(new Vector2Int(4, 2), true);
            grid.SetIce(new Vector2Int(4, 4), true);

            var cfg = MakeConfig(EnemyBehavior.RangeChaser, aggroRange: 10);
            var brain = new ChaserBrain(cfg);
            var player = new Vector2Int(1, 1); // 在范围内但被冰封住追不到

            Vector2Int? next = brain.Decide(Ctx(grid, cell, player, cfg));

            Assert.AreEqual(new Vector2Int(4, 3), next, "追不到时应在可走的口袋里巡逻");
            Assert.IsTrue(brain.StateLabel.Contains("巡逻"), $"封路应转巡逻，实际：{brain.StateLabel}");
        }

        // ---------- 纯巡逻 ----------

        [Test]
        public void Patroller_NeverChases_EvenWhenPlayerIsNearby()
        {
            var grid = new LevelGrid(OpenMap);
            var cfg = MakeConfig(EnemyBehavior.Patroller);
            var brain = new PatrollerBrain();
            var cell = new Vector2Int(3, 1);
            var player = new Vector2Int(1, 3);

            Vector2Int? next = brain.Decide(Ctx(grid, cell, player, cfg));

            Assert.AreEqual(new Vector2Int(4, 1), next, "纯巡逻只按自己的轴走，不会朝玩家转向");
            Assert.IsTrue(brain.StateLabel.Contains("巡逻"));
            Assert.IsFalse(brain.StateLabel.Contains("追击"));
        }

        // ---------- 巡逻哨兵 ----------

        [Test]
        public void Sentry_PlayerInFront_ChargesAndStaysAlerted()
        {
            var grid = new LevelGrid(OpenMap);
            var cfg = MakeConfig(EnemyBehavior.Sentry, viewRange: 6);
            var brain = new SentryBrain(cfg);
            var cell = new Vector2Int(1, 2);
            var player = new Vector2Int(4, 2); // 正前方（面向右）同排 3 格远

            Vector2Int? next = brain.Decide(Ctx(grid, cell, player, cfg));

            Assert.AreEqual(new Vector2Int(2, 2), next, "看见正前方玩家应立刻向玩家走一步");
            Assert.IsTrue(brain.StateLabel.Contains("冲锋"), $"应进入冲锋状态，实际：{brain.StateLabel}");

            // 锁定后即使玩家离开正面视线，也继续追击（直到追不到）
            var movedPlayer = new Vector2Int(1, 4);
            Vector2Int? second = brain.Decide(Ctx(grid, next.Value, movedPlayer, cfg));
            Assert.IsTrue(second.HasValue, "冲锋锁定后应继续追玩家");
            Assert.IsTrue(brain.StateLabel.Contains("冲锋"));
        }

        [Test]
        public void Sentry_PlayerBehind_DoesNotCharge()
        {
            var grid = new LevelGrid(OpenMap);
            var cfg = MakeConfig(EnemyBehavior.Sentry, viewRange: 6);
            var brain = new SentryBrain(cfg);
            var cell = new Vector2Int(3, 2); // 巡逻朝向：右
            var player = new Vector2Int(1, 2); // 在身后（左）

            Vector2Int? next = brain.Decide(Ctx(grid, cell, player, cfg));

            Assert.AreEqual(new Vector2Int(4, 2), next, "背后有人不算看见，继续按巡逻方向走");
            Assert.IsFalse(brain.StateLabel.Contains("冲锋"));
            Assert.IsTrue(brain.StateLabel.Contains("巡逻"));
        }

        [Test]
        public void Sentry_PlayerInFrontButBeyondViewRange_DoesNotCharge()
        {
            var grid = new LevelGrid(OpenMap);
            var cfg = MakeConfig(EnemyBehavior.Sentry, viewRange: 2);
            var brain = new SentryBrain(cfg);
            var cell = new Vector2Int(1, 2);
            var player = new Vector2Int(5, 2); // 同排前方但距离 4 > viewRange 2

            Vector2Int? next = brain.Decide(Ctx(grid, cell, player, cfg));

            Assert.AreEqual(new Vector2Int(2, 2), next, "超距不充电，继续巡逻");
            Assert.IsFalse(brain.StateLabel.Contains("冲锋"));
        }

        [Test]
        public void Sentry_SightBlockedByIce_DoesNotCharge()
        {
            var grid = new LevelGrid(OpenMap);
            var cfg = MakeConfig(EnemyBehavior.Sentry, viewRange: 0);
            var brain = new SentryBrain(cfg);
            var cell = new Vector2Int(1, 2);
            var player = new Vector2Int(4, 2);
            grid.SetIce(new Vector2Int(3, 2), true); // 敌我之间有冰块挡视线

            Vector2Int? next = brain.Decide(Ctx(grid, cell, player, cfg));

            Assert.AreEqual(new Vector2Int(2, 2), next, "视线被冰挡住不算看见，继续巡逻");
            Assert.IsFalse(brain.StateLabel.Contains("冲锋"));
            Assert.IsTrue(brain.StateLabel.Contains("巡逻"));
        }

        [Test]
        public void Sentry_LosesAlert_WhenPathBlocked_ReturnsToPatrol()
        {
            var grid = new LevelGrid(OpenMap);
            var cfg = MakeConfig(EnemyBehavior.Sentry, viewRange: 0);
            var brain = new SentryBrain(cfg);
            var cell = new Vector2Int(1, 2);
            var player = new Vector2Int(4, 2);

            Vector2Int? first = brain.Decide(Ctx(grid, cell, player, cfg));
            Assert.IsTrue(brain.StateLabel.Contains("冲锋"), "先进入冲锋");

            // 把敌人四面封死（上、下、右都放冰，左边是边界墙）：BFS 追不到，应回到巡逻；四面都走不动 → 待机
            grid.SetIce(new Vector2Int(2, 2), true);
            grid.SetIce(new Vector2Int(1, 1), true);
            grid.SetIce(new Vector2Int(1, 3), true);

            Vector2Int? next = brain.Decide(Ctx(grid, cell, player, cfg));

            Assert.IsNull(next, "四面封死时无路可走");
            Assert.AreEqual("待机", brain.StateLabel, "追不到玩家应退出冲锋状态");
        }

        // ---------- 工厂 ----------

        [Test]
        public void Factory_CreatesBrainByBehavior()
        {
            Assert.IsInstanceOf<ChaserBrain>(EnemyBrainFactory.Create(MakeConfig(EnemyBehavior.RangeChaser)));
            Assert.IsInstanceOf<PatrollerBrain>(EnemyBrainFactory.Create(MakeConfig(EnemyBehavior.Patroller)));
            Assert.IsInstanceOf<SentryBrain>(EnemyBrainFactory.Create(MakeConfig(EnemyBehavior.Sentry)));
            Assert.IsInstanceOf<PatrollerBrain>(EnemyBrainFactory.Create(null), "缺配置时退化为纯巡逻，不崩溃");
        }
    }
}
