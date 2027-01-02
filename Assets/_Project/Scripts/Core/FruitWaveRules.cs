using System;
using System.Collections.Generic;
using UnityEngine;

namespace BadIceCream
{
    /// <summary>一波水果：按同一种 SO_FruitConfig 归组，含该波全部计划出生格。</summary>
    public sealed class FruitWave
    {
        public SO_FruitConfig Type;
        public readonly List<Vector2Int> SpawnCells = new List<Vector2Int>();

        public int Count => SpawnCells.Count;
        public string TypeId => Type != null && !string.IsNullOrEmpty(Type.fruitId) ? Type.fruitId : "F";
    }

    /// <summary>
    /// 水果波次纯逻辑（功能扩展 v11）：
    ///   · 波次顺序由 SO_GameConfig.fruits 类型表决定（defaultFruit / 地图 'F' 为第 1 波，
    ///     其后按类型表顺序排列；fruitSpawns 里未登记的类型补在末尾）；
    ///   · 地图 'F' 归入 defaultFruit 那一波，fruitSpawns 按各自 fruit 类型归入对应波；
    ///   · 上一波被吃干净后才生成下一波；若计划出生格此时被玩家/敌人/冰占用，
    ///     TryFindFreeCell 用 BFS 找最近的可走空格，避免水果叠进角色或冰里。
    /// 不修改网格也不生成 Unity 对象，方便 EditMode 直接单测。
    /// </summary>
    public static class FruitWaveRules
    {
        private static readonly Vector2Int[] Dirs =
        {
            new Vector2Int(0, -1), // U
            new Vector2Int(0, 1),  // D
            new Vector2Int(-1, 0), // L
            new Vector2Int(1, 0),  // R
        };

        /// <summary>
        /// 把地图 'F' 格与关卡 fruitSpawns 归组为有序波次；空波次会被剔除。
        /// </summary>
        public static List<FruitWave> BuildWaves(IEnumerable<Vector2Int> mapFruitCells,
            IEnumerable<FruitSpawn> fruitSpawns, SO_GameConfig config)
        {
            var waves = new List<FruitWave>();
            var byType = new Dictionary<SO_FruitConfig, FruitWave>();

            if (config != null)
            {
                if (config.defaultFruit != null)
                    AddType(config.defaultFruit, waves, byType);
                if (config.fruits != null)
                {
                    foreach (SO_FruitConfig f in config.fruits)
                        if (f != null) AddType(f, waves, byType);
                }
            }

            if (fruitSpawns != null)
            {
                foreach (FruitSpawn spawn in fruitSpawns)
                    if (spawn != null && spawn.fruit != null) AddType(spawn.fruit, waves, byType);
            }

            if (waves.Count == 0) return waves;

            FruitWave defaultWave;
            if (config == null || config.defaultFruit == null || !byType.TryGetValue(config.defaultFruit, out defaultWave))
                defaultWave = waves[0];

            if (mapFruitCells != null)
                foreach (Vector2Int cell in mapFruitCells)
                    defaultWave.SpawnCells.Add(cell);

            if (fruitSpawns != null)
            {
                foreach (FruitSpawn spawn in fruitSpawns)
                {
                    if (spawn == null || spawn.fruit == null) continue;
                    byType[spawn.fruit].SpawnCells.Add(new Vector2Int(spawn.x, spawn.y));
                }
            }

            waves.RemoveAll(w => w.Count == 0);
            return waves;
        }

        private static void AddType(SO_FruitConfig type, List<FruitWave> waves, Dictionary<SO_FruitConfig, FruitWave> byType)
        {
            if (byType.ContainsKey(type)) return;
            var wave = new FruitWave { Type = type };
            waves.Add(wave);
            byType[type] = wave;
        }

        /// <summary>
        /// 从计划出生格开始按 BFS 距离找最近的可走空格（不是墙/冰，且 isOccupied 为 false）。
        /// 首选格本身可用时直接返回首选格；找不到返回 false。
        /// </summary>
        public static bool TryFindFreeCell(LevelGrid grid, Vector2Int preferred,
            Func<Vector2Int, bool> isOccupied, out Vector2Int free)
        {
            free = preferred;
            if (grid == null) return false;

            var visited = new HashSet<Vector2Int>();
            var queue = new Queue<Vector2Int>();
            if (grid.IsWalkable(preferred))
            {
                visited.Add(preferred);
                queue.Enqueue(preferred);
            }
            else
            {
                // 首选格被冰/墙占据：从它相邻的可走格开始找最近空位
                foreach (Vector2Int d in Dirs)
                {
                    Vector2Int nb = preferred + d;
                    if (!grid.IsWalkable(nb) || !visited.Add(nb)) continue;
                    queue.Enqueue(nb);
                }
            }

            while (queue.Count > 0)
            {
                Vector2Int cell = queue.Dequeue();
                if (isOccupied == null || !isOccupied(cell))
                {
                    free = cell;
                    return true;
                }

                foreach (Vector2Int d in Dirs)
                {
                    Vector2Int nb = cell + d;
                    if (!grid.IsWalkable(nb) || !visited.Add(nb)) continue;
                    queue.Enqueue(nb);
                }
            }
            return false;
        }
    }
}
