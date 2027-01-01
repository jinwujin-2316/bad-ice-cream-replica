using System;
using UnityEngine;

namespace BadIceCream
{
    /// <summary>
    /// 本地键盘输入源（功能扩展 v7）：把一个 PlayerKeyMap 翻译成 PlayerInputCommand。
    ///   · 方向：每 tick 读取一次「当前按住」的键（按住会持续产生移动命令，由 PlayerController 逐格执行）；
    ///   · 冰键：用「上一 tick 是否按住」做边沿检测——只有从松到按的那一个 tick 才 IcePressed=true，
    ///     所以一帧里跑多个 tick 也不会重复触发，且不需要依赖 Input.GetKeyDown 的帧语义。
    /// 不直接依赖 UnityEngine.Object，测试可注入假的按键状态函数。
    /// </summary>
    public sealed class KeyboardInputSource : IInputSource
    {
        private readonly PlayerKeyMap _map;
        private readonly Func<KeyCode, bool> _isHeld;
        private bool _iceHeldLastPoll;

        public KeyboardInputSource(PlayerKeyMap map)
            : this(map, Input.GetKey)
        {
        }

        public KeyboardInputSource(PlayerKeyMap map, Func<KeyCode, bool> isHeld)
        {
            _map = map ?? PlayerKeyMap.CreateDefault(0);
            _isHeld = isHeld ?? (_ => false);
        }

        public PlayerInputCommand Poll(int tick, int playerIndex)
        {
            Vector2Int dir = _map.ReadDirection(_isHeld);
            bool iceHeld = _isHeld(_map.ice);
            bool icePressed = iceHeld && !_iceHeldLastPoll;
            _iceHeldLastPoll = iceHeld;

            return new PlayerInputCommand(tick, playerIndex, (sbyte)dir.x, (sbyte)dir.y, icePressed);
        }

        /// <summary>清空「上一 tick 是否按住冰键」的状态（暂停/结算后恢复输入时调用，避免误判边沿）。</summary>
        public void ResetEdgeState()
        {
            _iceHeldLastPoll = false;
        }
    }
}
