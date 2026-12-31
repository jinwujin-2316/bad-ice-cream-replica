using System;
using System.Collections.Generic;

namespace BadIceCream
{
    /// <summary>
    /// 流程状态机（L3.2）：只允许白名单内的迁移，非法迁移返回 false 且不改变当前状态。
    /// 这样「暂停中再暂停」「结算后还能操作」「主菜单直接进暂停」这类错乱在源头就被挡住。
    ///
    /// 合法迁移（功能扩展后：多关推进 + 选关）：
    ///   Boot       → MainMenu / LevelSelect / Error / Playing（重载场景回选关或直接开局）
    ///   MainMenu   → LevelSelect
    ///   LevelSelect→ Playing
    ///   Playing    → Paused / Result
    ///   Paused     → Playing
    ///   Result     → （无：重来 / 下一关 / 回选关 / 回主菜单都靠重载场景，新场景重新从 Boot 开始）
    ///   Error      → （无：只能修配置后重启）
    /// </summary>
    public sealed class GameStateMachine
    {
        private static readonly GameState[] None = new GameState[0];

        private static readonly Dictionary<GameState, GameState[]> Allowed = new Dictionary<GameState, GameState[]>
        {
            { GameState.Boot, new[] { GameState.MainMenu, GameState.LevelSelect, GameState.Error, GameState.Playing } },
            { GameState.MainMenu, new[] { GameState.LevelSelect } },
            { GameState.LevelSelect, new[] { GameState.Playing } },
            { GameState.Playing, new[] { GameState.Paused, GameState.Result } },
            { GameState.Paused, new[] { GameState.Playing } },
            { GameState.Result, None },
            { GameState.Error, None },
        };

        public GameState Current { get; private set; }

        /// <summary>默认从 Boot 开始；测试时可指定起始状态。</summary>
        public GameStateMachine(GameState initial = GameState.Boot)
        {
            Current = initial;
        }

        public static bool CanTransition(GameState from, GameState to)
        {
            return Allowed.TryGetValue(from, out GameState[] targets) && Array.IndexOf(targets, to) >= 0;
        }

        /// <summary>尝试迁移到 next；不在白名单里就返回 false 且保持 Current 不变。</summary>
        public bool TryTransition(GameState next)
        {
            if (!CanTransition(Current, next)) return false;
            Current = next;
            return true;
        }
    }
}
