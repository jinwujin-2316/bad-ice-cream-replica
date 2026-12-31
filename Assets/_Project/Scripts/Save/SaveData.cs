using System;

namespace BadIceCream
{
    /// <summary>L3.3 存档数据：只放需要跨会话保留的内容（JsonUtility 序列化，字段必须是 public）。</summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        /// <summary>存档结构版本；以后改字段时 +1，旧档会被忽略重建。</summary>
        public int version = CurrentVersion;

        /// <summary>历史最高单局得分。</summary>
        public int bestScore = 0;

        /// <summary>累计通关次数（过关才 +1，被抓不算）。</summary>
        public int clearCount = 0;
    }
}
