using UnityEngine;

namespace BadIceCream
{
    /// <summary>
    /// 全局玩法数值配置（L3.1 数据外置）：在 Inspector 里改数值，不用改代码、不用重新编译。
    /// 资产位置：Assets/_Project/Config/SO_GameConfig.asset；由 Boot 场景中 "Game" 对象的 LevelController.config 引用。
    /// 启动时由 LevelValidator 校验范围；改完直接 Play 即生效。
    /// 功能扩展 v4：敌人类型也外置到 SO_EnemyConfig，本资产只保留「类型表 + 默认敌人」与全局兜底节奏。
    /// 功能扩展 v6：水果类型外置到 SO_FruitConfig，本资产保留「水果类型表 + 默认水果」。
    /// </summary>
    [CreateAssetMenu(fileName = "SO_GameConfig", menuName = "Bad Ice-Cream/Game Config")]
    public sealed class SO_GameConfig : ScriptableObject
    {
        [Header("玩家")]
        [Tooltip("玩家走一格用时（秒），越小手感越轻快")]
        [Min(0.01f)] public float playerMoveSecondsPerCell = 0.12f;

        [Header("本地多玩家键位（功能扩展 v7：输入命令化 / 本地同屏多人）")]
        [Tooltip("按玩家槽位顺序配置键位表：下标 0 = P1，下标 1 = P2。默认 P1 为 WASD+空格，P2 为方向键+右 Shift；改键只改这里")]
        public PlayerKeyMap[] playerKeyMaps =
        {
            PlayerKeyMap.CreateDefault(0),
            PlayerKeyMap.CreateDefault(1),
        };

        [Header("敌人（全局默认，敌人资产里 stepInterval/moveDuration 填 0 时使用）")]
        [Tooltip("敌人每一步之间的间隔（秒），越小追得越紧")]
        [Min(0.01f)] public float enemyStepInterval = 0.45f;

        [Tooltip("敌人走一格用时（秒），必须 ≤ enemyStepInterval")]
        [Min(0.01f)] public float enemyMoveDuration = 0.22f;

        [Header("敌人类型（功能扩展 v4）")]
        [Tooltip("本游戏用到的敌人类型表（EN_ 前缀），启动校验 enemyId 唯一")]
        public SO_EnemyConfig[] enemies = new SO_EnemyConfig[0];

        [Tooltip("地图字符 'E' 使用的默认敌人类型（必须在上面的 enemies 表里）")]
        public SO_EnemyConfig defaultEnemy = null;

        [Header("水果类型（功能扩展 v6）")]
        [Tooltip("本游戏用到的水果类型表（FR_ 前缀），启动校验 fruitId 唯一")]
        public SO_FruitConfig[] fruits = new SO_FruitConfig[0];

        [Tooltip("地图字符 'F' 使用的默认水果类型（必须在上面的 fruits 表里）")]
        public SO_FruitConfig defaultFruit = null;

        [Header("冰技能（空格：破冰 / 造冰墙）")]
        [Tooltip("两次破冰/造冰之间的最短间隔（秒），防止按住空格连续触发")]
        [Min(0f)] public float iceActionCooldown = 0.2f;

        [Header("死亡展示（功能扩展 v10）")]
        [Tooltip("玩家被踩扁成扁盘后，保持游玩态展示扁盘的时间（秒）；敌人按原本节奏自然走过，不做额外加速")]
        [Min(0.05f)] public float deathCrushDuration = 0.6f;

        [Header("得分")]
        [Tooltip("吃到 1 个水果的得分")]
        [Min(0)] public int scorePerFruit = 100;

        [Tooltip("全部水果收集完成后的过关奖励分")]
        [Min(0)] public int clearBonus = 200;

        [Header("关卡表")]
        [Tooltip("按顺序配置关卡资产（LV_ 前缀）；第 1 关始终解锁，过关解锁下一关")]
        public SO_LevelConfig[] levels = new SO_LevelConfig[0];
    }
}
