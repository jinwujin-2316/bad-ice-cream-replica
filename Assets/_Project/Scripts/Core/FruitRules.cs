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

        /// <summary>固定顺序：上 / 下 / 左 / 右（格子坐标 row 向下增大）。v12：Leap / IceHop 也复用这套方向。</summary>
        public static readonly Vector2Int[] Directions =
        {
            new Vector2Int(0, -1),
            new Vector2Int(0, 1),
            new Vector2Int(-1, 0),
            new Vector2Int(1, 0),
        };

        /// <summary>v12：马走日的 8 个固定落点顺序（上左→上右→右上→右下→下右→下左→左下→左上）。</summary>
        public static readonly Vector2Int[] KnightOffsets =
        {
            new Vector2Int(-1, -2),
            new Vector2Int(1, -2),
            new Vector2Int(2, -1),
            new Vector2Int(2, 1),
            new Vector2Int(1, 2),
            new Vector2Int(-1, 2),
            new Vector2Int(-2, 1),
            new Vector2Int(-2, -1),
        };

        public const int KnightDirectionCount = 8;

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

        /// <summary>
        /// v12「跃进一格」：从上/下/左/右的 roll 号方向开始，返回第一个「跨过中间 1 格、落点 2 格外」可落脚的格。
        /// 中间格不检查（墙/冰/角色都能越过），落点必须是可走且未被角色占据；都不行返回 null。
        /// </summary>
        public static Vector2Int? PickLeapCell(LevelGrid grid, Vector2Int cell, int roll, Func<Vector2Int, bool> isBlockedByActor = null)
        {
            if (grid == null) return null;

            int start = ((roll % DirectionCount) + DirectionCount) % DirectionCount;
            for (int i = 0; i < DirectionCount; i++)
            {
                Vector2Int dir = Directions[(start + i) % DirectionCount];
                Vector2Int landing = cell + dir * 2;
                if (!grid.IsWalkable(landing)) continue;
                if (isBlockedByActor != null && isBlockedByActor(landing)) continue;
                return landing;
            }
            return null;
        }

        /// <summary>
        /// v12「马走日」：从 8 个 L 形落点的 roll 号方向开始循环尝试，返回第一个可落脚格；都不行返回 null。
        /// 与国际象棋马一致，不检查「蹩马腿」，只看落点是否可走且未被占据。
        /// </summary>
        public static Vector2Int? PickKnightCell(LevelGrid grid, Vector2Int cell, int roll, Func<Vector2Int, bool> isBlockedByActor = null)
        {
            if (grid == null) return null;

            int start = ((roll % KnightDirectionCount) + KnightDirectionCount) % KnightDirectionCount;
            for (int i = 0; i < KnightDirectionCount; i++)
            {
                Vector2Int landing = cell + KnightOffsets[(start + i) % KnightDirectionCount];
                if (!grid.IsWalkable(landing)) continue;
                if (isBlockedByActor != null && isBlockedByActor(landing)) continue;
                return landing;
            }
            return null;
        }

        /// <summary>
        /// v12「遇到冰墙跳跃到冰墙对面」：掷骰方向若紧贴冰墙且冰墙对面（2 格外）可落脚，就跳过冰墙落到对面；
        /// 否则回退 Roam 规则走相邻一格（不是冰墙的墙/被占格照旧顺延尝试其它方向）。
        /// </summary>
        public static Vector2Int? PickIceHopCell(LevelGrid grid, Vector2Int cell, int roll, Func<Vector2Int, bool> isBlockedByActor = null)
        {
            if (grid == null) return null;

            int start = ((roll % DirectionCount) + DirectionCount) % DirectionCount;
            Vector2Int dir = Directions[start];
            Vector2Int adjacent = cell + dir;
            Vector2Int landing = cell + dir * 2;
            if (grid.IsIce(adjacent) && grid.IsWalkable(landing)
                && (isBlockedByActor == null || !isBlockedByActor(landing)))
                return landing;

            return PickNextCell(grid, cell, roll, isBlockedByActor);
        }

        /// <summary>按水果行为分派选落点；Static 恒返回 null。真正的随机 roll 由 Fruit 生成，测试可传固定值复现。</summary>
        public static Vector2Int? PickCellForBehavior(FruitBehavior behavior, LevelGrid grid, Vector2Int cell,
            int roll, Func<Vector2Int, bool> isBlockedByActor = null)
        {
            switch (behavior)
            {
                case FruitBehavior.Roam:
                    return PickNextCell(grid, cell, roll, isBlockedByActor);
                case FruitBehavior.Leap:
                    return PickLeapCell(grid, cell, roll, isBlockedByActor);
                case FruitBehavior.Knight:
                    return PickKnightCell(grid, cell, roll, isBlockedByActor);
                case FruitBehavior.IceHop:
                    return PickIceHopCell(grid, cell, roll, isBlockedByActor);
                default:
                    return null;
            }
        }
    }
}
