using System.Collections.Generic;

namespace BadIceCream
{
    /// <summary>流程状态（L3.2 起由 GameStateMachine 管理；功能扩展新增 LevelSelect 选关）。</summary>
    public enum GameState
    {
        Boot,         // 刚进场景，配置校验中
        MainMenu,     // 主菜单
        LevelSelect,  // 选关界面
        Playing,      // 游玩中
        Paused,       // 暂停
        Result,       // 过关 / 被抓结算
        Error,        // 配置校验失败
    }

    /// <summary>UI 能向流程发出的请求类型（只是「请求」，是否执行由流程决定）。</summary>
    public enum GameRequestType
    {
        StartGame,          // 主菜单「开始游戏」→ 打开选关
        StartLevel,         // 选关界面点某一关（携带 LevelIndex）
        NextLevel,          // 结算界面「下一关」
        Pause,
        Resume,
        Restart,
        BackToMainMenu,
        BackToLevelSelect,  // 从结算回到选关
        Quit,
    }

    /// <summary>UI / 输入 → 流程：按钮或快捷键发起的请求。Source 仅用于事件流水定位。</summary>
    public readonly struct GameRequestEvent
    {
        public readonly GameRequestType Type;
        public readonly string Source;
        /// <summary>与关卡有关的请求（StartLevel）携带的目标关卡下标；其它请求为 -1。</summary>
        public readonly int LevelIndex;
        /// <summary>功能扩展 v7：StartGame 可携带想要的玩家数（1 = 单人，2 = 本地双人）；0 = 不指定 / 沿用当前会话人数。</summary>
        public readonly int PlayerCount;

        public GameRequestEvent(GameRequestType type, string source = "", int levelIndex = -1, int playerCount = 0)
        {
            Type = type;
            Source = source;
            LevelIndex = levelIndex;
            PlayerCount = playerCount;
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

    /// <summary>逻辑 → UI：进入游玩时告知当前是哪一关（HUD 显示关卡名与进度）。</summary>
    public readonly struct LevelStartedEvent
    {
        public readonly int LevelIndex;
        public readonly int LevelCount;
        public readonly string DisplayName;
        /// <summary>功能扩展 v7：本局实际参与的玩家数（1 = 单人，2 = 本地同屏双人）。</summary>
        public readonly int PlayerCount;

        public LevelStartedEvent(int levelIndex, int levelCount, string displayName, int playerCount = 1)
        {
            LevelIndex = levelIndex;
            LevelCount = levelCount;
            DisplayName = displayName;
            PlayerCount = playerCount;
        }
    }

    /// <summary>逻辑 → UI：选关数据快照（关卡名 / 每关最高分 / 已解锁到第几关）。数组为拷贝，UI 可安全持有。</summary>
    public readonly struct LevelProgressEvent
    {
        public readonly string[] DisplayNames;
        public readonly int[] BestScores;
        /// <summary>已解锁的最高关卡下标（0 起；0 表示只解锁了第 1 关）。</summary>
        public readonly int HighestUnlocked;

        public LevelProgressEvent(string[] displayNames, int[] bestScores, int highestUnlocked)
        {
            DisplayNames = displayNames;
            BestScores = bestScores;
            HighestUnlocked = highestUnlocked;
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

    /// <summary>
    /// 逻辑 → UI：本局结束（Win = 过关 / 失败）。
    /// 多关推进后：BestScore 是**本关**最高分；HasNextLevel / AllCleared 告诉结算界面显示「下一关」还是「全部通关」。
    /// </summary>
    public readonly struct LevelFinishedEvent
    {
        public readonly bool Win;
        public readonly int Score;
        public readonly int BestScore;
        public readonly bool IsNewRecord;
        public readonly int LevelIndex;
        public readonly bool HasNextLevel;
        /// <summary>过关且这是配置里的最后一关。</summary>
        public readonly bool AllCleared;

        public LevelFinishedEvent(bool win, int score, int bestScore, bool isNewRecord,
            int levelIndex, bool hasNextLevel, bool allCleared)
        {
            Win = win;
            Score = score;
            BestScore = bestScore;
            IsNewRecord = isNewRecord;
            LevelIndex = levelIndex;
            HasNextLevel = hasNextLevel;
            AllCleared = allCleared;
        }
    }

    /// <summary>启动读档 / 过关写档 → UI：把全局最高分与通关次数交给界面展示（UI 不直接读存档文件）。</summary>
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
