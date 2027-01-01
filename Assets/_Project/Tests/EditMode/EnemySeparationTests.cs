using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace BadIceCream.Tests
{
    /// <summary>
    /// 功能扩展 v9（敌人相互识别，不重叠）纯逻辑测试：
    /// EnemyBrainContext.EnemyCells、GridPathfinder / PatrolRules 绕开同伴，
    /// 及 ChaserBrain / SentryBrain 在同伴挡路时不走重叠格（玩家格仍允许进入以判定抓人）。
    /// </summary>
    public class EnemySeparationTests
    {
        private static readonly string[] OpenMap =
        {
            "#######",
            "#.....#",
            "#.....#",
            "#.....#",
            "#######",
        };

        private readonly List<SO_EnemyConfig> _created = new List<SO_EnemyConfig>();

        [TearDown]
        public void TearDown()
        {
            foreach (SO_EnemyConfig c in _created)
                if (c != null) Object.DestroyImmediate(c);
            _created.Clear();
        }

        private SO_EnemyConfig MakeConfig(EnemyBehavior behavior)
        {
            var c = ScriptableObject.CreateInstance<SO_EnemyConfig>();
            c.enemyId = "EN_Sep";
            c.behavior = behavior;
            c.aggroRange = 0;
            c.viewRange = 0;
            c.chargeCells = 2;
            c.chargeStepDuration = 0.08f;
            c.chargeCooldown = 0f;
            _created.Add(c);
            return c;
        }

        [Test]
        public void Context_IsBlockedByEnemy_DetectsOnlyOtherEnemyCells()
        {
            var grid = new LevelGrid(OpenMap);
            var ctx = new EnemyBrainContext(grid, new Vector2Int(2, 2), new[] { new Vector2Int(5, 2) },
                MakeConfig(EnemyBehavior.Patroller), new[] { new Vector2Int(3, 2), new Vector2Int(4, 3) });

            Assert.IsTrue(ctx.IsBlockedByEnemy(new Vector2Int(3, 2)));
            Assert.IsTrue(ctx.IsBlockedByEnemy(new Vector2Int(4, 3)));
            Assert.IsFalse(ctx.IsBlockedByEnemy(new Vector2Int(2, 2)));
            Assert.IsFalse(ctx.IsBlockedByEnemy(new Vector2Int(5, 2)), "玩家格不是其它敌人格");

            var legacy = new EnemyBrainContext(grid, new Vector2Int(2, 2), new Vector2Int(5, 2), null);
            Assert.IsFalse(legacy.IsBlockedByEnemy(new Vector2Int(3, 2)), "旧构造无同伴信息，默认不挡");
        }

        [Test]
        public void Pathfinder_RoutesAroundOtherEnemy_ButStillReachesPlayerCell()
        {
            var grid = new LevelGrid(OpenMap);
            var from = new Vector2Int(1, 2);
            var blocked = new Vector2Int(3, 2);

            Vector2Int? step = GridPathfinder.FindNextStep(grid, from, new Vector2Int(5, 2), c => c == blocked);

            Assert.IsTrue(step.HasValue, "同伴只挡一格时仍应能绕路追击");
            Assert.AreNotEqual(blocked, step.Value, "第一步不得踏上同伴格");
            Assert.AreNotEqual(new Vector2Int(2, 2), step.Value, "不应朝被堵的直线走");

            // 同伴把目标格完全围死时返回 null（不会叠上去）
            var enclose = new[] { new Vector2Int(3, 2), new Vector2Int(2, 1), new Vector2Int(2, 3), new Vector2Int(1, 2) };
            Assert.IsNull(GridPathfinder.FindNextStep(grid, from, new Vector2Int(5, 2),
                c => System.Array.IndexOf(enclose, c) >= 0));

            // 终点是玩家格：即使 blocked 把玩家格也算占位，也要允许踏入抓人
            Assert.AreEqual(new Vector2Int(2, 2),
                GridPathfinder.FindNextStep(grid, from, new Vector2Int(2, 2), c => c == new Vector2Int(2, 2)));
        }

        [Test]
        public void PatrolRules_AvoidsOtherEnemy_FlipsOrSwitchesAxis()
        {
            var grid = new LevelGrid(OpenMap);
            var blocked = new Vector2Int(3, 2);

            // 朝右巡逻，前方是同伴 → 掉头向左
            var patrol = new PatrolState { Active = true, Axis = PatrolAxis.Horizontal, Direction = 1 };
            Assert.AreEqual(new Vector2Int(1, 2),
                PatrolRules.NextStep(grid, new Vector2Int(2, 2), ref patrol, c => c == blocked));
            Assert.AreEqual(-1, patrol.Direction);

            // 左右都被同伴/障碍堵死 → 激活时改走竖直轴
            var bothSides = new[] { new Vector2Int(1, 2), new Vector2Int(3, 2) };
            var state = new PatrolState();
            Assert.IsTrue(PatrolRules.TryActivate(grid, new Vector2Int(2, 2), ref state,
                c => System.Array.IndexOf(bothSides, c) >= 0));
            Assert.AreEqual(PatrolAxis.Vertical, state.Axis);
        }

        [Test]
        public void ChaserBrain_AvoidsOtherEnemy_WhileChasing()
        {
            var grid = new LevelGrid(OpenMap);
            var cfg = MakeConfig(EnemyBehavior.RangeChaser);
            var brain = new ChaserBrain(cfg);
            var ctx = new EnemyBrainContext(grid, new Vector2Int(2, 2), new[] { new Vector2Int(5, 2) }, cfg,
                new[] { new Vector2Int(3, 2) });

            Vector2Int? next = brain.Decide(ctx);

            Assert.IsTrue(next.HasValue, "应绕开同伴继续追击，而不是原地不动");
            Assert.AreNotEqual(new Vector2Int(3, 2), next.Value, "追击不得踩到同伴格");
            Assert.AreEqual("追击中", brain.StateLabel);
        }

        [Test]
        public void SentryBrain_ChargeAvoidsOtherEnemy()
        {
            var grid = new LevelGrid(OpenMap);
            var cfg = MakeConfig(EnemyBehavior.Sentry);
            var brain = new SentryBrain(cfg);
            var ctx = new EnemyBrainContext(grid, new Vector2Int(2, 2), new[] { new Vector2Int(5, 2) }, cfg,
                new[] { new Vector2Int(3, 2) });

            Vector2Int? next = brain.Decide(ctx);

            Assert.IsTrue(next.HasValue, "视野内发现玩家但直线有同伴，应绕路冲锋/巡逻");
            Assert.AreNotEqual(new Vector2Int(3, 2), next.Value, "冲锋不得踩到同伴格");
        }
    }
}
