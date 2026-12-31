using System.Collections.Generic;

namespace BadIceCream
{
    /// <summary>
    /// L3.1 配置校验：把坏配置挡在开局之前，绝不静默跳过。
    /// 每条错误都是「人能看懂 + 能定位」的文本：关卡 ID + 第几行第几列 + 原因。
    /// 不依赖任何 Unity 运行时 API（只读 SO 字段），后续 L3.3 可直接写 EditMode 单元测试。
    /// </summary>
    public static class LevelValidator
    {
        public const int MinWidth = 5;
        public const int MaxWidth = 21;
        public const int MinHeight = 5;
        public const int MaxHeight = 21;
        private const string AllowedChars = ". # B F P E";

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
            ValidateLevels(config, errors);
            return errors;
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
                ValidateLevel(c.levels[i], i, seenIds, errors);
        }

        private static void ValidateLevel(SO_LevelConfig level, int index, HashSet<string> seenIds, List<string> errors)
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
            if (fruitCount < 1)
                errors.Add($"[{id}] 至少要有 1 个水果 F（当前 0 个）");
            if (enemyCount < 1)
                errors.Add($"[{id}] 至少要有 1 个敌人 E（当前 0 个）");
        }
    }
}
