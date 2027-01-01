using NUnit.Framework;
using UnityEngine;

namespace BadIceCream.Tests
{
    /// <summary>
    /// 输入命令化测试（功能扩展 v7）：键位表映射、键盘输入源产出的命令内容、
    /// 冰键「按下边沿」只触发一次、两套键位互不串扰。全部纯逻辑，不依赖场景。
    /// </summary>
    public class InputCommandTests
    {
        private static KeyboardInputSource MakeSource(PlayerKeyMap map, params KeyCode[] held)
        {
            return new KeyboardInputSource(map, key =>
            {
                for (int i = 0; i < held.Length; i++)
                    if (held[i] == key) return true;
                return false;
            });
        }

        [Test]
        public void P1DefaultMap_ReadsWasdAndSpace()
        {
            var map = PlayerKeyMap.CreateDefault(0);

            Assert.AreEqual(new Vector2Int(0, -1), map.ReadDirection(k => k == KeyCode.W), "W = 上（row 减小）");
            Assert.AreEqual(new Vector2Int(0, 1), map.ReadDirection(k => k == KeyCode.S), "S = 下");
            Assert.AreEqual(new Vector2Int(-1, 0), map.ReadDirection(k => k == KeyCode.A), "A = 左");
            Assert.AreEqual(new Vector2Int(1, 0), map.ReadDirection(k => k == KeyCode.D), "D = 右");
            Assert.AreEqual(KeyCode.Space, map.ice);
            Assert.AreEqual("P1", map.label);
        }

        [Test]
        public void P2DefaultMap_ReadsArrowKeysAndRightShift()
        {
            var map = PlayerKeyMap.CreateDefault(1);

            Assert.AreEqual(new Vector2Int(0, -1), map.ReadDirection(k => k == KeyCode.UpArrow));
            Assert.AreEqual(new Vector2Int(0, 1), map.ReadDirection(k => k == KeyCode.DownArrow));
            Assert.AreEqual(new Vector2Int(-1, 0), map.ReadDirection(k => k == KeyCode.LeftArrow));
            Assert.AreEqual(new Vector2Int(1, 0), map.ReadDirection(k => k == KeyCode.RightArrow));
            Assert.AreEqual(KeyCode.RightShift, map.ice);
            Assert.AreEqual("P2", map.label);
        }

        [Test]
        public void MapDirection_PriorityIsUpDownLeftRight()
        {
            var map = PlayerKeyMap.CreateDefault(0);
            Assert.AreEqual(new Vector2Int(0, -1), map.ReadDirection(k => k == KeyCode.W || k == KeyCode.D),
                "同时按住多个方向时按 上→下→左→右 优先级取第一个");
            Assert.AreEqual(Vector2Int.zero, map.ReadDirection(_ => false), "什么都没按 = 不动");
        }

        [Test]
        public void KeyboardSource_EmitsTick_PlayerIndex_AndDirection()
        {
            var source = MakeSource(PlayerKeyMap.CreateDefault(1), KeyCode.RightArrow);

            PlayerInputCommand cmd = source.Poll(42, 1);

            Assert.AreEqual(42, cmd.Tick);
            Assert.AreEqual(1, cmd.PlayerIndex);
            Assert.AreEqual((sbyte)1, cmd.MoveX);
            Assert.AreEqual((sbyte)0, cmd.MoveY);
            Assert.IsFalse(cmd.IcePressed);
            Assert.IsTrue(cmd.HasMove);
        }

        [Test]
        public void KeyboardSource_IcePressed_OnlyOnPressEdge()
        {
            bool spaceHeld = false;
            var map = PlayerKeyMap.CreateDefault(0);
            var source = new KeyboardInputSource(map, k => k == map.ice && spaceHeld);

            Assert.IsFalse(source.Poll(1, 0).IcePressed, "没按：false");

            spaceHeld = true;
            Assert.IsTrue(source.Poll(2, 0).IcePressed, "刚按下：true（边沿）");
            Assert.IsFalse(source.Poll(3, 0).IcePressed, "一直按住：后续 tick 不再触发");

            spaceHeld = false;
            Assert.IsFalse(source.Poll(4, 0).IcePressed, "松开：false");

            spaceHeld = true;
            Assert.IsTrue(source.Poll(5, 0).IcePressed, "再次按下：又能触发一次");
        }

        [Test]
        public void TwoSources_WithDifferentMaps_DoNotInterfere()
        {
            // 同一份「按住 RightShift」的键盘状态：只应被 P2 的输入源识别为冰键
            bool isHeld(KeyCode k) => k == KeyCode.RightShift;

            var sourceP1 = new KeyboardInputSource(PlayerKeyMap.CreateDefault(0), isHeld);
            var sourceP2 = new KeyboardInputSource(PlayerKeyMap.CreateDefault(1), isHeld);

            PlayerInputCommand p1 = sourceP1.Poll(1, 0);
            PlayerInputCommand p2 = sourceP2.Poll(1, 1);

            Assert.IsFalse(p1.IcePressed, "P1 的冰键是空格，RightShift 不应触发 P1");
            Assert.IsTrue(p2.IcePressed, "P2 的冰键是右 Shift，应触发 P2");
            Assert.AreEqual(0, p1.PlayerIndex);
            Assert.AreEqual(1, p2.PlayerIndex);
        }

        [Test]
        public void NoInput_ProducesIdleCommand()
        {
            var source = MakeSource(PlayerKeyMap.CreateDefault(0));
            PlayerInputCommand cmd = source.Poll(7, 0);

            Assert.IsFalse(cmd.HasMove);
            Assert.IsFalse(cmd.IcePressed);
            Assert.AreEqual(7, cmd.Tick);

            PlayerInputCommand idle = PlayerInputCommand.Idle(9, 1);
            Assert.IsFalse(idle.HasMove);
            Assert.AreEqual(9, idle.Tick);
            Assert.AreEqual(1, idle.PlayerIndex);
        }
    }
}
