using System;
using UnityEngine;

namespace BadIceCream
{
    /// <summary>
    /// 一个玩家的键位表（功能扩展 v7）：放在 SO_GameConfig.playerKeyMaps 里按玩家号配置，
    /// 改键位只改配置资产，不改代码。默认：
    ///   P1：WASD + 空格；P2：方向键 + 右 Shift。
    /// （P2 的冰键避开回车：旧版 uGUI 的 StandaloneInputModule 把回车/空格当 Submit，容易误触按钮。）
    /// </summary>
    [Serializable]
    public sealed class PlayerKeyMap
    {
        [Tooltip("显示用标签（如 P1 / P2），报错信息里会用到")]
        public string label = "P1";

        [Tooltip("向上移动按键（格子 row 减小）")]
        public KeyCode up = KeyCode.W;

        [Tooltip("向下移动按键（格子 row 增大）")]
        public KeyCode down = KeyCode.S;

        [Tooltip("向左移动按键")]
        public KeyCode left = KeyCode.A;

        [Tooltip("向右移动按键")]
        public KeyCode right = KeyCode.D;

        [Tooltip("破冰 / 造冰墙按键")]
        public KeyCode ice = KeyCode.Space;

        /// <summary>默认键位：0 = P1（WASD + 空格），1 = P2（方向键 + 右 Shift）。</summary>
        public static PlayerKeyMap CreateDefault(int playerIndex)
        {
            if (playerIndex == 1)
            {
                return new PlayerKeyMap
                {
                    label = "P2",
                    up = KeyCode.UpArrow,
                    down = KeyCode.DownArrow,
                    left = KeyCode.LeftArrow,
                    right = KeyCode.RightArrow,
                    ice = KeyCode.RightShift,
                };
            }

            return new PlayerKeyMap
            {
                label = "P1",
                up = KeyCode.W,
                down = KeyCode.S,
                left = KeyCode.A,
                right = KeyCode.D,
                ice = KeyCode.Space,
            };
        }

        /// <summary>
        /// 按 上→下→左→右 的固定优先级读取方向（和旧版 ReadDirection 顺序一致）。
        /// isHeld 由输入源注入（真实键盘 = Input.GetKey；测试可传假状态），方便纯逻辑单测。
        /// </summary>
        public Vector2Int ReadDirection(Func<KeyCode, bool> isHeld)
        {
            if (isHeld == null) return Vector2Int.zero;
            if (isHeld(up)) return new Vector2Int(0, -1);
            if (isHeld(down)) return new Vector2Int(0, 1);
            if (isHeld(left)) return new Vector2Int(-1, 0);
            if (isHeld(right)) return new Vector2Int(1, 0);
            return Vector2Int.zero;
        }
    }
}
