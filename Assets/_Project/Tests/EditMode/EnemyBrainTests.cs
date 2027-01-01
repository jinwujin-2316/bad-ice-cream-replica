using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace BadIceCream.Tests
{
    /// <summary>
    /// 敌人 Brain 纯逻辑测试（功能扩展 v4/v5）：
    /// 范围追击（范围内追 / 范围外巡逻 / 封路巡逻）、纯巡逻（不追人）、
    /// 哨兵（四向看见玩家 → 2 格快速冲锋 → 技能冷却 → 冷却结束可再次冲锋；超距/冰挡视线不冲）。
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

        private SO_EnemyConfig MakeConfig(EnemyBehavior behavior, int aggroRange = 0, int viewRange = 0,
            int chargeCells = 2, float chargeStepDuration = 0.08f, float chargeCooldown = 2.5f)
        {
            var c = ScriptableObject.CreateInstance<SO_EnemyConfig>();
            c.behavior = behavior;
            c.aggroRange = aggroRange;
            c.viewRange = viewRange;
            c.chargeCells = chargeCells;
            c.chargeStepDuration = chargeStepDuration;
            c.chargeCooldown = chargeCooldown;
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
            Assert.AreEqual(0f, brain.StepIntervalOverride, "范围追击不改写节奏");
            Assert.AreEqual(0f, brain.MoveDurationOverride);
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
            Assert.AreEqual(0f, brain.StepIntervalOverride);
            Assert.AreEqual(0f, brain.MoveDurationOverride);
        }

        // ---------- 巡逻哨兵（v5：四向视野 + 2 格快速冲锋 + 技能冷却） ----------

        [Test]
        public void Sentry_PlayerInAnyOfFourDirections_TriggersCharge()
        {
            var grid = new LevelGrid(OpenMap);
            var cfg = MakeConfig(EnemyBehavior.Sentry, viewRange: 0);
            var enemy = new Vector2Int(4, 3);
            var directions = new[]
            {
                new Vector2Int(1, 0), new Vector2Int(-1, 0),
                new Vector2Int(0, 1), new Vector2Int(0, -1),
            };

            foreach (Vector2Int dir in directions)
            {
                var brain = new SentryBrain(cfg);
                var player = enemy + dir * 2; // 前/后/左/右 各 2 格

                Vector2Int? next = brain.Decide(Ctx(grid, enemy, player, cfg));

                Assert.AreEqual(enemy + dir, next, $"方向 {dir} 看见玩家应朝玩家冲锋第一步");
                Assert.IsTrue(brain.StateLabel.Contains("冲锋"), $"方向 {dir} 应进入冲锋，实际：{brain.StateLabel}");
                Assert.AreEqual(cfg.chargeStepDuration, brain.StepIntervalOverride, "冲锋时步进间隔应为冲锋节奏");
                Assert.AreEqual(cfg.chargeStepDuration, brain.MoveDurationOverride, "冲锋时补间应为冲锋节奏");
            }
        }

        [Test]
        public void Sentry_ChargeIsTwoCells_ThenCooldown_ThenCanChargeAgain()
        {
            var grid = new LevelGrid(OpenMap);
            var cfg = MakeConfig(EnemyBehavior.Sentry, viewRange: 0, chargeCells: 2, chargeStepDuration: 0.08f, chargeCooldown: 2.5f);
            var brain = new SentryBrain(cfg);
            var player = new Vector2Int(5, 2);

            // 第 1 格冲锋
            Vector2Int? d1 = brain.Decide(Ctx(grid, new Vector2Int(1, 2), player, cfg));
            Assert.AreEqual(new Vector2Int(2, 2), d1);
            Assert.IsTrue(brain.StateLabel.Contains("冲锋"));
            Assert.AreEqual(0.08f, brain.StepIntervalOverride, 1e-4f);

            // 第 2 格冲锋（触发冷却）
            Vector2Int? d2 = brain.Decide(Ctx(grid, d1.Value, player, cfg));
            Assert.AreEqual(new Vector2Int(3, 2), d2);
            Assert.IsTrue(brain.StateLabel.Contains("冲锋"));

            // 冷却中：不能再冲锋，只能巡逻
            Vector2Int? d3 = brain.Decide(Ctx(grid, d2.Value, player, cfg));
            Assert.AreEqual(new Vector2Int(4, 2), d3, "冷却期间按巡逻走");
            Assert.IsTrue(brain.StateLabel.Contains("冷却"), $"应显示技能冷却，实际：{brain.StateLabel}");
            Assert.IsFalse(brain.StateLabel.Contains("冲锋"));
            Assert.AreEqual(0f, brain.StepIntervalOverride, "冷却巡逻时回到默认节奏");
            Assert.AreEqual(0f, brain.MoveDurationOverride);

            // 冷却结束后再次看见玩家 → 又能冲锋
            brain.Tick(2.6f);
            Vector2Int? d4 = brain.Decide(Ctx(grid, d3.Value, player, cfg));
            Assert.AreEqual(player, d4, "冷却结束且玩家仍在同排可见 → 再次冲锋");
            Assert.IsTrue(brain.StateLabel.Contains("冲锋"));
            Assert.AreEqual(0.08f, brain.StepIntervalOverride, 1e-4f);
        }

        [Test]
        public void Sentry_PlayerBeyondViewRange_DoesNotCharge()
        {
            var grid = new LevelGrid(OpenMap);
            var cfg = MakeConfig(EnemyBehavior.Sentry, viewRange: 2);
            var brain = new SentryBrain(cfg);
            var cell = new Vector2Int(1, 2);
            var player = new Vector2Int(5, 2); // 同排前方但距离 4 > viewRange 2

            Vector2Int? next = brain.Decide(Ctx(grid, cell, player, cfg));

            Assert.AreEqual(new Vector2Int(2, 2), next, "超距不冲锋，继续巡逻");
            Assert.IsFalse(brain.StateLabel.Contains("冲锋"));
            Assert.IsTrue(brain.StateLabel.Contains("巡逻"));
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
        public void Sentry_InterruptedCharge_EntersCooldown_AndFallsBackToPatrol()
        {
            var grid = new LevelGrid(OpenMap);
            var cfg = MakeConfig(EnemyBehavior.Sentry, viewRange: 0, chargeCells: 2, chargeCooldown: 2f);
            var brain = new SentryBrain(cfg);
            var start = new Vector2Int(1, 2);
            var player = new Vector2Int(4, 2);

            Vector2Int? first = brain.Decide(Ctx(grid, start, player, cfg));
            Assert.AreEqual(new Vector2Int(2, 2), first);
            Assert.IsTrue(brain.StateLabel.Contains("冲锋"), "第一步进入冲锋");

            // 冲锋第 2 格之前，把敌人所在 (2,2) 四面封死：追不到玩家 → 中断冲锋并进入冷却
            foreach (Vector2Int d in new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) })
                grid.SetIce(first.Value + d, true);

            Vector2Int? next = brain.Decide(Ctx(grid, first.Value, player, cfg));

            Assert.IsNull(next, "四面封死时无路可走");
            Assert.IsTrue(brain.StateLabel.Contains("冷却"), $"冲锋被中断应进入冷却，实际：{brain.StateLabel}");
            Assert.IsFalse(brain.StateLabel.Contains("冲锋"));
        }

        [Test]
        public void Sentry_AfterCharge_PatrolContinuesInChargeDirection()
        {
            var grid = new LevelGrid(OpenMap);
            var cfg = MakeConfig(EnemyBehavior.Sentry, viewRange: 0, chargeCells: 2, chargeStepDuration: 0.08f, chargeCooldown: 2.5f);

            // 场景 1：玩家在哨兵身后（左侧）→ 向左冲锋 2 格 → 之后应继续向左巡逻，而不是掉头往回走
            var brainLeft = new SentryBrain(cfg);
            var playerLeft = new Vector2Int(1, 2);
            Vector2Int? l1 = brainLeft.Decide(Ctx(grid, new Vector2Int(5, 2), playerLeft, cfg));
            Assert.AreEqual(new Vector2Int(4, 2), l1);
            Vector2Int? l2 = brainLeft.Decide(Ctx(grid, l1.Value, playerLeft, cfg));
            Assert.AreEqual(new Vector2Int(3, 2), l2);
            Vector2Int? l3 = brainLeft.Decide(Ctx(grid, l2.Value, playerLeft, cfg));
            Assert.AreEqual(new Vector2Int(2, 2), l3, "冲锋结束后应沿冲锋方向（向左）继续巡逻，不能掉头向右");
            Assert.IsTrue(brainLeft.StateLabel.Contains("冷却"));

            // 场景 2：玩家在哨兵上方 → 向上冲锋 2 格 → 之后继续向上巡逻
            var brainUp = new SentryBrain(cfg);
            var playerUp = new Vector2Int(2, 1);
            Vector2Int? u1 = brainUp.Decide(Ctx(grid, new Vector2Int(2, 5), playerUp, cfg));
            Assert.AreEqual(new Vector2Int(2, 4), u1);
            Vector2Int? u2 = brainUp.Decide(Ctx(grid, u1.Value, playerUp, cfg));
            Assert.AreEqual(new Vector2Int(2, 3), u2);
            Vector2Int? u3 = brainUp.Decide(Ctx(grid, u2.Value, playerUp, cfg));
            Assert.AreEqual(new Vector2Int(2, 2), u3, "纵向冲锋结束后应沿竖直冲锋方向继续巡逻（不是切回左右）");
            Assert.IsTrue(brainUp.StateLabel.Contains("冷却"));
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

        // ---------- 多玩家目标（功能扩展 v7） ----------

        [Test]
        public void RangeChaser_TwoPlayers_ChasesNearestOne()
        {
            var grid = new LevelGrid(OpenMap);
            var cfg = MakeConfig(EnemyBehavior.RangeChaser, aggroRange: 2);
            var brain = new ChaserBrain(cfg);
            var cell = new Vector2Int(4, 4);
            var p1 = new Vector2Int(1, 1); // 曼哈顿距离 6，范围外
            var p2 = new Vector2Int(4, 2); // 曼哈顿距离 2，范围内且最近

            var ctx = new EnemyBrainContext(grid, cell, new[] { p1, p2 }, cfg);
            Vector2Int? next = brain.Decide(ctx);

            Assert.AreEqual(new Vector2Int(4, 3), next, "应追最近的 P2（向上走一格）");
            Assert.AreEqual("追击中", brain.StateLabel);
        }

        [Test]
        public void RangeChaser_TwoPlayers_NearestOutOfRange_Patrols()
        {
            var grid = new LevelGrid(OpenMap);
            var cfg = MakeConfig(EnemyBehavior.RangeChaser, aggroRange: 1);
            var brain = new ChaserBrain(cfg);
            var cell = new Vector2Int(4, 4);
            var p1 = new Vector2Int(1, 1); // 距离 6
            var p2 = new Vector2Int(4, 2); // 距离 2：最近但仍超出 aggroRange=1

            var ctx = new EnemyBrainContext(grid, cell, new[] { p1, p2 }, cfg);
            brain.Decide(ctx);

            Assert.IsTrue(brain.StateLabel.Contains("巡逻"), $"最近玩家不在范围内时应巡逻，实际：{brain.StateLabel}");
            Assert.IsFalse(brain.StateLabel.Contains("追击"));
        }

        [Test]
        public void Sentry_TwoPlayers_ChargesTheVisibleOne()
        {
            var grid = new LevelGrid(OpenMap);
            var cfg = MakeConfig(EnemyBehavior.Sentry, viewRange: 5, chargeCells: 2, chargeStepDuration: 0.08f, chargeCooldown: 2.5f);
            var brain = new SentryBrain(cfg);
            var cell = new Vector2Int(4, 4);
            var p1 = new Vector2Int(1, 1); // 斜向：不同行不同列，看不见
            var p2 = new Vector2Int(7, 4); // 同一行、距离 3 ≤ 5、无遮挡：看得见

            var ctx = new EnemyBrainContext(grid, cell, new[] { p1, p2 }, cfg);
            Vector2Int? next = brain.Decide(ctx);

            Assert.AreEqual(new Vector2Int(5, 4), next, "应向看得见的 P2（右侧）冲锋");
            Assert.IsTrue(brain.StateLabel.Contains("冲锋"), $"应进入冲锋状态，实际：{brain.StateLabel}");
        }

        [Test]
        public void Sentry_TwoVisiblePlayers_ChargesNearestOne()
        {
            var grid = new LevelGrid(OpenMap);
            var cfg = MakeConfig(EnemyBehavior.Sentry, viewRange: 5, chargeCells: 2, chargeStepDuration: 0.08f, chargeCooldown: 2.5f);
            var brain = new SentryBrain(cfg);
            var cell = new Vector2Int(4, 4);
            var p1 = new Vector2Int(4, 1); // 上方，距离 3
            var p2 = new Vector2Int(4, 5); // 下方，距离 1（更近）

            var ctx = new EnemyBrainContext(grid, cell, new[] { p1, p2 }, cfg);
            Vector2Int? next = brain.Decide(ctx);

            Assert.AreEqual(new Vector2Int(4, 5), next, "两个都看得见时应冲最近的 P2（向下）");
        }

    }
}
