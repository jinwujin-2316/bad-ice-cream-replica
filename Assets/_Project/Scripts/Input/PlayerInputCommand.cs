using System;

namespace BadIceCream
{
    /// <summary>
    /// 一个玩家在一个逻辑 tick 上的「操作意图」（功能扩展 v7）。
    /// 纯数据、可序列化：本地键盘输入源产出它，将来联网的输入源从网络包里解出同一个结构——
    /// 游戏逻辑只认识这个结构，不认识键盘、鼠标还是网络。
    /// </summary>
    [Serializable]
    public struct PlayerInputCommand
    {
        /// <summary>这是第几个逻辑 tick 的命令（联机时用于服务器和解：服务器处理到哪个 tick 了）。</summary>
        public int Tick;

        /// <summary>玩家槽位号：0 = P1，1 = P2。</summary>
        public int PlayerIndex;

        /// <summary>水平意图：-1 左 / 0 不动 / 1 右。</summary>
        public sbyte MoveX;

        /// <summary>竖直意图：-1 上 / 0 不动 / 1 下（格子坐标 row 向下增大）。</summary>
        public sbyte MoveY;

        /// <summary>这个 tick 是否按下了冰技能键（破冰 / 造冰墙）。</summary>
        public bool IcePressed;

        public PlayerInputCommand(int tick, int playerIndex, sbyte moveX, sbyte moveY, bool icePressed)
        {
            Tick = tick;
            PlayerIndex = playerIndex;
            MoveX = moveX;
            MoveY = moveY;
            IcePressed = icePressed;
        }

        public bool HasMove => MoveX != 0 || MoveY != 0;

        /// <summary>无操作命令（所有输入源在没有输入时都应返回它，而不是 null）。</summary>
        public static PlayerInputCommand Idle(int tick, int playerIndex)
        {
            return new PlayerInputCommand(tick, playerIndex, 0, 0, false);
        }
    }
}
