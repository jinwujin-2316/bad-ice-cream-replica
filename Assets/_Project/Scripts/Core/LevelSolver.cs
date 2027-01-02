using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace BadIceCream
{
    /// <summary>一次关卡求解的结果（L4.1 输出指标）。</summary>
    public sealed class SolveResult
    {
        public bool Solved;                 // 是否找到解
        public int Moves = -1;              // 最少移动步数（1 步 = 走一格）；未解出为 -1
        public int StatesExplored;          // BFS 展开的状态数（(玩家位置, 剩余水果集合) 去重后）
        public long ElapsedMs;              // 求解耗时（毫秒）
        public string MoveSequence = "";    // 最优路线，如 "DDLLUU"（U 上 / D 下 / L 左 / R 右）
        public string Note = "";            // 未解出原因：不可解 / 超过状态上限
        public List<Vector2Int> Path = new List<Vector2Int>();  // 起点→终点的格子序列（长度 = Moves + 1）
    }

    /// <summary>
    /// L4.1 关卡可解性求解器（最小闭环）：给定一张字符地图，算出「在无敌人、冰砖不可通行」规则下
    /// 吃完所有水果所需的最少移动步数，并给出最优路线、搜索状态数与耗时。
    ///
    /// 模型与口径（写报告时要讲清楚）：
    ///   · 状态 = (玩家所在格, 剩余水果集合 bitmask)；水果走过即吃掉，所以「经过水果」自动计入收集
    ///   · 关卡 fruitSpawns 里的水果按「出生格」计入（功能扩展 v6；不建模水果会移动，移动水果只作参考线）
    ///   · 可通行格 = 地图内且不是 '#'、不是 'B'（不建模空格破冰/造冰技能：初始冰砖按障碍处理；
    ///     游戏已支持冰技能后，本结果应理解为「不使用冰技能、无敌人」时的纯移动最优参考线）
    ///   · 不建模敌人：实际游玩时为了躲敌人只会走 ≥ 最少步数（可用冰技能改变路线，不改变参考线口径）
    ///   · 上限：展开状态数超过 maxStates 就停，如实报「未能在上限内求解」，不假装有结论
    ///   · 确定性：邻居按 上→下→左→右 固定顺序入队，同样的地图永远得到同样的步数和路线
    /// </summary>
    public static class LevelSolver
    {
        public const int DefaultMaxStates = 2_000_000;

        private const int CellBits = 20;
        private const long CellMask = (1L << CellBits) - 1;
        private const int MaxFruits = 30;

        private static readonly Vector2Int[] Dirs =
        {
            new Vector2Int(0, -1), // U 上（row 减小）
            new Vector2Int(0, 1),  // D 下
            new Vector2Int(-1, 0), // L 左
            new Vector2Int(1, 0),  // R 右
        };
        private static readonly char[] DirChars = { 'U', 'D', 'L', 'R' };

        public static SolveResult Solve(SO_LevelConfig level, int maxStates = DefaultMaxStates)
        {
            if (level == null) return new SolveResult { Note = "关卡资产为空" };

            // 功能扩展 v6：关卡里额外摆放的水果（fruitSpawns）也计入水果集合——按其出生格当静态水果处理
            Vector2Int[] extraFruits = null;
            if (level.fruitSpawns != null && level.fruitSpawns.Length > 0)
            {
                var list = new List<Vector2Int>();
                foreach (FruitSpawn spawn in level.fruitSpawns)
                    if (spawn != null) list.Add(new Vector2Int(spawn.x, spawn.y));
                if (list.Count > 0) extraFruits = list.ToArray();
            }
            return Solve(level.grid, maxStates, extraFruits);
        }

        /// <summary>
        /// 功能扩展 v11：按水果波次顺序分阶段求解（与真实规则一致：上一波吃干净后才生成下一波）。
        /// 每一波以「上一波结束时的玩家格」为起点，拼接最优路线；总水果数、路线与得分口径与单波模型相同。
        /// </summary>
        public static SolveResult SolveWaves(SO_LevelConfig level, SO_GameConfig config = null, int maxStates = DefaultMaxStates)
        {
            if (level == null) return new SolveResult { Note = "关卡资产为空" };

            var waves = FruitWaveRules.BuildWaves(CollectFruitCells(level.grid), level.fruitSpawns, config);
            var watch = Stopwatch.StartNew();
            var combined = new SolveResult();
            var allMoves = new System.Text.StringBuilder();
            Vector2Int? start = null;

            for (int i = 0; i < waves.Count; i++)
            {
                // 地图 'F' 只属于第 1 波（defaultFruit 波）；后续波只求解该波 fruitSpawns 的水果，
                // 否则会把上一波已吃掉的地图水果重复计入，导致理论步数与真实分波规则不一致
                Vector2Int[] extra = waves[i].SpawnCells.ToArray();
                SolveResult phase = Solve(level.grid, maxStates, extra, start, i == 0);
                combined.StatesExplored += phase.StatesExplored;
                if (!phase.Solved)
                {
                    combined.Note = $"第 {i + 1} 波（{waves[i].TypeId}）不可解：{phase.Note}";
                    return Finish(combined, watch);
                }
                allMoves.Append(phase.MoveSequence);
                start = phase.Path[phase.Path.Count - 1];
            }

            if (waves.Count == 0)
            {
                combined.Note = "关卡里没有水果波次";
                return Finish(combined, watch);
            }

            combined.Solved = true;
            combined.Moves = allMoves.Length;
            combined.MoveSequence = allMoves.ToString();
            combined.Path = BuildPath(level.grid, combined.MoveSequence);
            return Finish(combined, watch);
        }

        private static List<Vector2Int> CollectFruitCells(string[] grid)
        {
            var cells = new List<Vector2Int>();
            if (grid == null) return cells;
            for (int row = 0; row < grid.Length; row++)
            {
                string line = grid[row];
                if (string.IsNullOrEmpty(line)) continue;
                for (int col = 0; col < line.Length; col++)
                    if (line[col] == 'F') cells.Add(new Vector2Int(col, row));
            }
            return cells;
        }

        private static List<Vector2Int> BuildPath(string[] grid, string moveSequence)
        {
            var path = new List<Vector2Int>();
            if (grid == null || grid.Length == 0 || string.IsNullOrEmpty(grid[0])) return path;
            int height = grid.Length;
            int width = grid[0].Length;
            int pCell = -1;
            for (int row = 0; row < height; row++)
                for (int col = 0; col < width; col++)
                    if (grid[row][col] == 'P') pCell = row * width + col;
            if (pCell < 0) return path;

            path.Add(new Vector2Int(pCell % width, pCell / width));
            foreach (char m in moveSequence)
            {
                int d = System.Array.IndexOf(DirChars, m);
                if (d < 0) continue;
                int col = pCell % width + Dirs[d].x;
                int row = pCell / width + Dirs[d].y;
                pCell = row * width + col;
                path.Add(new Vector2Int(col, row));
            }
            return path;
        }

        public static SolveResult Solve(string[] grid, int maxStates = DefaultMaxStates,
            Vector2Int[] extraFruitCells = null, Vector2Int? startCell = null, bool includeMapFruits = true)
        {
            var watch = Stopwatch.StartNew();
            var result = new SolveResult();

            if (grid == null || grid.Length == 0)
            {
                result.Note = "地图为空";
                return Finish(result, watch);
            }

            int height = grid.Length;
            int width = grid[0].Length;
            int fruitCount = 0;
            bool hasPlayer = false;
            int playerCell = -1;

            // 每个格子若含水果，记录它的 bit 下标；否则 -1
            var fruitBit = new int[width * height];
            for (int i = 0; i < fruitBit.Length; i++) fruitBit[i] = -1;

            for (int row = 0; row < height; row++)
            {
                string line = grid[row];
                if (string.IsNullOrEmpty(line) || line.Length != width)
                {
                    result.Note = $"第 {row + 1} 行长度与第 1 行不一致";
                    return Finish(result, watch);
                }

                for (int col = 0; col < width; col++)
                {
                    char ch = line[col];
                    int cell = row * width + col;
                    if (ch == 'P')
                    {
                        hasPlayer = true;
                        playerCell = cell;
                    }
                    else if (ch == 'F' && includeMapFruits)
                    {
                        if (fruitCount >= MaxFruits)
                        {
                            result.Note = $"水果数量超过 {MaxFruits}，超出该求解器模型上限";
                            return Finish(result, watch);
                        }
                        fruitBit[cell] = fruitCount++;
                    }
                }
            }

            // 额外水果（关卡 fruitSpawns）按出生格并入水果集合
            if (extraFruitCells != null)
            {
                foreach (Vector2Int pos in extraFruitCells)
                {
                    if (pos.x < 0 || pos.x >= width || pos.y < 0 || pos.y >= height) continue;
                    int cell = pos.y * width + pos.x;
                    if (fruitBit[cell] >= 0) continue;   // 该格本来就是水果
                    if (fruitCount >= MaxFruits)
                    {
                        result.Note = $"水果数量超过 {MaxFruits}，超出该求解器模型上限";
                        return Finish(result, watch);
                    }
                    fruitBit[cell] = fruitCount++;
                }
            }

            if (startCell.HasValue)
            {
                if (startCell.Value.x < 0 || startCell.Value.x >= width || startCell.Value.y < 0 || startCell.Value.y >= height)
                {
                    result.Note = "阶段起点超出地图范围";
                    return Finish(result, watch);
                }
                playerCell = startCell.Value.y * width + startCell.Value.x;
                hasPlayer = true;
            }

            if (!hasPlayer) { result.Note = "地图里没有玩家出生点 P"; return Finish(result, watch); }
            if (fruitCount == 0) { result.Note = "本波没有水果"; return Finish(result, watch); }

            int fullMask = (1 << fruitCount) - 1;
            long start = Pack(playerCell, fullMask);

            var parents = new Dictionary<long, long> { { start, -1 } };
            var parentMove = new Dictionary<long, char>();
            var queue = new Queue<long>();
            queue.Enqueue(start);

            long goal = -1;
            int explored = 0;

            while (queue.Count > 0)
            {
                long state = queue.Dequeue();
                explored++;
                if (explored > maxStates)
                {
                    result.StatesExplored = explored - 1;
                    result.Note = $"状态数超过上限 {maxStates}，未能在上限内求解（已展开 {explored - 1} 个状态）";
                    return Finish(result, watch);
                }

                int cell = (int)(state & CellMask);
                int mask = (int)(state >> CellBits);
                if (mask == 0)
                {
                    goal = state;
                    break;
                }

                int col0 = cell % width;
                int row0 = cell / width;

                for (int d = 0; d < Dirs.Length; d++)
                {
                    int nc = col0 + Dirs[d].x;
                    int nr = row0 + Dirs[d].y;
                    if (nc < 0 || nr < 0 || nc >= width || nr >= height) continue;

                    char ch = grid[nr][nc];
                    if (ch == '#' || ch == 'B') continue;     // 墙 / 冰砖当前都不可通行

                    int nCell = nr * width + nc;
                    int nMask = mask;
                    int bit = fruitBit[nCell];
                    if (bit >= 0) nMask &= ~(1 << bit);

                    long next = Pack(nCell, nMask);
                    if (parents.ContainsKey(next)) continue;

                    parents[next] = state;
                    parentMove[next] = DirChars[d];
                    queue.Enqueue(next);
                }
            }

            result.StatesExplored = explored;

            if (goal < 0)
            {
                result.Note = "不可解：存在无法到达的水果（无敌人模型下）";
                return Finish(result, watch);
            }

            // 回溯出最优路线
            var moves = new List<char>();
            long cur = goal;
            while (parents[cur] != -1)
            {
                moves.Add(parentMove[cur]);
                cur = parents[cur];
            }
            moves.Reverse();

            result.Solved = true;
            result.Moves = moves.Count;
            result.MoveSequence = new string(moves.ToArray());
            result.Path = new List<Vector2Int>(moves.Count + 1);

            int pCell = playerCell;
            result.Path.Add(new Vector2Int(pCell % width, pCell / width));
            for (int i = 0; i < moves.Count; i++)
            {
                int d = System.Array.IndexOf(DirChars, moves[i]);
                int col = pCell % width + Dirs[d].x;
                int row = pCell / width + Dirs[d].y;
                pCell = row * width + col;
                result.Path.Add(new Vector2Int(col, row));
            }

            return Finish(result, watch);
        }

        private static long Pack(int cell, int mask) => ((long)mask << CellBits) | (uint)cell;

        private static SolveResult Finish(SolveResult result, Stopwatch watch)
        {
            watch.Stop();
            result.ElapsedMs = watch.ElapsedMilliseconds;
            return result;
        }
    }
}
