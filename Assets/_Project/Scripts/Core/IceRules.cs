using System;
using System.Collections.Generic;
using UnityEngine;

namespace BadIceCream
{
    /// <summary>空格冰技能这一次会做什么。</summary>
    public enum IceActionType
    {
        None,   // 什么也不做（对着墙 / 边界 / 被角色挡住）
        Break,  // 破坏贴紧玩家、正前方相邻的那块冰
        Build,  // 朝面向方向生成一条冰墙
    }

    /// <summary>一次冰技能判定的结果：Break 带 Target；Build 带 Cells（从近到远的格子序列）。</summary>
    public readonly struct IceActionResult
    {
        public readonly IceActionType Type;
        public readonly Vector2Int Target;
        public readonly IReadOnlyList<Vector2Int> Cells;

        private IceActionResult(IceActionType type, Vector2Int target, IReadOnlyList<Vector2Int> cells)
        {
            Type = type;
            Target = target;
            Cells = cells;
        }

        public static IceActionResult Empty => new IceActionResult(IceActionType.None, default(Vector2Int), Array.Empty<Vector2Int>());

        public static IceActionResult Break(Vector2Int cell) => new IceActionResult(IceActionType.Break, cell, Array.Empty<Vector2Int>());

        public static IceActionResult Build(List<Vector2Int> cells) => new IceActionResult(IceActionType.Build, default(Vector2Int), cells);
    }

    /// <summary>
    /// 空格冰技能规则（功能扩展，纯函数，方便 EditMode 直接测）：
    ///   1. 面向方向紧贴的那一格是冰块（地图初始 'B' 或玩家生成的冰墙）→ 破坏它（Break）；
    ///   2. 否则从正前方那一格起，沿面向方向一路生成冰墙，直到：
    ///        · 地图边界 / 墙 '#' 为止；
    ///        · 已有冰块为止（不覆盖已有冰）；
    ///        · 被水果 / 敌人等角色占据的格子为止（不把水果敌人冻进冰里，停在它前面）。
    ///   3. 正前方是墙 / 边界 / 被占 / 没有可生成格 → None（什么也不发生）。
    /// 不修改网格，只给出「该破坏哪格 / 该生成哪些格」，由 LevelController 执行。
    /// </summary>
    public static class IceRules
    {
        public static IceActionResult Resolve(LevelGrid grid, Vector2Int playerCell, Vector2Int facing,
            Func<Vector2Int, bool> isOccupiedByActor = null)
        {
            if (grid == null || facing == Vector2Int.zero) return IceActionResult.Empty;

            Vector2Int front = playerCell + facing;
            if (!grid.InBounds(front)) return IceActionResult.Empty;

            // 贴紧的冰块：破坏
            if (grid.IsIce(front)) return IceActionResult.Break(front);

            // 正对墙：无事发生
            if (grid.IsWall(front)) return IceActionResult.Empty;

            // 正前方被水果/敌人占着：不往角色身上盖冰
            if (isOccupiedByActor != null && isOccupiedByActor(front)) return IceActionResult.Empty;

            var cells = new List<Vector2Int>();
            Vector2Int cell = front;
            while (grid.InBounds(cell) && !grid.IsWall(cell) && !grid.IsIce(cell)
                   && (isOccupiedByActor == null || !isOccupiedByActor(cell)))
            {
                cells.Add(cell);
                cell += facing;
            }

            return cells.Count > 0 ? IceActionResult.Build(cells) : IceActionResult.Empty;
        }
    }
}
