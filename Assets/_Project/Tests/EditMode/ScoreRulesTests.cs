using NUnit.Framework;
using UnityEngine;

namespace BadIceCream.Tests
{
    /// <summary>核心数值计算测试：吃果得分、过关奖励、总分公式。</summary>
    public class ScoreRulesTests
    {
        private SO_GameConfig _config;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<SO_GameConfig>();
            _config.scorePerFruit = 100;
            _config.clearBonus = 200;
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_config);
        }

        [Test]
        public void ScoreForFruit_ReadsConfigValue()
        {
            Assert.AreEqual(100, ScoreRules.ScoreForFruit(_config));

            _config.scorePerFruit = 250;
            Assert.AreEqual(250, ScoreRules.ScoreForFruit(_config), "改配置后得分应随之变化");
        }

        [Test]
        public void TotalScoreIfCleared_ThreeFruits_Is500()
        {
            Assert.AreEqual(500, ScoreRules.TotalScoreIfCleared(3, _config));
        }

        [Test]
        public void TotalScoreIfCleared_ZeroFruits_IsOnlyClearBonus()
        {
            Assert.AreEqual(200, ScoreRules.TotalScoreIfCleared(0, _config));
        }

        [Test]
        public void TotalScoreIfCleared_ScalesLinearly()
        {
            Assert.AreEqual(10 * 100 + 200, ScoreRules.TotalScoreIfCleared(10, _config));
        }
    }
}
