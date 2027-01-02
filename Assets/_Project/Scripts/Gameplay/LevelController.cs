using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BadIceCream
{
    /// <summary>
    /// 关卡与流程入口（挂在场景的 "Game" 对象上）：
    ///   1. 校验配置（LevelValidator）：坏配置直接停在错误面板，不静默继续；
    ///   2. 读档 + 修整多关进度（ProgressRules）：已解锁到第几关、每关最高分；
    ///   3. 按当前关卡的 SO_LevelConfig 字符地图，用占位方块拼出地板 / 冰墙 / 冰块并生成实体；
    ///   4. L3.2：流程交给 GameStateMachine（白名单迁移），对外只通过 GameEventBus 通信——
    ///      发布 状态变化 / 关卡开始 / 得分 / 水果数 / 结算 / 选关进度 / 配置错误 事件；订阅 UI 发来的请求事件。
    ///      本类不引用任何界面视图，界面也不引用本类；副作用（时间缩放、输入开关）仍由本类掌控。
    ///   5. 功能扩展：选关（StartLevel）+ 多关推进（过关解锁下一关，结算「下一关」）。
    ///      切关 / 重来 / 回菜单沿用「重载场景」：用静态标记告诉新场景「加载哪一关、进哪个状态、几个人玩」。
    ///   6. 功能扩展（冰块机制）：地图 'B' 与玩家空格生成的冰墙都是 IceBlock 实体；规则判定在纯逻辑 IceRules，
    ///      本类负责生成/销毁实体并同步 LevelGrid 的冰层（玩家移动、敌人 BFS 寻路自动把冰当障碍）。
    ///   7. 功能扩展 v4：敌人由 SO_EnemyConfig 配置，决策交给 Core/AI 下的 IEnemyBrain 实现。
    ///   8. 功能扩展 v7（本类核心变化）：逻辑改为**固定 tick**（LogicClock，1/60s）；每个玩家槽位持有一个
    ///      IInputSource（本地 = KeyboardInputSource），每 tick 轮询得到 PlayerInputCommand 后应用到对应玩家；
    ///      支持本地同屏 2 人（Players 列表 + 'Q' 出生点），每名玩家独立冰技能冷却、互相挡路。
    ///      将来联网只需把某个槽位的输入源换成网络来源（NetworkInputSource），规则层不用改。
    ///   9. 功能扩展 v10：玩家被敌人碰到后进入死亡状态（压扁成扁盘留在原地），敌人按原本节奏自然走过
    ///      （deathCrushDuration 秒的展示窗口，不做额外加速）再进入失败结算。
    ///  10. 功能扩展 v11：水果按类型分波生成（顺序 = SO_GameConfig.fruits）；开局只生成第 1 波，
    ///      一种水果被吃干净后才生成下一种，全部波次清空才过关。
    ///  11. 功能扩展 v12：三种新水果步法（跃进一格 / 马走日 / 遇冰墙跳到冰墙对面），
    ///      选落点纯逻辑在 FruitRules，实体只负责按配置节奏与跳跃弧线表现。
    /// </summary>
    public sealed class LevelController : MonoBehaviour
    {
        // L3.1：数值与关卡都外置到 Assets/_Project/Config/ 下的 SO 资产，这里只留序列化引用
        [SerializeField] private SO_GameConfig config = null;

        private const float PlayerY = 0.56f;   // 胶囊半高：贴地
        private const float FruitY = 0.42f;
        private const float EnemyY = 0.42f;
        private const float IceY = 0.35f;      // 冰块中心高度（半高 0.35 贴地）

        /// <summary>功能扩展 v5：生成/破坏冰墙时从玩家位置向外逐格的节奏（秒/块）。</summary>
        public const float IceStaggerSeconds = 0.1f;

        /// <summary>功能扩展 v7：本地同屏最多支持的玩家数（键位表可按玩家槽位扩展）。</summary>
        public const int MaxLocalPlayers = 2;

        // 玩家与敌人的平面距离小于它就判抓到（0.6 格：刚好在双方身体开始重叠时，又不误伤相邻格 1.0 格）
        private const float CatchDistance = 0.6f;

        // 重载场景时携带的一次性意图：目标关卡下标（-1 = 不指定，用第 1 关）、加载后要进入的状态、玩家数
        private static int s_pendingLevelIndex = -1;
        private static GameState s_initialState = GameState.MainMenu;
        private static int s_playerCount = 1;

        public static LevelController Instance { get; private set; }

        /// <summary>全局数值配置（玩家/敌人脚本通过它读移速、节奏等）。</summary>
        public SO_GameConfig Config => config;

        /// <summary>事件总线（调试/测试时可直接读流水）。</summary>
        public GameEventBus Events => _events;

        public LevelGrid Grid { get; private set; }

        /// <summary>1 号玩家（槽位 0）；兼容单人时代的调用 / 测试。</summary>
        public PlayerController Player => _players.Count > 0 ? _players[0] : null;

        /// <summary>功能扩展 v7：本局实际生成的玩家列表（按槽位顺序：0 = P1，1 = P2）。</summary>
        public IReadOnlyList<PlayerController> Players => _players;

        /// <summary>本局实际参与的玩家数（1 或 2；关卡缺 'Q' 时双人会话会降为 1 并打 Warning）。</summary>
        public int ActivePlayerCount => _players.Count;

        /// <summary>本会话请求的玩家数（1 = 单人，2 = 本地双人；切关/重来/下一关保持不变）。</summary>
        public int SessionPlayerCount => _sessionPlayerCount;

        /// <summary>功能扩展 v7：逻辑时钟（固定 tick；已推进的 tick 数即逻辑帧号）。</summary>
        public LogicClock Clock => _clock;

        public EnemyAI[] Enemies { get; private set; }

        /// <summary>当前关卡下标（对应 config.levels）。</summary>
        public int CurrentLevelIndex { get; private set; }

        public SO_LevelConfig CurrentLevel => config != null && config.levels != null && CurrentLevelIndex >= 0 && CurrentLevelIndex < config.levels.Length
            ? config.levels[CurrentLevelIndex]
            : null;

        public GameState CurrentState => _fsm.Current;
        public bool IsPlaying => _fsm.Current == GameState.Playing;

        public int TotalFruits { get; private set; }

        /// <summary>尚未被吃掉的水果数（含尚未生成的后续波次）；与 TotalFruits 一起驱动水果计数 HUD。</summary>
        public int RemainingFruits => _fruits.Count + _unspawnedFruits;

        /// <summary>当前已生成到第几波水果（1 起；0 = 尚未生成）。</summary>
        public int CurrentFruitWave => _currentFruitWave + 1;

        /// <summary>本关水果波次总数（按 SO_GameConfig.fruits 类型表顺序）。</summary>
        public int FruitWaveCount => _fruitWaves.Count;

        /// <summary>当前存活的水果实体（测试/调试用；移动水果的 Cell 会随移动更新）。</summary>
        public IReadOnlyList<Fruit> Fruits => _fruits;
        public int Score { get; private set; }

        private readonly List<Fruit> _fruits = new List<Fruit>();
        // 功能扩展 v11：按水果类型分组的波次；上一波吃干净才生成下一波
        private readonly List<FruitWave> _fruitWaves = new List<FruitWave>();
        private int _currentFruitWave = -1;
        private int _unspawnedFruits;
        private readonly List<PlayerController> _players = new List<PlayerController>();
        // 功能扩展 v7：每个玩家槽位一个输入源（本地 = 键盘；将来联网 = 网络包）
        private readonly List<IInputSource> _inputSources = new List<IInputSource>();
        // 功能扩展（冰块机制）：格子 → 冰块实体；与 LevelGrid 的冰层保持一致
        private readonly Dictionary<Vector2Int, IceBlock> _iceBlocks = new Dictionary<Vector2Int, IceBlock>();
        private readonly GameStateMachine _fsm = new GameStateMachine();
        private readonly LogicClock _clock = new LogicClock();
        // 功能扩展 v4：每种敌人类型按配置的 color 缓存一份占位材质
        private readonly Dictionary<SO_EnemyConfig, Material> _enemyMats = new Dictionary<SO_EnemyConfig, Material>();
        // 功能扩展 v6：每种水果类型按配置的 color 缓存一份占位材质
        private readonly Dictionary<SO_FruitConfig, Material> _fruitMats = new Dictionary<SO_FruitConfig, Material>();
        private Transform _entitiesRoot;
        private GameEventBus _events;
        private SaveData _save;
        private int _sessionPlayerCount = 1;
        // v10：玩家已被踩扁，短暂展示扁盘（敌人照常节奏走）；窗口结束再进失败结算
        private bool _defeatPending;
        private float _defeatCrushRemaining;

        /// <summary>是否有玩家已死亡、正在播放死亡展示窗口。</summary>
        public bool IsDefeatPending => _defeatPending;
        private Material _floorLightMat;
        private Material _floorDarkMat;
        private Material _wallMat;
        private Material _iceMat;
        private Material _frozenIceMat;   // v8：冰封水果用的半透明冰壳
        private Material _playerMat;
        private Material _player2Mat;
        private Material _fruitMat;
        private Material _enemyMat;

        private void Awake()
        {
            Instance = this;
            _events = new GameEventBus();

            // 界面只拿到事件总线：订阅事件、发请求；它不认识 LevelController
            var ui = gameObject.AddComponent<UIRoot>();
            ui.Bind(_events);

            _events.Subscribe<GameRequestEvent>(OnGameRequest);

            // 重载场景带入的一次性意图（先取出并复位，避免影响下一次普通启动）
            int requestedPlayers = s_playerCount;
            s_playerCount = 1;
            _sessionPlayerCount = Mathf.Clamp(requestedPlayers, 1, MaxLocalPlayers);

            // L3.1：先校验配置，任何一条不通过就停在错误界面（Console 同时打 Error），不静默继续
            List<string> errors = LevelValidator.Validate(config);
            if (errors.Count > 0)
            {
                foreach (string error in errors) Debug.LogError("[Config] " + error);
                _events.Publish(new ConfigValidationFailedEvent(errors));
                ChangeState(GameState.Error);
                return;
            }

            // L3.3：启动时读档（失败自动回退默认值）；功能扩展：把进度修整成和关卡表一致
            _save = SaveService.Load();
            ProgressRules.Normalize(_save, config.levels.Length);
            _events.Publish(new SaveDataLoadedEvent(_save.bestScore, _save.clearCount));
            PublishLevelProgress();

            // 决定本次加载哪一关、加载后进哪个状态（重载场景时由静态意图带入；普通启动 = 第 1 关 + 主菜单）
            int requested = s_pendingLevelIndex;
            GameState initialState = s_initialState;
            s_pendingLevelIndex = -1;
            s_initialState = GameState.MainMenu;

            CurrentLevelIndex = requested >= 0 && requested < config.levels.Length ? requested : 0;

            Grid = new LevelGrid(config.levels[CurrentLevelIndex].grid);

            CreateMaterials();
            BuildBoard();
            SpawnEntities();

            if (initialState != GameState.Playing && initialState != GameState.LevelSelect)
                initialState = GameState.MainMenu;

            if (initialState == GameState.Playing)
                EnterPlaying();
            else
                ChangeState(initialState);
        }

        private void OnDestroy()
        {
            if (_events != null) _events.Unsubscribe<GameRequestEvent>(OnGameRequest);
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            // 全局快捷键（不属于任何玩家，按渲染帧读一次即可）：Esc 暂停/继续/返回、R 重来、N 下一关、F1 事件流水
            HandleGlobalKeys();

            if (!IsPlaying) return;

            // 功能扩展 v7：逻辑只在固定 tick 上推进。渲染帧可能对应 0 个、1 个或多个 tick；
            // 与帧率无关，所以本地双人、以后联网（服务器固定 tick）用的是同一套规则节奏。
            int due = _clock.Advance(Time.deltaTime);
            for (int i = 0; i < due; i++)
            {
                if (!IsPlaying) break;
                RunTick(_clock.NextTick());
            }
        }

        /// <summary>一个固定逻辑 tick：先推进所有实体逻辑，再采样每个玩家的输入命令并应用，最后做连续抓人判定（开放给测试/联机权威端）。</summary>
        public void RunTick(int tick)
        {
            float dt = _clock.TickSeconds;

            // 1) 逻辑推进：玩家（移动补间 / 冰技能冷却）→ 敌人（Brain 冷却 / 步进 / 补间）→ 水果（随机移动计时 / 补间）
            for (int i = 0; i < _players.Count; i++)
            {
                if (_players[i] != null) _players[i].AdvanceTick(dt);
                if (!IsPlaying) return;
            }

            if (Enemies != null)
            {
                for (int i = 0; i < Enemies.Length; i++)
                {
                    if (Enemies[i] != null) Enemies[i].AdvanceTick(dt);
                    if (!IsPlaying) return;
                }
            }

            // 水果列表在「被吃掉」时会在回调里移除元素，所以倒序遍历
            for (int i = _fruits.Count - 1; i >= 0; i--)
            {
                if (i >= _fruits.Count) continue;
                Fruit fruit = _fruits[i];
                if (fruit != null) fruit.AdvanceTick(dt);
                if (!IsPlaying) return;
            }

            // v10：已有人被踩扁 → 敌人照常按 Brain 节奏推进（上面已推进），窗口结束再进失败结算；
            //      这期间不再采样输入、不再吃水果、不再重复抓人判定
            if (_defeatPending)
            {
                _defeatCrushRemaining -= dt;
                if (_defeatCrushRemaining <= 0f)
                {
                    Debug.Log("[Level] 死亡展示结束 —— 失败！");
                    FinishLevel(false);
                }
                return;
            }

            // 2) 输入：每个玩家槽位从自己的输入源取一个命令 → 应用到对应玩家（只可能改到自己）
            for (int i = 0; i < _players.Count; i++)
            {
                PlayerController player = _players[i];
                if (player == null || !player.InputEnabled) continue;
                if (i >= _inputSources.Count) continue;

                PlayerInputCommand cmd = _inputSources[i].Poll(tick, player.PlayerIndex);
                if (cmd.IcePressed) OnIceActionInput(player);
                if (!IsPlaying) return;
                player.ConsumeCommand(cmd);
            }
            if (!IsPlaying) return;

            // 3) 抓人连续判定：玩家和敌人相向而行、在同一 tick 互换格子时补上判定（用逻辑位置，不看渲染插值）
            CheckCatchDistance();
        }

        private void HandleGlobalKeys()
        {
            // Esc：游玩 ⇄ 暂停；选关界面 → 返回主菜单。发「请求事件」而不是直接改状态，和按钮走同一条路径
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_fsm.Current == GameState.Playing) _events.Publish(new GameRequestEvent(GameRequestType.Pause, "Esc"));
                else if (_fsm.Current == GameState.Paused) _events.Publish(new GameRequestEvent(GameRequestType.Resume, "Esc"));
                else if (_fsm.Current == GameState.LevelSelect) _events.Publish(new GameRequestEvent(GameRequestType.BackToMainMenu, "Esc"));
                return;
            }

            // 结算后：R 快速重来；N 进入下一关（是否真的有下一关由流程判断）
            if (_fsm.Current == GameState.Result)
            {
                if (Input.GetKeyDown(KeyCode.R))
                    _events.Publish(new GameRequestEvent(GameRequestType.Restart, "R"));
                else if (Input.GetKeyDown(KeyCode.N))
                    _events.Publish(new GameRequestEvent(GameRequestType.NextLevel, "N"));
            }

            // F1：打印最近 20 条事件流水（回答「事件总线怎么定位谁发的事件」）
            if (Input.GetKeyDown(KeyCode.F1))
                Debug.Log(_events.DumpRecentTrace(20));
        }

        /// <summary>连续碰撞检查：任一存活玩家与任一敌人的逻辑平面距离 &lt; CatchDistance → 碾死（任一玩家被抓即本局失败）。</summary>
        private void CheckCatchDistance()
        {
            if (!IsPlaying || _defeatPending || Enemies == null) return;

            for (int p = 0; p < _players.Count; p++)
            {
                PlayerController player = _players[p];
                if (player == null || player.IsDead) continue;

                if (FindTouchingEnemy(player) != null)
                {
                    OnPlayerCaught(player);
                    return;
                }
            }
        }

        /// <summary>找出当前与 player 身体重叠的敌人（用逻辑位置，不看渲染插值）。</summary>
        private EnemyAI FindTouchingEnemy(PlayerController player)
        {
            if (player == null || Enemies == null) return null;
            Vector3 playerPos = player.LogicPosition;
            for (int e = 0; e < Enemies.Length; e++)
            {
                EnemyAI enemy = Enemies[e];
                if (enemy == null) continue;

                Vector3 enemyPos = enemy.LogicPosition;
                float dx = playerPos.x - enemyPos.x;
                float dz = playerPos.z - enemyPos.z;
                if (dx * dx + dz * dz < CatchDistance * CatchDistance) return enemy;
            }
            return null;
        }

        // ---------- 流程：请求 → 状态机 → 事件 ----------

        private void OnGameRequest(GameRequestEvent request)
        {
            switch (request.Type)
            {
                case GameRequestType.StartGame:
                    if (_fsm.Current == GameState.MainMenu) HandleStartGameRequest(request);
                    break;
                case GameRequestType.StartLevel:
                    TryStartLevel(request.LevelIndex);
                    break;
                case GameRequestType.NextLevel:
                    NextLevel();
                    break;
                case GameRequestType.Pause:
                    PauseGame();
                    break;
                case GameRequestType.Resume:
                    ResumeGame();
                    break;
                case GameRequestType.Restart:
                    Restart();
                    break;
                case GameRequestType.BackToMainMenu:
                    BackToMainMenu();
                    break;
                case GameRequestType.BackToLevelSelect:
                    BackToLevelSelect();
                    break;
                case GameRequestType.Quit:
                    QuitGame();
                    break;
            }
        }

        /// <summary>
        /// 主菜单点了「开始游戏」：可携带玩家数（1 = 单人 / 2 = 本地双人）。
        /// 玩家数量在 Awake 时按场景意图生成，所以「单人 ⇄ 双人」切换要重载场景换槽位（直接进选关界面）。
        /// </summary>
        private void HandleStartGameRequest(GameRequestEvent request)
        {
            int want = request.PlayerCount >= 1
                ? Mathf.Clamp(request.PlayerCount, 1, MaxLocalPlayers)
                : _sessionPlayerCount;

            if (want != _sessionPlayerCount)
            {
                LoadLevel(-1, GameState.LevelSelect, want);
                return;
            }
            ChangeState(GameState.LevelSelect);
        }

        /// <summary>选关界面点了某一关：必须已解锁；选的就是当前已加载的关直接开局，否则重载场景换关。</summary>
        private void TryStartLevel(int levelIndex)
        {
            if (_fsm.Current != GameState.LevelSelect) return;

            if (levelIndex < 0 || levelIndex >= config.levels.Length)
            {
                Debug.LogWarning($"[Flow] 关卡下标 {levelIndex} 超出配置范围（0–{config.levels.Length - 1}），忽略");
                return;
            }
            if (!ProgressRules.IsUnlocked(_save, levelIndex))
            {
                Debug.LogWarning($"[Flow] 关卡 {levelIndex + 1} 尚未解锁（已解锁到第 {_save.highestUnlocked + 1} 关），拒绝进入");
                return;
            }

            if (levelIndex == CurrentLevelIndex)
            {
                EnterPlaying();   // 棋盘已经是这一关，不用重载
                return;
            }
            LoadLevel(levelIndex, GameState.Playing);
        }

        /// <summary>结算界面点「下一关」：必须有下一关且已解锁（过关时已解锁）。</summary>
        private void NextLevel()
        {
            if (_fsm.Current != GameState.Result) return;

            int next = CurrentLevelIndex + 1;
            if (!ProgressRules.HasNextLevel(CurrentLevelIndex, config.levels.Length)) return;
            if (!ProgressRules.IsUnlocked(_save, next))
            {
                Debug.LogWarning($"[Flow] 下一关（第 {next + 1} 关）尚未解锁，拒绝进入");
                return;
            }
            LoadLevel(next, GameState.Playing);
        }

        private void EnterPlaying()
        {
            if (!ChangeState(GameState.Playing)) return;

            // 进入游玩时推一次初始数据：HUD 不读战斗数据，完全靠事件刷新
            _events.Publish(new LevelStartedEvent(CurrentLevelIndex, config.levels.Length,
                config.levels[CurrentLevelIndex].displayName, _players.Count));
            _events.Publish(new FruitCountChangedEvent(RemainingFruits, TotalFruits, false));
            _events.Publish(new ScoreChangedEvent(Score, 0, false));
        }

        private void PauseGame()
        {
            if (_fsm.Current != GameState.Playing) return;   // 连点 / 重复暂停：不是游玩态就忽略
            ChangeState(GameState.Paused);
        }

        private void ResumeGame()
        {
            if (_fsm.Current != GameState.Paused) return;
            ChangeState(GameState.Playing);
        }

        /// <summary>统一的状态出口：状态机白名单校验通过才生效，然后应用副作用并发布 StateChanged 事件。</summary>
        private bool ChangeState(GameState next)
        {
            GameState previous = _fsm.Current;
            if (!_fsm.TryTransition(next))
            {
                Debug.LogWarning($"[Flow] 非法状态迁移被拒绝：{previous} → {next}");
                return false;
            }

            Debug.Log($"[Flow] {previous} → {next}");
            ApplyStateSideEffects();
            _events.Publish(new GameStateChangedEvent(previous, next));   // UI 收到后自己切换到对应界面
            return true;
        }

        /// <summary>状态带来的「非界面」副作用：时间流速与全部玩家输入开关。</summary>
        private void ApplyStateSideEffects()
        {
            bool playing = _fsm.Current == GameState.Playing;
            switch (_fsm.Current)
            {
                case GameState.Playing:
                    Time.timeScale = 1f;
                    break;
                case GameState.Paused:
                    Time.timeScale = 0f;          // 冻结敌人 / 水果浮动 / 补间
                    break;
                default:
                    Time.timeScale = 1f;
                    break;
            }

            for (int i = 0; i < _players.Count; i++)
                if (_players[i] != null) _players[i].InputEnabled = playing;
        }

        /// <summary>重来：重载同一关并直接开局（保持当前是单人还是双人会话）。</summary>
        private void Restart()
        {
            if (_fsm.Current != GameState.Paused && _fsm.Current != GameState.Result) return;
            LoadLevel(CurrentLevelIndex, GameState.Playing);
        }

        private void BackToMainMenu()
        {
            LoadLevel(-1, GameState.MainMenu);
        }

        private void BackToLevelSelect()
        {
            if (_fsm.Current != GameState.Result && _fsm.Current != GameState.Paused) return;
            LoadLevel(-1, GameState.LevelSelect);
        }

        /// <summary>
        /// 重载当前场景：记住「加载哪一关（-1 = 第 1 关 / 不指定）」「加载后进哪个状态」「几个人玩（默认沿用当前会话）」。
        /// </summary>
        private void LoadLevel(int levelIndex, GameState initialState, int playerCount = -1)
        {
            Time.timeScale = 1f;
            s_pendingLevelIndex = levelIndex;
            s_initialState = initialState;
            s_playerCount = playerCount > 0 ? Mathf.Clamp(playerCount, 1, MaxLocalPlayers) : _sessionPlayerCount;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------- 进度事件 ----------

        /// <summary>把选关需要的快照（关卡名 / 每关最高分 / 已解锁到第几关）发给界面；数组用拷贝，界面可安全持有。</summary>
        private void PublishLevelProgress()
        {
            int count = config.levels.Length;
            var names = new string[count];
            var bests = new int[count];
            for (int i = 0; i < count; i++)
            {
                names[i] = config.levels[i].displayName;
                bests[i] = ProgressRules.LevelBest(_save, i);
            }
            _events.Publish(new LevelProgressEvent(names, bests, _save.highestUnlocked));
        }

        // ---------- 输入源（功能扩展 v7） ----------

        /// <summary>
        /// 为每个玩家槽位建立输入源：默认是本地键盘（按 SO_GameConfig.playerKeyMaps 的键位表）。
        /// 将来联网：在此把非本地槽位换成 NetworkInputSource 即可，规则层不用改。
        /// </summary>
        private void SetupInputSources()
        {
            _inputSources.Clear();
            for (int i = 0; i < _players.Count; i++)
            {
                PlayerKeyMap map = config.playerKeyMaps != null && i < config.playerKeyMaps.Length && config.playerKeyMaps[i] != null
                    ? config.playerKeyMaps[i]
                    : PlayerKeyMap.CreateDefault(i);
                _inputSources.Add(new KeyboardInputSource(map));
            }
        }

        /// <summary>测试 / 将来联机的注入点：替换某个玩家槽位的输入源（如假输入源、网络输入源）。</summary>
        public void SetInputSource(int playerIndex, IInputSource source)
        {
            if (source == null || playerIndex < 0 || playerIndex >= _inputSources.Count) return;
            _inputSources[playerIndex] = source;
        }

        // ---------- 场景搭建 ----------

        private void BuildBoard()
        {
            var gridRoot = new GameObject("Grid").transform;
            gridRoot.SetParent(transform, false);

            for (int row = 0; row < Grid.Height; row++)
            {
                for (int col = 0; col < Grid.Width; col++)
                {
                    var cell = new Vector2Int(col, row);
                    char ch = Grid.Get(cell);
                    Vector3 center = Grid.CellToWorld(cell);

                    // 交错配色的地板格，让格子边界肉眼可见
                    var tile = CreatePrimitive(PrimitiveType.Cube, $"Tile_{col}_{row}", gridRoot,
                        center + new Vector3(0f, -0.025f, 0f), new Vector3(1f, 0.05f, 1f),
                        (col + row) % 2 == 0 ? _floorLightMat : _floorDarkMat);
                    tile.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

                    // 功能扩展（冰块机制）：冰块改由 IceBlock 实体表示（可破坏、可生成），这里只建地板与不可破坏的墙
                    if (ch == LevelGrid.Wall)
                    {
                        CreatePrimitive(PrimitiveType.Cube, $"Wall_{col}_{row}", gridRoot,
                            center + new Vector3(0f, 0.5f, 0f), new Vector3(1f, 1f, 1f), _wallMat);
                    }
                }
            }
        }

        private void SpawnEntities()
        {
            var entitiesRoot = new GameObject("Entities").transform;
            entitiesRoot.SetParent(transform, false);
            _entitiesRoot = entitiesRoot;

            SO_LevelConfig level = CurrentLevel;

            // 实体 1：玩家（功能扩展 v7：玩家槽位列表；槽位 0 用 'P'，槽位 1 用 'Q'）
            int spawnCount = Mathf.Min(_sessionPlayerCount, Grid.PlayerStarts.Count);
            if (spawnCount < _sessionPlayerCount)
            {
                string levelId = level != null ? level.levelId : "?";
                Debug.LogWarning($"[Level] 关卡 {levelId} 只有 {Grid.PlayerStarts.Count} 个玩家出生点（需要 {_sessionPlayerCount} 个，'P' 后还需 'Q'），按 {spawnCount} 人开局");
            }
            for (int i = 0; i < spawnCount; i++)
                SpawnPlayer(i, Grid.PlayerStarts[i]);
            SetupInputSources();

            // 实体 2：水果（功能扩展 v6 配置驱动 / v11 按类型分波生成）
            //   波次顺序 = SO_GameConfig.fruits 表顺序：第 1 波 = 地图 'F'（defaultFruit），
            //   其后波次 = fruitSpawns 里对应类型的水果；开局只生成第 1 波
            _fruitWaves.Clear();
            _currentFruitWave = -1;
            _fruitWaves.AddRange(FruitWaveRules.BuildWaves(Grid.FruitCells, level != null ? level.fruitSpawns : null, config));
            TotalFruits = 0;
            foreach (FruitWave wave in _fruitWaves) TotalFruits += wave.Count;
            _unspawnedFruits = TotalFruits;
            TrySpawnNextFruitWave();

            // 实体 3：敌人（功能扩展 v4；v9 生成时识别彼此，绝不叠在同一格）
            //   地图字符 'E' → SO_GameConfig.defaultEnemy（默认类型）
            //   关卡 enemySpawns 列表 → 指定类型（可在一关里混放多种敌人）
            var enemies = new List<EnemyAI>();
            var occupiedEnemyCells = new HashSet<Vector2Int>();
            foreach (Vector2Int cell in Grid.EnemyStarts)
            {
                if (!occupiedEnemyCells.Add(cell)) continue;
                enemies.Add(SpawnEnemy(cell, config.defaultEnemy));
            }

            if (level != null && level.enemySpawns != null)
            {
                foreach (EnemySpawn spawn in level.enemySpawns)
                {
                    if (spawn == null || spawn.enemy == null) continue;
                    var cell = new Vector2Int(spawn.x, spawn.y);
                    if (!occupiedEnemyCells.Add(cell))
                    {
                        Debug.LogWarning($"[Level] enemySpawns（{cell.x}, {cell.y}）与已有敌人重叠，已跳过，避免敌人叠在一起");
                        continue;
                    }
                    enemies.Add(SpawnEnemy(cell, spawn.enemy));
                }
            }
            Enemies = enemies.ToArray();

            // 实体 4：冰块（地图里的 'B' 也生成实体，可被空格破坏；玩家造的冰墙走同一个生成入口）
            var initialIce = new List<Vector2Int>(Grid.IceCells);
            foreach (Vector2Int cell in initialIce) SpawnIceBlock(cell);
        }

        /// <summary>生成一个玩家槽位：外观颜色按槽位区分（P1 黄 / P2 青），出生点来自地图 'P' / 'Q'。</summary>
        private void SpawnPlayer(int playerIndex, Vector2Int cell)
        {
            Material mat = playerIndex == 0 ? _playerMat : _player2Mat;
            var go = CreatePrimitive(PrimitiveType.Capsule, $"Player_{playerIndex + 1}", _entitiesRoot,
                Grid.CellToWorld(cell, PlayerY), new Vector3(0.62f, 0.56f, 0.62f), mat);
            var player = go.AddComponent<PlayerController>();
            player.Init(this, cell, playerIndex);
            _players.Add(player);
        }

        /// <summary>生成一个敌人：外观（颜色/缩放）与行为（Brain/节奏）都来自它的 SO_EnemyConfig。</summary>
        private EnemyAI SpawnEnemy(Vector2Int cell, SO_EnemyConfig enemyConfig)
        {
            float scale = enemyConfig != null && enemyConfig.scale > 0f ? enemyConfig.scale : 1f;
            string id = enemyConfig != null && !string.IsNullOrEmpty(enemyConfig.enemyId) ? enemyConfig.enemyId : "E";
            var enemyGo = CreatePrimitive(PrimitiveType.Cube, $"Enemy_{id}_{cell.x}_{cell.y}", _entitiesRoot,
                Grid.CellToWorld(cell, EnemyY * scale), new Vector3(0.8f, 0.8f, 0.8f) * scale, GetEnemyMaterial(enemyConfig));
            enemyGo.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
            var enemy = enemyGo.AddComponent<EnemyAI>();
            enemy.Init(this, cell, enemyConfig);
            return enemy;
        }

        private Material GetEnemyMaterial(SO_EnemyConfig enemyConfig)
        {
            if (enemyConfig == null) return _enemyMat;
            if (_enemyMats.TryGetValue(enemyConfig, out Material mat) && mat != null) return mat;
            mat = CreateMaterial(enemyConfig.color);
            _enemyMats[enemyConfig] = mat;
            return mat;
        }

        // ---------- 水果（功能扩展 v6：配置驱动 / 可移动；v7：逻辑由 tick 驱动；v11：按类型分波生成） ----------

        /// <summary>生成下一波水果（可能跳过无可用格子的波次）；返回是否成功生成了至少一个水果。</summary>
        private bool TrySpawnNextFruitWave()
        {
            while (_currentFruitWave + 1 < _fruitWaves.Count)
            {
                _currentFruitWave++;
                FruitWave wave = _fruitWaves[_currentFruitWave];
                _unspawnedFruits -= wave.Count;
                int before = _fruits.Count;

                foreach (Vector2Int preferred in wave.SpawnCells)
                {
                    if (!FruitWaveRules.TryFindFreeCell(Grid, preferred, IsCellOccupiedByFruitWaveActor, out Vector2Int cell))
                    {
                        Debug.LogWarning($"[Level] 第 {_currentFruitWave + 1} 波水果出生格 ({preferred.x}, {preferred.y}) 附近没有可走空格，已跳过");
                        continue;
                    }
                    SpawnFruit(cell, wave.Type);
                }

                Debug.Log($"[Level] 生成第 {_currentFruitWave + 1}/{_fruitWaves.Count} 波水果：{wave.TypeId} ×{_fruits.Count - before}");
                if (_fruits.Count > before) return true;
            }
            return false;
        }

        /// <summary>新一波水果落点避让：活玩家、敌人（含补间中的起点/目标格）与已有水果。</summary>
        private bool IsCellOccupiedByFruitWaveActor(Vector2Int cell)
        {
            if (IsCellOccupiedByPlayer(cell)) return true;
            if (Enemies != null)
            {
                foreach (EnemyAI enemy in Enemies)
                    if (enemy != null && enemy.Occupies(cell)) return true;
            }
            for (int i = 0; i < _fruits.Count; i++)
                if (_fruits[i] != null && _fruits[i].Cell == cell) return true;
            return false;
        }

        /// <summary>按水果配置生成一个水果：外观（颜色/大小）与行为（静态/移动、间隔）都来自 SO_FruitConfig。开放给测试/将来动态生成。</summary>
        public Fruit SpawnFruit(Vector2Int cell, SO_FruitConfig fruitConfig)
        {
            float scale = fruitConfig != null && fruitConfig.scale > 0f ? fruitConfig.scale : 1f;
            string id = fruitConfig != null && !string.IsNullOrEmpty(fruitConfig.fruitId) ? fruitConfig.fruitId : "F";
            var fruitGo = CreatePrimitive(PrimitiveType.Sphere, $"Fruit_{id}_{cell.x}_{cell.y}", _entitiesRoot,
                Grid.CellToWorld(cell, FruitY), Vector3.one * (0.52f * scale), GetFruitMaterial(fruitConfig));
            var fruit = fruitGo.AddComponent<Fruit>();
            fruit.Init(this, cell, fruitConfig);
            _fruits.Add(fruit);
            return fruit;
        }

        private Material GetFruitMaterial(SO_FruitConfig fruitConfig)
        {
            if (fruitConfig == null) return _fruitMat;
            if (_fruitMats.TryGetValue(fruitConfig, out Material mat) && mat != null) return mat;
            mat = CreateMaterial(fruitConfig.color);
            _fruitMats[fruitConfig] = mat;
            return mat;
        }

        /// <summary>移动水果想走进某格时查询：被其它水果或敌人占着就不能走（墙/冰由 LevelGrid.IsWalkable 挡；玩家格不挡，水果走上去会被吃）。</summary>
        public bool IsBlockedByActorForFruit(Vector2Int cell, Fruit self)
        {
            for (int i = 0; i < _fruits.Count; i++)
                if (_fruits[i] != null && !ReferenceEquals(_fruits[i], self) && _fruits[i].Cell == cell) return true;
            if (Enemies != null)
            {
                foreach (EnemyAI enemy in Enemies)
                    if (enemy != null && enemy.Occupies(cell)) return true;
            }
            return false;
        }

        /// <summary>水果移动到某格后通知：若任一存活玩家在那一格（水果撞上玩家）就被吃掉。</summary>
        public void OnFruitEnteredCell(Vector2Int cell, Fruit fruit)
        {
            if (!IsPlaying || _defeatPending || fruit == null) return;
            if (IsCellOccupiedByPlayer(cell)) CollectFruitAt(cell);
        }

        // ---------- 冰块机制（功能扩展：破冰 / 造冰墙；v7：每个玩家独立冷却） ----------

        /// <summary>兼容单人入口：对 1 号玩家触发一次冰技能输入（冷却与状态守卫在里面）。</summary>
        public void OnIceActionInput()
        {
            OnIceActionInput(Player);
        }

        /// <summary>
        /// 某个玩家的冰技能输入入口（面向方向破冰 / 造冰墙）；带状态守卫与该玩家自己的冷却。
        /// 命令（空格）与测试都走这里；真正的规则判定在 IceRules，执行在 UseIceAction。
        /// </summary>
        public void OnIceActionInput(PlayerController player)
        {
            if (!IsPlaying || player == null || player.IsMoving) return;
            if (player.IsIceOnCooldown) return;

            IceActionResult result = UseIceAction(player.Cell, player.Facing);
            if (result.Type == IceActionType.None) return;
            player.StartIceCooldown(config.iceActionCooldown);
        }

        /// <summary>
        /// 执行一次冰技能（供输入与 PlayMode 测试直接调用，不带冷却）：
        /// 规则由纯逻辑 IceRules.Resolve 决定；这里负责生成/销毁 IceBlock 并同步网格冰层。
        /// </summary>
        public IceActionResult UseIceAction(Vector2Int fromCell, Vector2Int facing)
        {
            if (!IsPlaying) return IceActionResult.Empty;

            // 水果不挡冰墙射线：经过水果格时一并生成冰墙并冻住水果，继续向前直到墙/冰/角色/边界
            IceActionResult result = IceRules.Resolve(Grid, fromCell, facing, IsCellOccupiedByActor);
            switch (result.Type)
            {
                case IceActionType.Break:
                    // 从玩家身边向远处逐格破碎（第 i 格延迟 i × 0.1s 开始收缩消失），逻辑冰层立即解除
                    int broken = 0;
                    int breakIndex = 0;
                    foreach (Vector2Int cell in result.Cells)
                    {
                        if (DestroyIceBlock(cell, breakIndex * IceStaggerSeconds)) broken++;
                        breakIndex++;
                    }
                    if (broken == 0) return IceActionResult.Empty;
                    Debug.Log($"[Ice] 破坏冰墙 {broken} 格（从 ({result.Cells[0].x}, {result.Cells[0].y}) 起）");
                    break;

                case IceActionType.Build:
                    // 从玩家身边向远处逐格生成（第 i 格延迟 i × 0.1s 弹出），逻辑冰层立即生效
                    int frozen = 0;
                    int buildIndex = 0;
                    foreach (Vector2Int cell in result.Cells)
                    {
                        bool freezesFruit = IsCellOccupiedByFruit(cell);
                        SpawnIceBlock(cell, buildIndex++ * IceStaggerSeconds, freezesFruit);
                        if (freezesFruit) frozen++;
                    }
                    Debug.Log($"[Ice] 生成冰墙 {result.Cells.Count} 格（冰冻水果 {frozen} 个，从 ({result.Cells[0].x}, {result.Cells[0].y}) 起）");
                    break;
            }
            return result;
        }

        /// <summary>某格是否被玩家 / 敌人占据（造冰射线遇到它们要停在前面，不能把角色盖进冰里）。</summary>
        private bool IsCellOccupiedByActor(Vector2Int cell)
        {
            if (IsCellOccupiedByPlayer(cell)) return true;
            if (Enemies != null)
            {
                foreach (EnemyAI enemy in Enemies)
                    if (enemy != null && enemy.Cell == cell) return true;
            }
            return false;
        }

        /// <summary>功能扩展 v8.1：某格是否有水果（该格生成冰墙时冻住水果，但不影响射线继续延伸）。</summary>
        private bool IsCellOccupiedByFruit(Vector2Int cell)
        {
            for (int i = 0; i < _fruits.Count; i++)
                if (_fruits[i] != null && _fruits[i].Cell == cell) return true;
            return false;
        }

        /// <summary>该格是否被「存活玩家」占着（v10：压扁的死者不再挡冰墙 / 吃水果 / 抓人）。</summary>
        private bool IsCellOccupiedByPlayer(Vector2Int cell)
        {
            for (int i = 0; i < _players.Count; i++)
                if (_players[i] != null && !_players[i].IsDead && _players[i].Cell == cell) return true;
            return false;
        }

        /// <summary>功能扩展 v7：该格是否被「另一名存活玩家」占着（玩家之间互相挡路，不能叠在同一格）。</summary>
        public bool IsCellOccupiedByOtherPlayer(Vector2Int cell, PlayerController self)
        {
            for (int i = 0; i < _players.Count; i++)
                if (!ReferenceEquals(_players[i], self) && _players[i] != null && !_players[i].IsDead && _players[i].Cell == cell) return true;
            return false;
        }

        private IceBlock SpawnIceBlock(Vector2Int cell, float appearDelay = 0f, bool frozenFruit = false)
        {
            var go = CreatePrimitive(PrimitiveType.Cube, $"IceBlock_{cell.x}_{cell.y}", _entitiesRoot,
                Grid.CellToWorld(cell, IceY), new Vector3(0.94f, 0.7f, 0.94f), frozenFruit ? _frozenIceMat : _iceMat);
            var block = go.AddComponent<IceBlock>();
            block.Init(cell, appearDelay, frozenFruit);
            Grid.SetIce(cell, true);
            _iceBlocks[cell] = block;
            if (frozenFruit) FreezeFruitAt(cell);
            return block;
        }

        private void FreezeFruitAt(Vector2Int cell)
        {
            for (int i = 0; i < _fruits.Count; i++)
            {
                if (_fruits[i] != null && _fruits[i].Cell == cell)
                {
                    _fruits[i].Freeze();
                    return;
                }
            }
        }

        private void UnfreezeFruitAt(Vector2Int cell)
        {
            for (int i = 0; i < _fruits.Count; i++)
            {
                if (_fruits[i] != null && _fruits[i].IsFrozen && _fruits[i].Cell == cell)
                {
                    _fruits[i].Unfreeze();
                    Debug.Log($"[Ice] ({cell.x}, {cell.y}) 冰封解除，水果可再次收集");
                    return;
                }
            }
        }

        /// <summary>逻辑上立即解除该格冰层并从实体表移除；实体对象按 delay 播放完收缩动画后自行销毁（若冻着水果则解冻）。</summary>
        private bool DestroyIceBlock(Vector2Int cell, float disappearDelay = 0f)
        {
            if (!Grid.IsIce(cell)) return false;
            if (_iceBlocks.TryGetValue(cell, out IceBlock block))
            {
                _iceBlocks.Remove(cell);
                if (block != null) block.BeginDisappear(disappearDelay);
            }
            Grid.SetIce(cell, false);
            UnfreezeFruitAt(cell);
            return true;
        }

        /// <summary>当前冰块实体数量（供测试/调试核对网格冰层与实体是否一致）。</summary>
        public int IceBlockCount => _iceBlocks.Count;

        // ---------- 玩法判定 ----------

        public void OnPlayerEnteredCell(Vector2Int cell, PlayerController player)
        {
            if (!IsPlaying || _defeatPending || player == null || player.IsDead) return;

            CollectFruitAt(cell);
            if (!IsPlaying) return;

            if (Enemies != null)
            {
                foreach (EnemyAI enemy in Enemies)
                {
                    if (enemy != null && enemy.Cell == cell)
                    {
                        OnPlayerCaught(player);
                        return;
                    }
                }
            }
        }

        public void OnEnemyEnteredCell(Vector2Int cell, EnemyAI enemy)
        {
            if (!IsPlaying || _defeatPending || enemy == null) return;
            PlayerController victim = LivePlayerAt(cell);
            if (victim != null) OnPlayerCaught(victim);
        }

        private PlayerController LivePlayerAt(Vector2Int cell)
        {
            for (int i = 0; i < _players.Count; i++)
                if (_players[i] != null && !_players[i].IsDead && _players[i].Cell == cell) return _players[i];
            return null;
        }

        private void CollectFruitAt(Vector2Int cell)
        {
            if (_defeatPending) return;
            for (int i = _fruits.Count - 1; i >= 0; i--)
            {
                if (_fruits[i].Cell != cell || _fruits[i].IsFrozen) continue; // 冰封水果必须先破冰才能吃

                Destroy(_fruits[i].gameObject);
                _fruits.RemoveAt(i);

                int fruitScore = ScoreRules.ScoreForFruit(config);
                Score += fruitScore;
                _events.Publish(new ScoreChangedEvent(Score, fruitScore, true));
                _events.Publish(new FruitCountChangedEvent(RemainingFruits, TotalFruits, true));
                Debug.Log($"[Level] 吃到水果，剩余 {_fruits.Count}");

                if (_fruits.Count == 0)
                {
                    // v11：这一波（这一种水果）吃干净后先生成下一波；没有后续波次才过关
                    if (TrySpawnNextFruitWave())
                    {
                        _events.Publish(new FruitCountChangedEvent(RemainingFruits, TotalFruits, false));
                        Debug.Log($"[Level] 上一种水果已吃干净，生成下一波水果（当前第 {CurrentFruitWave}/{FruitWaveCount} 波）");
                        return;
                    }

                    int bonus = ScoreRules.ClearBonus(config);
                    Score += bonus;
                    _events.Publish(new ScoreChangedEvent(Score, bonus, false));
                    Debug.Log("[Level] 全部波次水果收集完成 —— 过关！");
                    FinishLevel(true);
                }
                return;
            }
        }

        /// <summary>兼容旧同步判负入口（直接结算，不播死亡展示）；真实抓人走 OnPlayerCaught(victim)。</summary>
        public void OnPlayerCaught()
        {
            if (!IsPlaying) return;
            Debug.Log("[Level] 本局判负 —— 失败！");
            FinishLevel(false);
        }

        /// <summary>
        /// 真实抓人：把接触到的存活玩家压扁成扁盘留在原地；敌人**不做额外加速/强制迈步**，
        /// 仍按 Brain 原本节奏自然走过，暂停输入 / 吃水果 / 重复抓人；deathCrushDuration 秒后进入失败结算。
        /// </summary>
        private void OnPlayerCaught(PlayerController victim)
        {
            if (!IsPlaying || _defeatPending || victim == null) return;

            victim.Die();
            for (int p = 0; p < _players.Count; p++)
            {
                PlayerController other = _players[p];
                if (other == null || other.IsDead || ReferenceEquals(other, victim)) continue;
                if (FindTouchingEnemy(other) != null) other.Die();
            }

            _defeatPending = true;
            _defeatCrushRemaining = config != null ? config.deathCrushDuration : 0.45f;
            for (int i = 0; i < _players.Count; i++)
                if (_players[i] != null) _players[i].InputEnabled = false;

            Debug.Log("[Level] 有玩家被敌人踩扁 —— 失败！");
        }

        private void FinishLevel(bool win)
        {
            if (!IsPlaying) return;

            int levelIndex = CurrentLevelIndex;
            int levelBest = ProgressRules.LevelBest(_save, levelIndex);
            bool isNewLevelRecord = false;
            bool unlockedNext = false;
            bool hasNext = ProgressRules.HasNextLevel(levelIndex, config.levels.Length);
            bool allCleared = false;

            // L3.3：过关才记入存档（最高分 / 累计通关数 / 本关最高分 / 解锁下一关），失败不写档
            if (win)
            {
                ProgressRules.ApplyWin(_save, levelIndex, Score, config.levels.Length, out isNewLevelRecord, out unlockedNext);
                levelBest = ProgressRules.LevelBest(_save, levelIndex);
                allCleared = !hasNext;
                if (unlockedNext) Debug.Log($"[Level] 解锁新关卡：第 {levelIndex + 2} 关");
                if (!SaveService.Save(_save)) Debug.LogWarning("[Save] 本局成绩未能写入存档");

                _events.Publish(new SaveDataLoadedEvent(_save.bestScore, _save.clearCount));
                PublishLevelProgress();
            }

            if (!ChangeState(GameState.Result)) return;
            _events.Publish(new LevelFinishedEvent(win, Score, levelBest, isNewLevelRecord, levelIndex, hasNext, allCleared));
        }

        // ---------- 占位资源 ----------

        private void CreateMaterials()
        {
            _floorLightMat = CreateMaterial(new Color(0.80f, 0.92f, 0.97f));
            _floorDarkMat = CreateMaterial(new Color(0.72f, 0.87f, 0.94f));
            _wallMat = CreateMaterial(new Color(0.45f, 0.70f, 0.90f));
            _iceMat = CreateMaterial(new Color(0.55f, 0.90f, 1.00f));
            _frozenIceMat = CreateTranslucentIceMaterial();
            _playerMat = CreateMaterial(new Color(1.00f, 0.82f, 0.25f));
            _player2Mat = CreateMaterial(new Color(0.30f, 0.86f, 0.95f));
            _fruitMat = CreateMaterial(new Color(1.00f, 0.32f, 0.42f));
            _enemyMat = CreateMaterial(new Color(0.55f, 0.26f, 0.86f));
        }

        private static Material CreateMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Sprites/Default");

            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.color = color;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.25f);
            return mat;
        }

        /// <summary>v8：半透明冰壳，让被冻住的水果在冰块里仍看得见（URP Lit 的 Transparent / Alpha 模式）。</summary>
        private static Material CreateTranslucentIceMaterial()
        {
            var mat = CreateMaterial(new Color(0.68f, 0.94f, 1.00f, 0.55f));
            mat.SetFloat("_Surface", 1f); // 0 = Opaque, 1 = Transparent
            mat.SetFloat("_Blend", 2f);   // 2 = Alpha
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
            return mat;
        }

        private static GameObject CreatePrimitive(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;

            // 玩法是纯网格逻辑，不依赖物理碰撞；移除自动加的 Collider 避免误会
            var collider = go.GetComponent<Collider>();
            if (collider != null) Destroy(collider);

            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }
    }
}
