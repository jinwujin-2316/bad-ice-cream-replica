using System;
using System.IO;
using UnityEngine;

namespace BadIceCream
{
    /// <summary>
    /// L3.3 本地存档：读写 persistentDataPath/save.json（JSON 文本、人眼可读，方便调试）。
    /// 读取失败（文件不存在 / 内容损坏 / 版本不符）一律回退默认值并打 Warning，绝不让存档问题卡死游戏。
    /// 功能扩展：v1 → v2 做**版本迁移**（保留最高分与通关次数，多关字段给默认值），不粗暴丢档。
    /// Load/Save 的 path 参数用于单元测试（临时文件）；正式流程不传，走 DefaultPath。
    /// </summary>
    public static class SaveService
    {
        public const string FileName = "save.json";

        /// <summary>测试用：非空时读写这个路径而不是默认路径（正式运行时保持 null；PlayMode 测试借此不污染真实存档）。</summary>
        public static string OverridePath;

        public static string DefaultPath
        {
            get
            {
                if (!string.IsNullOrEmpty(OverridePath)) return OverridePath;
                return Path.Combine(Application.persistentDataPath, FileName);
            }
        }

        public static SaveData Load(string path = null)
        {
            path = string.IsNullOrEmpty(path) ? DefaultPath : path;
            try
            {
                if (!File.Exists(path)) return new SaveData();

                string json = File.ReadAllText(path);
                SaveData data = JsonUtility.FromJson<SaveData>(json);
                if (data == null)
                {
                    Debug.LogWarning($"[Save] 存档内容为空，使用默认值：{path}");
                    return new SaveData();
                }

                if (data.version < SaveData.CurrentVersion)
                    data = Migrate(data);

                if (data.version != SaveData.CurrentVersion)
                {
                    Debug.LogWarning($"[Save] 存档版本 {data.version} 与当前版本 {SaveData.CurrentVersion} 不一致，忽略旧档并重建");
                    return new SaveData();
                }

                data.bestScore = Mathf.Max(0, data.bestScore);
                data.clearCount = Mathf.Max(0, data.clearCount);
                data.highestUnlocked = Mathf.Max(0, data.highestUnlocked);
                if (data.levelBestScores == null)
                {
                    data.levelBestScores = new int[0];
                }
                else
                {
                    for (int i = 0; i < data.levelBestScores.Length; i++)
                        data.levelBestScores[i] = Mathf.Max(0, data.levelBestScores[i]);
                }
                return data;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Save] 读取存档失败，使用默认值：{ex.Message}");
                return new SaveData();
            }
        }

        /// <summary>把旧版本存档补齐到当前结构；无法识别的版本原样返回（由调用方按「不匹配」处理）。</summary>
        private static SaveData Migrate(SaveData data)
        {
            if (data.version == 1)
            {
                // v1 只有 bestScore / clearCount；v2 新增多关进度，默认只解锁第 1 关、各关最高分空
                data.highestUnlocked = 0;
                data.levelBestScores = new int[0];
                data.version = 2;
                Debug.Log("[Save] 旧版存档 v1 已迁移到 v2（保留最高分与通关次数，解锁进度从第 1 关开始）");
            }
            return data;
        }

        public static bool Save(SaveData data, string path = null)
        {
            if (data == null) return false;
            path = string.IsNullOrEmpty(path) ? DefaultPath : path;
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

                File.WriteAllText(path, JsonUtility.ToJson(data, true));
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Save] 写入存档失败：{ex.Message}");
                return false;
            }
        }

        public static void Delete(string path = null)
        {
            path = string.IsNullOrEmpty(path) ? DefaultPath : path;
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Save] 删除存档失败：{ex.Message}");
            }
        }
    }
}
