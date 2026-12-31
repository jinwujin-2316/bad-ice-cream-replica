using System;

namespace BadIceCream
{
    /// <summary>
    /// L3.3 存档数据：只放需要跨会话保留的内容（JsonUtility 序列化，字段必须是 public）。
    /// v2（功能扩展）：新增多关推进字段 highestUnlocked / levelBestScores；v1 旧档由 SaveService 自动迁移。
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 2;

        /// <summary>存档结构版本；v1 → v2 加了多关进度字段，旧档读取时迁移。</summary>
        public int version = CurrentVersion;

        /// <summary>历史最高单局得分（所有关卡里的最高分）。</summary>
        public int bestScore = 0;

        /// <summary>累计通关次数（过关才 +1，被抓不算）。</summary>
        public int clearCount = 0;

        /// <summary>已解锁的最高关卡下标（0 起；0 = 只解锁第 1 关；过关后 +1）。</summary>
        public int highestUnlocked = 0;

        /// <summary>每关历史最高分，下标与 SO_GameConfig.levels 对齐（0 = 未通关）。</summary>
        public int[] levelBestScores = new int[0];
    }
}
