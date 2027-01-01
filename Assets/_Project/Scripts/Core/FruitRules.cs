using System;
using UnityEngine;

namespace BadIceCream
{
    /// <summary>
    /// 移动水果的选方向规则（功能扩展 v6，纯逻辑可 EditMode 单测）：
    /// 给一个「随机掷骰」roll ∈ [0,4)，从上/下/左/右里的 roll 号方向开始依次尝试，
    /// 返回第一个「可通行且不被其它角色占据」的相邻格；四个方向都被堵住时返回 null（原地等下一次）。
    /// 真正的随机数由 Fruit 用 UnityEngine.Random.Range(0, 4) 生成，测试可传固定 roll 复现。
    /// </summary>
    public static class FruitRules
    {
        public const int DirectionCount = 4;

        /// <summary>固定顺序：上 / 下 / 左 / 右（格子坐标 row 向下增大）。</summary>
        public static readonly Vector2Int[] Directions =
        {
            new Vector2Int(0, -1),
            new Vector2Int(0, 1),
            new Vector2Int(-1, 0),
            new Vector2Int(1, 0),
        };

        /// <summary>按 roll 起点循环尝试四个方向，返回第一个可走邻格；都不行返回 null。</summary>
        public static Vector2Int? PickNextCell(LevelGrid grid, Vector2Int cell, int roll, Func<Vector2Int, bool> isBlockedByActor = null)
        {
            if (grid == null) return null;

            int start = ((roll % DirectionCount) + DirectionCount) % DirectionCount;
            for (int i = 0; i < DirectionCount; i++)
            {
                Vector2Int dir = Directions[(start + i) % DirectionCount];
                Vector2Int next = cell + dir;
                if (!grid.IsWalkable(next)) continue;
                if (isBlockedByActor != null && isBlockedByActor(next)) continue;
                return next;
            }
            return null;
        }
    }
}
