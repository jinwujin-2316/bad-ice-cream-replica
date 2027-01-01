using System;
using System.Collections.Generic;
using UnityEngine;

namespace BadIceCream
{
    /// <summary>
    /// 网格最短路寻路（L4.3 从 EnemyAI 抽出）：BFS 求 from→to 的第一步，供敌人每步追击调用，
    /// 也供性能基准（PerfBenchmark）与单元测试直接调用。
    /// v9 起支持可选 blocked（其它敌人占位）：BFS 绕开同伴，但终点 to 始终允许进入（敌人要能抓到玩家）。
    /// 说明：每次调用新建 Dictionary/Queue（有少量 GC 分配）；当前规模（13×9、每 0.45s 一步）代价可忽略，
    /// 基准数据见 docs/reports/perf-benchmark.md；若敌人数量级增大再改成「玩家 BFS 距离场」。
    /// </summary>
    public static class GridPathfinder
    {
        private static readonly Vector2Int[] Dirs =
        {
            new Vector2Int(0, -1),
            new Vector2Int(0, 1),
            new Vector2Int(-1, 0),
            new Vector2Int(1, 0),
        };

        /// <summary>BFS 求最短路，返回从 from 出发的第一步；from==to、端点不可走或不可达时返回 null。</summary>
        public static Vector2Int? FindNextStep(LevelGrid grid, Vector2Int from, Vector2Int to,
            Func<Vector2Int, bool> blocked = null)
        {
            if (grid == null || from == to) return null;
            if (!grid.IsWalkable(from) || !grid.IsWalkable(to)) return null;

            var cameFrom = new Dictionary<Vector2Int, Vector2Int>();
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(from);
            cameFrom[from] = from;

            while (queue.Count > 0)
            {
                Vector2Int cur = queue.Dequeue();
                if (cur == to)
                {
                    // 从终点沿 cameFrom 回溯到起点的第一步
                    Vector2Int step = cur;
                    while (cameFrom[step] != from) step = cameFrom[step];
                    return step;
                }

                foreach (Vector2Int d in Dirs)
                {
                    Vector2Int nb = cur + d;
                    if (!grid.IsWalkable(nb) || cameFrom.ContainsKey(nb)) continue;
                    // 终点是玩家格，即使那儿算「占位」也要允许到达（抓人判定）
                    if (nb != to && blocked != null && blocked(nb)) continue;
                    cameFrom[nb] = cur;
                    queue.Enqueue(nb);
                }
            }

            return null;
        }
    }
}
