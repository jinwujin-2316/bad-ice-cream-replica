using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace BadIceCream.Tests
{
    /// <summary>存档读写测试（用临时文件，不碰真实存档）：缺失/损坏/旧版本回退默认值，正常读写往返一致。</summary>
    public class SaveServiceTests
    {
        private string _path;

        [SetUp]
        public void SetUp()
        {
            _path = Path.Combine(Path.GetTempPath(), "bic_save_test_" + System.Guid.NewGuid().ToString("N") + ".json");
        }

        [TearDown]
        public void TearDown()
        {
            if (File.Exists(_path)) File.Delete(_path);
        }

        [Test]
        public void Load_MissingFile_ReturnsDefaults()
        {
            var data = SaveService.Load(_path);
            Assert.AreEqual(0, data.bestScore);
            Assert.AreEqual(0, data.clearCount);
            Assert.AreEqual(SaveData.CurrentVersion, data.version);
        }

        [Test]
        public void SaveThenLoad_RoundTrips()
        {
            var saved = new SaveData
            {
                bestScore = 500,
                clearCount = 3,
                highestUnlocked = 2,
                levelBestScores = new[] { 500, 600, 700, 0 },
            };
            Assert.IsTrue(SaveService.Save(saved, _path));

            var loaded = SaveService.Load(_path);
            Assert.AreEqual(500, loaded.bestScore);
            Assert.AreEqual(3, loaded.clearCount);
            Assert.AreEqual(2, loaded.highestUnlocked);
            CollectionAssert.AreEqual(new[] { 500, 600, 700, 0 }, loaded.levelBestScores);
        }

        [Test]
        public void Load_V1Save_IsMigrated_KeepingBestScoreAndClearCount()
        {
            // v1 只有 bestScore / clearCount；功能扩展后的 v2 读取时应迁移而不是丢弃
            File.WriteAllText(_path, "{\"version\": 1, \"bestScore\": 500, \"clearCount\": 7}");

            var loaded = SaveService.Load(_path);

            Assert.AreEqual(SaveData.CurrentVersion, loaded.version, "迁移后版本应升到当前版本");
            Assert.AreEqual(500, loaded.bestScore, "旧档最高分应保留");
            Assert.AreEqual(7, loaded.clearCount, "旧档通关次数应保留");
            Assert.AreEqual(0, loaded.highestUnlocked, "多关进度从第 1 关解锁开始");
            Assert.IsNotNull(loaded.levelBestScores);
            Assert.AreEqual(0, loaded.levelBestScores.Length);
        }

        [Test]
        public void Load_NegativeProgressValues_AreClampedToZero()
        {
            File.WriteAllText(_path, "{\"version\": 2, \"bestScore\": 0, \"clearCount\": 0, \"highestUnlocked\": -4, \"levelBestScores\": [-1, 300]}");

            var loaded = SaveService.Load(_path);

            Assert.AreEqual(0, loaded.highestUnlocked);
            CollectionAssert.AreEqual(new[] { 0, 300 }, loaded.levelBestScores);
        }

        [Test]
        public void Save_OverwritesExistingFile()
        {
            SaveService.Save(new SaveData { bestScore = 100, clearCount = 1 }, _path);
            SaveService.Save(new SaveData { bestScore = 500, clearCount = 2 }, _path);

            var loaded = SaveService.Load(_path);
            Assert.AreEqual(500, loaded.bestScore);
            Assert.AreEqual(2, loaded.clearCount);
        }

        [Test]
        public void Load_OldVersion_IsIgnored_AndWarns()
        {
            File.WriteAllText(_path, "{\"version\": 0, \"bestScore\": 999, \"clearCount\": 9}");
            LogAssert.Expect(UnityEngine.LogType.Warning, new Regex("\\[Save\\]"));

            var loaded = SaveService.Load(_path);
            Assert.AreEqual(0, loaded.bestScore, "旧版本存档应被忽略并重建默认值");
        }

        [Test]
        public void Load_CorruptJson_FallsBackToDefaults_AndWarns()
        {
            File.WriteAllText(_path, "{ this is not json");
            LogAssert.Expect(UnityEngine.LogType.Warning, new Regex("\\[Save\\]"));

            var loaded = SaveService.Load(_path);
            Assert.AreEqual(0, loaded.bestScore);
            Assert.AreEqual(0, loaded.clearCount);
        }

        [Test]
        public void Load_NegativeValues_AreClampedToZero()
        {
            File.WriteAllText(_path, "{\"version\": 1, \"bestScore\": -5, \"clearCount\": -2}");

            var loaded = SaveService.Load(_path);
            Assert.AreEqual(0, loaded.bestScore);
            Assert.AreEqual(0, loaded.clearCount);
        }

        [Test]
        public void Save_WritesVersionAndProgressFields()
        {
            SaveService.Save(new SaveData { highestUnlocked = 2 }, _path);
            string json = File.ReadAllText(_path);
            StringAssert.Contains("\"version\": 2", json);
            StringAssert.Contains("\"highestUnlocked\": 2", json);
        }

        [Test]
        public void Save_NullData_ReturnsFalse()
        {
            Assert.IsFalse(SaveService.Save(null, _path));
        }
    }
}
