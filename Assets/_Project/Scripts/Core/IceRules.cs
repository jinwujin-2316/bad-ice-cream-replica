using System;
using System.Collections.Generic;
using UnityEngine;

namespace BadIceCream
{
    /// <summary>空格冰技能这一次会做什么。</summary>
    public enum IceActionType
    {
        None,   // 什么也不做（对着墙 / 边界 / 被角色挡住）
        Break,  // 破坏面前一整路连续的冰块（从贴紧玩家那一格起，沿面向直到遇到非冰格）
        Build,  // 朝面向方向生成一条冰墙
    }

    /// <summary>一次冰技能判定的结果：Break / Build 都用 Cells 表示涉及的格子（从近到远）。</summary>
    public readonly struct IceActionResult
    {
        public readonly IceActionType Type;
        public readonly IReadOnlyList<Vector2Int> Cells;

        private IceActionResult(IceActionType type, IReadOnlyList<Vector2Int> cells)
        {
            Type = type;
            Cells = cells;
        }

        public static IceActionResult Empty => new IceActionResult(IceActionType.None, Array.Empty<Vector2Int>());

        public static IceActionResult Break(List<Vector2Int> cells) => new IceActionResult(IceActionType.Break, cells);

        public static IceActionResult Build(List<Vector2Int> cells) => new IceActionResult(IceActionType.Build, cells);
    }

    /// <summary>
    /// 空格冰技能规则（功能扩展，纯函数，方便 EditMode 直接测）：
    ///   1. 面向方向紧贴的那一格是冰块（地图初始 'B' 或玩家造的冰墙）→ **破坏面前一整路冰**：
    ///      从贴紧那格起沿面向连续遇到的所有冰块都破坏，遇到非冰格（空地 / 墙 / 边界）停止；
    ///      （中间有缺口就只破到缺口前，不隔空破坏）
    ///   2. 否则从正前方那一格起，沿面向方向一路生成冰墙，直到：
    ///        · 地图边界 / 墙 '#' 为止；
    ///        · 已有冰块为止（不覆盖已有冰）；
    ///        · 玩家 / 敌人占据的格子为止（不往玩家敌人身上盖冰，停在它前面）；
    ///        · **水果占据的格子为止，但把该格也纳入冰墙（功能扩展 v8：冰封水果）**——
    ///          冰墙碰到水果时把水果冻在冰块里，射线到此结束，破冰后水果才恢复自由。
    ///   3. 正前方是墙 / 边界 / 玩家或敌人 / 没有可生成格 → None（什么也不发生）。
    /// 不修改网格，只给出「该破坏哪些格 / 该生成哪些格」，由 LevelController 执行。
    /// </summary>
    public static class IceRules
    {
        /// <param name="isOccupiedByActor">玩家 / 敌人占位（会挡住冰墙，停在它前面）。</param>
        /// <param name="isOccupiedByFruit">水果占位（冰墙覆盖该格并冻结水果，然后停止延伸）。</param>
        public static IceActionResult Resolve(LevelGrid grid, Vector2Int playerCell, Vector2Int facing,
            Func<Vector2Int, bool> isOccupiedByActor = null,
            Func<Vector2Int, bool> isOccupiedByFruit = null)
        {
            if (grid == null || facing == Vector2Int.zero) return IceActionResult.Empty;

            Vector2Int front = playerCell + facing;
            if (!grid.InBounds(front)) return IceActionResult.Empty;

            // 贴紧的冰块：破坏面前一整路连续冰（从贴紧那格起，直到不是冰的格子为止）
            if (grid.IsIce(front))
            {
                var iceline = new List<Vector2Int>();
                Vector2Int c = front;
                while (grid.InBounds(c) && grid.IsIce(c))
                {
                    iceline.Add(c);
                    c += facing;
                }
                return IceActionResult.Break(iceline);
            }

            // 正对墙：无事发生
            if (grid.IsWall(front)) return IceActionResult.Empty;

            // 正前方被玩家 / 敌人占着：不往角色身上盖冰
            if (isOccupiedByActor != null && isOccupiedByActor(front)) return IceActionResult.Empty;

            var cells = new List<Vector2Int>();
            Vector2Int cell = front;
            while (grid.InBounds(cell) && !grid.IsWall(cell) && !grid.IsIce(cell)
                   && (isOccupiedByActor == null || !isOccupiedByActor(cell)))
            {
                cells.Add(cell);
                // v8：碰到水果 → 冰墙覆盖水果格把它冻住，射线到此为止（不再往后延伸）
                if (isOccupiedByFruit != null && isOccupiedByFruit(cell)) break;
                cell += facing;
            }

            return cells.Count > 0 ? IceActionResult.Build(cells) : IceActionResult.Empty;
        }
    }
}
