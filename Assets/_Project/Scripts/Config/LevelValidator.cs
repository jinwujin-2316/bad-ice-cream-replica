using System.Collections.Generic;
using UnityEngine;

namespace BadIceCream
{
    /// <summary>
    /// L3.1 配置校验：把坏配置挡在开局之前，绝不静默跳过。
    /// 每条错误都是「人能看懂 + 能定位」的文本：关卡 ID + 第几行第几列 + 原因。
    /// 不依赖 Unity 运行时对象（只读 SO 字段与 KeyCode 枚举），L3.3 可直接写 EditMode 单元测试。
    /// 功能扩展 v7：允许第二玩家出生点 'Q'（每关最多 1 个），并校验本地多玩家键位表（空引用 / None / 同表重复 / 跨玩家冲突）。
    /// </summary>
    public static class LevelValidator
    {
        public const int MinWidth = 5;
        public const int MaxWidth = 30;
        public const int MinHeight = 5;
        public const int MaxHeight = 30;
        private const string AllowedChars = ". # B F P E Q";

        /// <summary>校验整份配置；返回空列表表示全部通过。config 为 null 也会返回一条错误而不是抛异常。</summary>
        public static List<string> Validate(SO_GameConfig config)
        {
            var errors = new List<string>();
            if (config == null)
            {
                errors.Add("找不到 SO_GameConfig 配置（Boot 场景 Game 对象的 LevelController.config 未指定）");
                return errors;
            }

            ValidateNumbers(config, errors);
            ValidateEnemyTypes(config, errors);
            ValidateFruitTypes(config, errors);
            ValidateKeyMaps(config, errors);
            ValidateLevels(config, errors);
            return errors;
        }

        /// <summary>
        /// 功能扩展 v7：本地多玩家键位表校验——表非空、元素非空；
        /// 每个键不能是 None、同一玩家内不同动作不能绑同一个键、不同玩家之间不能共用同一个键（否则两人会同时响应）。
        /// </summary>
        private static void ValidateKeyMaps(SO_GameConfig c, List<string> errors)
        {
            if (c.playerKeyMaps == null || c.playerKeyMaps.Length == 0)
            {
                errors.Add("SO_GameConfig.playerKeyMaps 为空：至少配置 1 个玩家的键位表");
                return;
            }

            // 已占用的键：KeyCode → "P1.up" 这样的来源描述
            var used = new Dictionary<KeyCode, string>();

            for (int i = 0; i < c.playerKeyMaps.Length; i++)
            {
                PlayerKeyMap map = c.playerKeyMaps[i];
                if (map == null)
                {
                    errors.Add($"playerKeyMaps[{i}] 是空引用");
                    continue;
                }

                string label = string.IsNullOrWhiteSpace(map.label) ? $"playerKeyMaps[{i}]" : map.label.Trim();
                var own = new Dictionary<KeyCode, string>();

                CheckKey(map.up, "up");
                CheckKey(map.down, "down");
                CheckKey(map.left, "left");
                CheckKey(map.right, "right");
                CheckKey(map.ice, "ice");

                void CheckKey(KeyCode key, string action)
                {
                    if (key == KeyCode.None)
                    {
                        errors.Add($"[{label}] 键位 {action} 未绑定按键（KeyCode.None）");
                        return;
                    }

                    if (own.TryGetValue(key, out string sameOwner))
                    {
                        errors.Add($"[{label}] 键位 {action} 与 {sameOwner} 绑定同一按键 {key}");
                        return;
                    }
                    own[key] = action;

                    if (used.TryGetValue(key, out string otherOwner))
                    {
                        errors.Add($"键位冲突：按键 {key} 同时被 {otherOwner} 与 {label}.{action} 占用");
                        return;
                    }
                    used[key] = $"{label}.{action}";
                }
            }
        }

        /// <summary>功能扩展 v6：水果类型表与默认水果、每个水果类型的移动节奏/缩放。</summary>
        private static void ValidateFruitTypes(SO_GameConfig c, List<string> errors)
        {
            if (c.defaultFruit == null)
                errors.Add("SO_GameConfig.defaultFruit 未配置：地图字符 'F' 需要它作为默认水果");

            if (c.fruits == null || c.fruits.Length == 0)
            {
                errors.Add("SO_GameConfig.fruits 为空：至少要配置 1 个水果类型");
                return;
            }

            var seenIds = new HashSet<string>();
            bool defaultInList = false;
            for (int i = 0; i < c.fruits.Length; i++)
            {
                SO_FruitConfig fruit = c.fruits[i];
                if (fruit == null)
                {
                    errors.Add($"fruits[{i}] 是空引用（未指定水果类型资产）");
                    continue;
                }

                string id = string.IsNullOrWhiteSpace(fruit.fruitId) ? $"fruits[{i}]" : fruit.fruitId.Trim();
                if (string.IsNullOrWhiteSpace(fruit.fruitId))
                    errors.Add($"[fruits[{i}]] fruitId 为空");
                else if (!seenIds.Add(id))
                    errors.Add($"[{id}] fruitId 重复");

                if (ReferenceEquals(fruit, c.defaultFruit)) defaultInList = true;

                if (fruit.moveInterval < 0f)
                    errors.Add($"[{id}] moveInterval 不能为负（当前 {fruit.moveInterval}）");
                if (fruit.moveDuration < 0f)
                    errors.Add($"[{id}] moveDuration 不能为负（当前 {fruit.moveDuration}）");
                if (fruit.scale <= 0f)
                    errors.Add($"[{id}] scale 必须大于 0（当前 {fruit.scale}）");

                // v12：除 Static 外的所有行为（Roam / Leap / Knight / IceHop）都是按 moveInterval 推进的自主移动
                switch (fruit.behavior)
                {
                    case FruitBehavior.Static:
                    case FruitBehavior.Roam:
                    case FruitBehavior.Leap:
                    case FruitBehavior.Knight:
                    case FruitBehavior.IceHop:
                        break;
                    default:
                        errors.Add($"[{id}] 未知水果行为类型 behavior = {(int)fruit.behavior}");
                        break;
                }

                if (fruit.behavior != FruitBehavior.Static)
                {
                    if (fruit.moveInterval <= 0f)
                    {
                        errors.Add($"[{id}] 移动水果（{fruit.behavior}）的 moveInterval 必须大于 0（当前 {fruit.moveInterval}）");
                    }
                    else
                    {
                        float effectiveMove = fruit.moveDuration > 0f ? fruit.moveDuration : 0.2f;
                        if (effectiveMove > fruit.moveInterval)
                            errors.Add($"[{id}] moveDuration（{effectiveMove}）不能大于 moveInterval（{fruit.moveInterval}）");
                    }
                }
            }

            if (c.defaultFruit != null && !defaultInList)
                errors.Add("SO_GameConfig.defaultFruit 必须是 fruits 列表里的某一个水果类型");
        }

        /// <summary>功能扩展 v4：敌人类型表与默认敌人、每个敌人类型的节奏/行为参数。</summary>
        private static void ValidateEnemyTypes(SO_GameConfig c, List<string> errors)
        {
            if (c.defaultEnemy == null)
                errors.Add("SO_GameConfig.defaultEnemy 未配置：地图字符 'E' 需要它作为默认敌人");

            if (c.enemies == null || c.enemies.Length == 0)
            {
                errors.Add("SO_GameConfig.enemies 为空：至少要配置 1 个敌人类型");
                return;
            }

            var seenIds = new HashSet<string>();
            bool defaultInList = false;
            for (int i = 0; i < c.enemies.Length; i++)
            {
                SO_EnemyConfig enemy = c.enemies[i];
                if (enemy == null)
                {
                    errors.Add($"enemies[{i}] 是空引用（未指定敌人类型资产）");
                    continue;
                }

                string id = string.IsNullOrWhiteSpace(enemy.enemyId) ? $"enemies[{i}]" : enemy.enemyId.Trim();
                if (string.IsNullOrWhiteSpace(enemy.enemyId))
                    errors.Add($"[enemies[{i}]] enemyId 为空");
                else if (!seenIds.Add(id))
                    errors.Add($"[{id}] enemyId 重复");

                if (ReferenceEquals(enemy, c.defaultEnemy)) defaultInList = true;

                if (enemy.stepInterval < 0f)
                    errors.Add($"[{id}] stepInterval 不能为负（当前 {enemy.stepInterval}）");
                if (enemy.moveDuration < 0f)
                    errors.Add($"[{id}] moveDuration 不能为负（当前 {enemy.moveDuration}）");

                // 敌人资产填 0 表示使用全局默认（SO_GameConfig.enemyStepInterval / enemyMoveDuration）
                float step = enemy.stepInterval > 0f ? enemy.stepInterval : c.enemyStepInterval;
                float move = enemy.moveDuration > 0f ? enemy.moveDuration : c.enemyMoveDuration;
                if (step > 0f && move > step)
                    errors.Add($"[{id}] moveDuration（{move}）不能大于 stepInterval（{step}），否则上一步没走完就重新计时");

                if (enemy.aggroRange < 0)
                    errors.Add($"[{id}] aggroRange 不能为负（当前 {enemy.aggroRange}）");
                if (enemy.viewRange < 0)
                    errors.Add($"[{id}] viewRange 不能为负（当前 {enemy.viewRange}）");
                if (enemy.chargeCells < 1)
                    errors.Add($"[{id}] chargeCells 必须 ≥ 1（当前 {enemy.chargeCells}）");
                if (enemy.chargeStepDuration < 0f)
                    errors.Add($"[{id}] chargeStepDuration 不能为负（当前 {enemy.chargeStepDuration}）");
                if (enemy.chargeCooldown < 0f)
                    errors.Add($"[{id}] chargeCooldown 不能为负（当前 {enemy.chargeCooldown}）");
                if (enemy.scale <= 0f)
                    errors.Add($"[{id}] scale 必须大于 0（当前 {enemy.scale}）");
            }

            if (c.defaultEnemy != null && !defaultInList)
                errors.Add("SO_GameConfig.defaultEnemy 必须是 enemies 列表里的某一个敌人类型");
        }

        private static void ValidateNumbers(SO_GameConfig c, List<string> errors)
        {
            if (c.playerMoveSecondsPerCell <= 0f)
                errors.Add($"playerMoveSecondsPerCell 必须大于 0（当前 {c.playerMoveSecondsPerCell}）");
            if (c.enemyStepInterval <= 0f)
                errors.Add($"enemyStepInterval 必须大于 0（当前 {c.enemyStepInterval}）");
            if (c.enemyMoveDuration <= 0f)
                errors.Add($"enemyMoveDuration 必须大于 0（当前 {c.enemyMoveDuration}）");
            if (c.enemyMoveDuration > c.enemyStepInterval)
                errors.Add($"enemyMoveDuration（{c.enemyMoveDuration}）不能大于 enemyStepInterval（{c.enemyStepInterval}），否则上一步没走完就重新计时");
            if (c.iceActionCooldown < 0f)
                errors.Add($"iceActionCooldown 不能为负（当前 {c.iceActionCooldown}）");
            if (c.deathCrushDuration < 0.05f)
                errors.Add($"deathCrushDuration 不能小于 0.05（当前 {c.deathCrushDuration}）");
            if (c.scorePerFruit < 0)
                errors.Add($"scorePerFruit 不能为负（当前 {c.scorePerFruit}）");
            if (c.clearBonus < 0)
                errors.Add($"clearBonus 不能为负（当前 {c.clearBonus}）");
        }

        private static void ValidateLevels(SO_GameConfig c, List<string> errors)
        {
            if (c.levels == null || c.levels.Length == 0)
            {
                errors.Add("SO_GameConfig.levels 为空：至少要配置 1 个关卡");
                return;
            }

            var seenIds = new HashSet<string>();
            for (int i = 0; i < c.levels.Length; i++)
                ValidateLevel(c.levels[i], i, seenIds, c.fruits, errors);
        }

        private static void ValidateLevel(SO_LevelConfig level, int index, HashSet<string> seenIds,
            SO_FruitConfig[] knownFruits, List<string> errors)
        {
            if (level == null)
            {
                errors.Add($"levels[{index}] 是空引用（未指定关卡资产）");
                return;
            }

            string id = string.IsNullOrWhiteSpace(level.levelId) ? $"levels[{index}]" : level.levelId.Trim();
            if (string.IsNullOrWhiteSpace(level.levelId))
                errors.Add($"[levels[{index}]] levelId 为空");
            else if (!seenIds.Add(id))
                errors.Add($"[{id}] levelId 重复");

            if (level.parSteps < 0)
                errors.Add($"[{id}] parSteps 不能为负（当前 {level.parSteps}）");

            string[] grid = level.grid;
            if (grid == null || grid.Length == 0)
            {
                errors.Add($"[{id}] grid 未配置（为空）");
                return;
            }

            int height = grid.Length;
            if (height < MinHeight || height > MaxHeight)
                errors.Add($"[{id}] 行数 {height} 不在允许范围 {MinHeight}–{MaxHeight}");

            int width = grid[0] == null ? 0 : grid[0].Length;
            if (width < MinWidth || width > MaxWidth)
                errors.Add($"[{id}] 宽度 {width} 不在允许范围 {MinWidth}–{MaxWidth}");

            int playerCount = 0;
            int secondPlayerCount = 0;
            int fruitCount = 0;
            int enemyCount = 0;

            for (int row = 0; row < height; row++)
            {
                string line = grid[row];
                if (string.IsNullOrEmpty(line))
                {
                    errors.Add($"[{id}] 第 {row + 1} 行为空");
                    continue;
                }
                if (line.Length != width)
                {
                    errors.Add($"[{id}] 第 {row + 1} 行长度 {line.Length} ≠ 第 1 行宽度 {width}");
                    continue;
                }

                for (int col = 0; col < width; col++)
                {
                    char ch = line[col];
                    bool border = row == 0 || row == height - 1 || col == 0 || col == width - 1;
                    if (border)
                    {
                        if (ch != LevelGrid.Wall)
                            errors.Add($"[{id}] 第 {row + 1} 行第 {col + 1} 列：地图最外圈必须是冰墙 '#'（当前 '{ch}'）");
                        continue;
                    }

                    switch (ch)
                    {
                        case '.':
                        case '#':
                        case 'B':
                            break;
                        case 'F':
                            fruitCount++;
                            break;
                        case 'P':
                            playerCount++;
                            break;
                        case 'Q':
                            secondPlayerCount++;
                            break;
                        case 'E':
                            enemyCount++;
                            break;
                        default:
                            errors.Add($"[{id}] 第 {row + 1} 行第 {col + 1} 列：非法字符 '{ch}'（允许 {AllowedChars}）");
                            break;
                    }
                }
            }

            if (playerCount != 1)
                errors.Add($"[{id}] 玩家出生点 P 必须恰好 1 个（当前 {playerCount} 个）");
            if (secondPlayerCount > 1)
                errors.Add($"[{id}] 第二玩家出生点 Q 最多 1 个（当前 {secondPlayerCount} 个）");
            if (fruitCount < 1)
                errors.Add($"[{id}] 至少要有 1 个水果 F（当前 0 个）");
            if (enemyCount < 1)
                errors.Add($"[{id}] 至少要有 1 个敌人 E（当前 0 个）");

            ValidateEnemySpawns(level, id, grid, width, height, errors);
            ValidateFruitSpawns(level, id, grid, width, height, knownFruits, errors);
            ValidateSpawnOverlap(level, id, errors);
        }

        /// <summary>功能扩展 v6 / v11：额外水果摆放（fruitSpawns）——类型非空且在 config.fruits 表内（波次顺序有据）、坐标在界内且是空地、不重复。</summary>
        private static void ValidateFruitSpawns(SO_LevelConfig level, string id, string[] grid, int width, int height,
            SO_FruitConfig[] knownFruits, List<string> errors)
        {
            if (level.fruitSpawns == null) return;

            var seen = new HashSet<(int x, int y)>();
            for (int i = 0; i < level.fruitSpawns.Length; i++)
            {
                FruitSpawn spawn = level.fruitSpawns[i];
                if (spawn == null)
                {
                    errors.Add($"[{id}] fruitSpawns[{i}] 是空引用");
                    continue;
                }

                if (spawn.fruit == null)
                    errors.Add($"[{id}] fruitSpawns[{i}] 未指定水果类型（fruit = null）");
                else if (knownFruits == null || System.Array.IndexOf(knownFruits, spawn.fruit) < 0)
                    errors.Add($"[{id}] fruitSpawns[{i}] 的水果类型不在 SO_GameConfig.fruits 表中（无法确定波次顺序）");

                if (spawn.x < 0 || spawn.x >= width || spawn.y < 0 || spawn.y >= height)
                {
                    errors.Add($"[{id}] fruitSpawns[{i}] 坐标（x={spawn.x}, y={spawn.y}）超出地图范围（宽 {width}，高 {height}）");
                    continue;
                }

                if (spawn.y < grid.Length && !string.IsNullOrEmpty(grid[spawn.y]) && spawn.x < grid[spawn.y].Length)
                {
                    char ch = grid[spawn.y][spawn.x];
                    if (ch != '.')
                        errors.Add($"[{id}] fruitSpawns[{i}] 第 {spawn.y + 1} 行第 {spawn.x + 1} 列（x={spawn.x}, y={spawn.y}）必须是空地 '.'（当前 '{ch}'）");
                }

                if (!seen.Add((spawn.x, spawn.y)))
                    errors.Add($"[{id}] fruitSpawns[{i}] 坐标（x={spawn.x}, y={spawn.y}）与其它 fruitSpawns 重复");
            }
        }

        /// <summary>水果摆放与敌人摆放不能落在同一格。</summary>
        private static void ValidateSpawnOverlap(SO_LevelConfig level, string id, List<string> errors)
        {
            if (level.enemySpawns == null || level.fruitSpawns == null) return;

            var enemyCells = new HashSet<(int x, int y)>();
            foreach (EnemySpawn e in level.enemySpawns)
                if (e != null) enemyCells.Add((e.x, e.y));

            for (int i = 0; i < level.fruitSpawns.Length; i++)
            {
                FruitSpawn f = level.fruitSpawns[i];
                if (f != null && enemyCells.Contains((f.x, f.y)))
                    errors.Add($"[{id}] fruitSpawns[{i}] 坐标（x={f.x}, y={f.y}）与 enemySpawns 重叠");
            }
        }

        /// <summary>功能扩展 v4：关卡额外敌人摆放（enemySpawns）——类型非空、坐标在界内且是空地、不重复。</summary>
        private static void ValidateEnemySpawns(SO_LevelConfig level, string id, string[] grid, int width, int height, List<string> errors)
        {
            if (level.enemySpawns == null) return;

            var seen = new HashSet<(int x, int y)>();
            for (int i = 0; i < level.enemySpawns.Length; i++)
            {
                EnemySpawn spawn = level.enemySpawns[i];
                if (spawn == null)
                {
                    errors.Add($"[{id}] enemySpawns[{i}] 是空引用");
                    continue;
                }

                if (spawn.enemy == null)
                    errors.Add($"[{id}] enemySpawns[{i}] 未指定敌人类型（enemy = null）");

                if (spawn.x < 0 || spawn.x >= width || spawn.y < 0 || spawn.y >= height)
                {
                    errors.Add($"[{id}] enemySpawns[{i}] 坐标（x={spawn.x}, y={spawn.y}）超出地图范围（宽 {width}，高 {height}）");
                    continue;
                }

                if (spawn.y < grid.Length && !string.IsNullOrEmpty(grid[spawn.y]) && spawn.x < grid[spawn.y].Length)
                {
                    char ch = grid[spawn.y][spawn.x];
                    if (ch == LevelGrid.Enemy)
                        errors.Add($"[{id}] enemySpawns[{i}] 坐标（x={spawn.x}, y={spawn.y}）与地图 'E' 敌人出生点重叠");
                    else if (ch != '.')
                        errors.Add($"[{id}] enemySpawns[{i}] 第 {spawn.y + 1} 行第 {spawn.x + 1} 列（x={spawn.x}, y={spawn.y}）必须是空地 '.'（当前 '{ch}'）");
                }

                if (!seen.Add((spawn.x, spawn.y)))
                    errors.Add($"[{id}] enemySpawns[{i}] 坐标（x={spawn.x}, y={spawn.y}）与其它 enemySpawns 重复");
            }
        }
    }
}
