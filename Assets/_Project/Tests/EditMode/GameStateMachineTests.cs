using NUnit.Framework;

namespace BadIceCream.Tests
{
    /// <summary>状态机测试：白名单内的迁移成功；非法迁移被拒绝且状态保持不变。</summary>
    public class GameStateMachineTests
    {
        [Test]
        public void DefaultState_IsBoot()
        {
            Assert.AreEqual(GameState.Boot, new GameStateMachine().Current);
        }

        [TestCase(GameState.Boot, GameState.MainMenu)]
        [TestCase(GameState.Boot, GameState.LevelSelect)]
        [TestCase(GameState.Boot, GameState.Error)]
        [TestCase(GameState.Boot, GameState.Playing)]
        [TestCase(GameState.MainMenu, GameState.LevelSelect)]
        [TestCase(GameState.LevelSelect, GameState.Playing)]
        [TestCase(GameState.Playing, GameState.Paused)]
        [TestCase(GameState.Playing, GameState.Result)]
        [TestCase(GameState.Paused, GameState.Playing)]
        public void AllowedTransition_Succeeds_AndUpdatesCurrent(GameState from, GameState to)
        {
            Assert.IsTrue(GameStateMachine.CanTransition(from, to));

            var fsm = new GameStateMachine(from);
            Assert.IsTrue(fsm.TryTransition(to));
            Assert.AreEqual(to, fsm.Current);
        }

        [TestCase(GameState.Boot, GameState.Paused)]
        [TestCase(GameState.Boot, GameState.Result)]
        [TestCase(GameState.MainMenu, GameState.Playing)]     // 多关推进后：主菜单必须先经选关，不能直接开局
        [TestCase(GameState.MainMenu, GameState.Paused)]
        [TestCase(GameState.MainMenu, GameState.Result)]
        [TestCase(GameState.MainMenu, GameState.MainMenu)]
        [TestCase(GameState.LevelSelect, GameState.MainMenu)]
        [TestCase(GameState.LevelSelect, GameState.Paused)]
        [TestCase(GameState.LevelSelect, GameState.Result)]
        [TestCase(GameState.LevelSelect, GameState.LevelSelect)]
        [TestCase(GameState.Playing, GameState.Playing)]
        [TestCase(GameState.Playing, GameState.MainMenu)]
        [TestCase(GameState.Playing, GameState.LevelSelect)]
        [TestCase(GameState.Playing, GameState.Error)]
        [TestCase(GameState.Paused, GameState.Paused)]
        [TestCase(GameState.Paused, GameState.Result)]
        [TestCase(GameState.Paused, GameState.MainMenu)]
        [TestCase(GameState.Result, GameState.Playing)]
        [TestCase(GameState.Result, GameState.Paused)]
        [TestCase(GameState.Result, GameState.MainMenu)]
        [TestCase(GameState.Result, GameState.LevelSelect)]
        [TestCase(GameState.Error, GameState.MainMenu)]
        [TestCase(GameState.Error, GameState.Playing)]
        [TestCase(GameState.Error, GameState.LevelSelect)]
        public void IllegalTransition_IsRejected_AndStateStaysUnchanged(GameState from, GameState to)
        {
            Assert.IsFalse(GameStateMachine.CanTransition(from, to));

            var fsm = new GameStateMachine(from);
            Assert.IsFalse(fsm.TryTransition(to));
            Assert.AreEqual(from, fsm.Current);
        }

        [Test]
        public void HappyPath_Boot_MainMenu_LevelSelect_Playing_Paused_Playing_Result()
        {
            var fsm = new GameStateMachine();
            Assert.IsTrue(fsm.TryTransition(GameState.MainMenu));
            Assert.IsTrue(fsm.TryTransition(GameState.LevelSelect));
            Assert.IsTrue(fsm.TryTransition(GameState.Playing));
            Assert.IsTrue(fsm.TryTransition(GameState.Paused));
            Assert.IsTrue(fsm.TryTransition(GameState.Playing));
            Assert.IsTrue(fsm.TryTransition(GameState.Result));
            Assert.AreEqual(GameState.Result, fsm.Current);
        }

        [Test]
        public void ResultState_HasNoWayOut()
        {
            var fsm = new GameStateMachine(GameState.Result);
            foreach (GameState next in new[] { GameState.Boot, GameState.MainMenu, GameState.LevelSelect, GameState.Playing, GameState.Paused, GameState.Result, GameState.Error })
            {
                Assert.IsFalse(fsm.TryTransition(next), $"Result → {next} 不应被允许");
            }
            Assert.AreEqual(GameState.Result, fsm.Current);
        }
    }
}
