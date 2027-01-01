using System;
using UnityEngine;

namespace BadIceCream
{
    /// <summary>巡逻轴：左右（Horizontal）或 上下（Vertical）。</summary>
    public enum PatrolAxis
    {
        Horizontal,
        Vertical,
    }

    /// <summary>一个敌人的巡逻状态：是否在巡逻、沿哪条轴、当前朝正向还是负向（+1 右/下，-1 左/上）。</summary>
    public struct PatrolState
    {
        public bool Active;
        public PatrolAxis Axis;
        public int Direction;

        public void Reset()
        {
            Active = false;
            Axis = PatrolAxis.Horizontal;
            Direction = 1;
        }
    }

    /// <summary>
    /// 敌人巡逻规则（功能扩展，纯函数，方便 EditMode 直接测）：
    /// 当 GridPathfinder 找不到通往玩家的路（被墙 / 冰墙 / 地图边界封死）时，敌人改为**原地巡逻**：
    ///   · 优先沿水平方向（左右）巡逻：只要左右至少有一格可走；
    ///   · 水平完全走不动（两侧都是墙/冰/边界）时改沿竖直方向（上下）；
    ///   · 两个方向都走不动就停在原地（Active = false）；
    ///   · 巡逻时一直沿当前朝向走，前方被挡（走到通道尽头，或被玩家新造的冰挡住）就掉头；
    ///   · 当前轴两端都被堵死时尝试换另一条轴，仍不行则停在原地；
    ///   · 每步都会重新检查网格，所以玩家破冰开路后 EnemyAI 会重新用 BFS 追击（并 Reset 本状态）。
    /// 不修改网格，只给出下一步该走哪一格。
    /// </summary>
    public static class PatrolRules
    {
        private static readonly Vector2Int Right = new Vector2Int(1, 0);
        private static readonly Vector2Int Left = new Vector2Int(-1, 0);
        private static readonly Vector2Int Down = new Vector2Int(0, 1);
        private static readonly Vector2Int Up = new Vector2Int(0, -1);

        /// <summary>开始巡逻：优先左右，其次上下；两个方向都无路可走返回 false（保持原地）。</summary>
        public static bool TryActivate(LevelGrid grid, Vector2Int cell, ref PatrolState state,
            Func<Vector2Int, bool> blocked = null)
        {
            if (grid == null)
            {
                state.Active = false;
                return false;
            }

            if (IsFree(grid, cell + Right, blocked) || IsFree(grid, cell + Left, blocked))
            {
                state.Axis = PatrolAxis.Horizontal;
                state.Direction = IsFree(grid, cell + Right, blocked) ? 1 : -1;
                state.Active = true;
                return true;
            }

            if (IsFree(grid, cell + Down, blocked) || IsFree(grid, cell + Up, blocked))
            {
                state.Axis = PatrolAxis.Vertical;
                state.Direction = IsFree(grid, cell + Down, blocked) ? 1 : -1;
                state.Active = true;
                return true;
            }

            state.Active = false;
            return false;
        }

        /// <summary>巡逻的下一步：沿当前朝向走；前方被挡就掉头；掉头也不行就换轴；都不行返回 null 并停止巡逻。</summary>
        public static Vector2Int? NextStep(LevelGrid grid, Vector2Int cell, ref PatrolState state,
            Func<Vector2Int, bool> blocked = null)
        {
            if (grid == null) return null;

            if (!state.Active && !TryActivate(grid, cell, ref state, blocked)) return null;

            Vector2Int step = Forward(cell, state);
            if (IsFree(grid, step, blocked)) return step;

            // 前方被挡（走到头 / 被新冰或其它敌人挡住）：掉头
            state.Direction = -state.Direction;
            step = Forward(cell, state);
            if (IsFree(grid, step, blocked)) return step;

            // 当前轴两端都堵死：换另一条轴
            if (!TrySwitchAxis(grid, cell, ref state, blocked))
            {
                state.Active = false;
                return null;
            }

            step = Forward(cell, state);
            return IsFree(grid, step, blocked) ? step : (Vector2Int?)null;
        }

        private static bool IsFree(LevelGrid grid, Vector2Int cell, Func<Vector2Int, bool> blocked)
        {
            return grid.IsWalkable(cell) && (blocked == null || !blocked(cell));
        }

        private static Vector2Int Forward(Vector2Int cell, PatrolState state)
        {
            if (state.Axis == PatrolAxis.Horizontal)
                return cell + new Vector2Int(state.Direction, 0);
            return cell + new Vector2Int(0, state.Direction);
        }

        private static bool TrySwitchAxis(LevelGrid grid, Vector2Int cell, ref PatrolState state,
            Func<Vector2Int, bool> blocked)
        {
            if (state.Axis == PatrolAxis.Horizontal)
            {
                if (IsFree(grid, cell + Down, blocked) || IsFree(grid, cell + Up, blocked))
                {
                    state.Axis = PatrolAxis.Vertical;
                    state.Direction = IsFree(grid, cell + Down, blocked) ? 1 : -1;
                    return true;
                }
                return false;
            }

            if (IsFree(grid, cell + Right, blocked) || IsFree(grid, cell + Left, blocked))
            {
                state.Axis = PatrolAxis.Horizontal;
                state.Direction = IsFree(grid, cell + Right, blocked) ? 1 : -1;
                return true;
            }
            return false;
        }
    }
}
