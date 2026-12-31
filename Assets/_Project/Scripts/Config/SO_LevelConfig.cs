using UnityEngine;

namespace BadIceCream
{
    /// <summary>
    /// 单个关卡的配置（L3.1 数据外置）：字符地图 + 关卡元信息。
    /// 资产位置：Assets/_Project/Config/LV_01.asset 等；启动时由 LevelValidator 校验。
    /// </summary>
    [CreateAssetMenu(fileName = "LV_01", menuName = "Bad Ice-Cream/Level Config")]
    public sealed class SO_LevelConfig : ScriptableObject
    {
        [Tooltip("关卡唯一 ID（用于报错定位与后续存档），例如 LV_01")]
        public string levelId = "LV_01";

        [Tooltip("界面/日志显示名")]
        public string displayName = "第一关";

        [Tooltip("字符地图：. 空地  # 冰墙  B 可破坏冰砖(暂为障碍)  P 玩家  F 水果  E 敌人\n每行长度必须一致；最外圈必须是 #；恰好 1 个 P、至少 1 个 F、至少 1 个 E")]
        [TextArea(9, 12)]
        public string[] grid = new string[0];

        [Tooltip("设计目标步数（L4 关卡可解性验证用，0 = 未设定）")]
        [Min(0)] public int parSteps = 0;
    }
}
