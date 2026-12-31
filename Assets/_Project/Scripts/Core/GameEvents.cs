using System.Collections.Generic;

namespace BadIceCream
{
    /// <summary>流程状态（L3.2 起由 GameStateMachine 管理）。</summary>
    public enum GameState
    {
        Boot,       // 刚进场景，配置校验中
        MainMenu,   // 主菜单
        Playing,    // 游玩中
        Paused,     // 暂停
        Result,     // 过关 / 被抓结算
        Error,      // 配置校验失败
    }

    /// <summary>UI 能向流程发出的请求类型（只是「请求」，是否执行由流程决定）。</summary>
    public enum GameRequestType
    {
        StartGame,
        Pause,
        Resume,
        Restart,
        BackToMainMenu,
        Quit,
    }

    /// <summary>UI / 输入 → 流程：按钮或快捷键发起的请求。Source 仅用于事件流水定位。</summary>
    public readonly struct GameRequestEvent
    {
        public readonly GameRequestType Type;
        public readonly string Source;

        public GameRequestEvent(GameRequestType type, string source = "")
        {
            Type = type;
            Source = source;
        }
    }

    /// <summary>流程 → 全体：状态机完成了一次切换（UI 据此显示/隐藏对应界面）。</summary>
    public readonly struct GameStateChangedEvent
    {
        public readonly GameState Previous;
        public readonly GameState Current;

        public GameStateChangedEvent(GameState previous, GameState current)
        {
            Previous = previous;
            Current = current;
        }
    }

    /// <summary>逻辑 → UI：剩余水果数变化。</summary>
    public readonly struct FruitCountChangedEvent
    {
        public readonly int Remaining;
        public readonly int Total;
        public readonly bool Animate;

        public FruitCountChangedEvent(int remaining, int total, bool animate)
        {
            Remaining = remaining;
            Total = total;
            Animate = animate;
        }
    }

    /// <summary>逻辑 → UI：得分变化（Delta 是本次增量，便于 UI 做反馈）。</summary>
    public readonly struct ScoreChangedEvent
    {
        public readonly int Score;
        public readonly int Delta;
        public readonly bool Animate;

        public ScoreChangedEvent(int score, int delta, bool animate)
        {
            Score = score;
            Delta = delta;
            Animate = animate;
        }
    }

    /// <summary>逻辑 → UI：本局结束（Win = 过关 / 失败）；顺带带上存档里的最高分与新纪录标记。</summary>
    public readonly struct LevelFinishedEvent
    {
        public readonly bool Win;
        public readonly int Score;
        public readonly int BestScore;
        public readonly bool IsNewRecord;

        public LevelFinishedEvent(bool win, int score, int bestScore, bool isNewRecord)
        {
            Win = win;
            Score = score;
            BestScore = bestScore;
            IsNewRecord = isNewRecord;
        }
    }

    /// <summary>启动读档 → UI：把最高分 / 通关次数交给界面展示（UI 不直接读存档文件）。</summary>
    public readonly struct SaveDataLoadedEvent
    {
        public readonly int BestScore;
        public readonly int ClearCount;

        public SaveDataLoadedEvent(int bestScore, int clearCount)
        {
            BestScore = bestScore;
            ClearCount = clearCount;
        }
    }

    /// <summary>启动校验 → UI：配置有错，展示错误面板而不是静默继续。</summary>
    public readonly struct ConfigValidationFailedEvent
    {
        public readonly IReadOnlyList<string> Errors;

        public ConfigValidationFailedEvent(IReadOnlyList<string> errors)
        {
            Errors = errors;
        }
    }
}
