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
    ///      切关 / 重来 / 回菜单沿用「重载场景」：用静态标记告诉新场景「加载哪一关、直接进哪个状态」。
    ///   6. 功能扩展（冰块机制）：地图 'B' 与玩家空格生成的冰墙都是 IceBlock 实体；规则判定在纯逻辑 IceRules，
    ///      本类负责生成/销毁实体并同步 LevelGrid 的冰层（玩家移动、敌人 BFS 寻路自动把冰当障碍）。
    ///      空格破冰会破坏面前一整路连续冰墙；敌人追击路线被冰墙封死时由 PatrolRules 驱动原地左右/上下巡逻。
    ///   7. 功能扩展 v4（多敌人类型）：敌人由 SO_EnemyConfig 配置（数值/外观/行为类型），
    ///      决策交给 Core/AI 下的 IEnemyBrain 实现（范围追击 / 纯巡逻 / 巡逻+看见冲锋）；
    ///      关卡用 'E'（默认敌人）+ enemySpawns（额外指定类型敌人）混合摆放。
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

        // 玩家与敌人的平面距离小于它就判抓到（0.6 格：刚好在双方身体开始重叠时，又不误伤相邻格 1.0 格）
        private const float CatchDistance = 0.6f;

        // 重载场景时携带的一次性意图：目标关卡下标（-1 = 不指定，用第 1 关）与加载后要进入的状态
        private static int s_pendingLevelIndex = -1;
        private static GameState s_initialState = GameState.MainMenu;

        public static LevelController Instance { get; private set; }

        /// <summary>全局数值配置（玩家/敌人脚本通过它读移速、节奏等）。</summary>
        public SO_GameConfig Config => config;

        /// <summary>事件总线（调试/测试时可直接读流水）。</summary>
        public GameEventBus Events => _events;

        public LevelGrid Grid { get; private set; }
        public PlayerController Player { get; private set; }
        public EnemyAI[] Enemies { get; private set; }

        /// <summary>当前关卡下标（对应 config.levels）。</summary>
        public int CurrentLevelIndex { get; private set; }

        public SO_LevelConfig CurrentLevel => config != null && config.levels != null && CurrentLevelIndex >= 0 && CurrentLevelIndex < config.levels.Length
            ? config.levels[CurrentLevelIndex]
            : null;

        public GameState CurrentState => _fsm.Current;
        public bool IsPlaying => _fsm.Current == GameState.Playing;

        public int TotalFruits { get; private set; }
        public int RemainingFruits => _fruits.Count;

        /// <summary>当前存活的水果实体（测试/调试用；移动水果的 Cell 会随移动更新）。</summary>
        public IReadOnlyList<Fruit> Fruits => _fruits;
        public int Score { get; private set; }

        private readonly List<Fruit> _fruits = new List<Fruit>();
        // 功能扩展（冰块机制）：格子 → 冰块实体；与 LevelGrid 的冰层保持一致
        private readonly Dictionary<Vector2Int, IceBlock> _iceBlocks = new Dictionary<Vector2Int, IceBlock>();
        private readonly GameStateMachine _fsm = new GameStateMachine();
        // 功能扩展 v4：每种敌人类型按配置的 color 缓存一份占位材质
        private readonly Dictionary<SO_EnemyConfig, Material> _enemyMats = new Dictionary<SO_EnemyConfig, Material>();
        // 功能扩展 v6：每种水果类型按配置的 color 缓存一份占位材质
        private readonly Dictionary<SO_FruitConfig, Material> _fruitMats = new Dictionary<SO_FruitConfig, Material>();
        private Transform _entitiesRoot;
        private float _iceActionCooldownTimer;
        private GameEventBus _events;
        private SaveData _save;
        private Material _floorLightMat;
        private Material _floorDarkMat;
        private Material _wallMat;
        private Material _iceMat;
        private Material _playerMat;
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

            TotalFruits = _fruits.Count;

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
            if (_iceActionCooldownTimer > 0f) _iceActionCooldownTimer -= Time.deltaTime;

            // 连续碰撞检查：玩家和敌人相向而行、在同一帧互换格子时，双方都会“到达对方原来的格子”，
            // 只比较格子编号会漏判（看起来就是互相穿过去）。这里每帧按平面距离再查一次，把这种情形补上。
            if (IsPlaying && Player != null && Enemies != null)
            {
                Vector3 playerPos = Player.transform.position;
                foreach (EnemyAI enemy in Enemies)
                {
                    if (enemy == null) continue;
                    Vector3 enemyPos = enemy.transform.position;
                    float dx = playerPos.x - enemyPos.x;
                    float dz = playerPos.z - enemyPos.z;
                    if (dx * dx + dz * dz < CatchDistance * CatchDistance)
                    {
                        OnPlayerCaught();
                        return;
                    }
                }
            }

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

        // ---------- 流程：请求 → 状态机 → 事件 ----------

        private void OnGameRequest(GameRequestEvent request)
        {
            switch (request.Type)
            {
                case GameRequestType.StartGame:
                    if (_fsm.Current == GameState.MainMenu) ChangeState(GameState.LevelSelect);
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
            _events.Publish(new LevelStartedEvent(CurrentLevelIndex, config.levels.Length, config.levels[CurrentLevelIndex].displayName));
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

        /// <summary>状态带来的「非界面」副作用：时间流速与玩家输入开关。</summary>
        private void ApplyStateSideEffects()
        {
            switch (_fsm.Current)
            {
                case GameState.Playing:
                    Time.timeScale = 1f;
                    if (Player != null) Player.InputEnabled = true;
                    break;
                case GameState.Paused:
                    Time.timeScale = 0f;          // 冻结敌人 / 水果浮动 / 补间
                    if (Player != null) Player.InputEnabled = false;
                    break;
                default:
                    Time.timeScale = 1f;
                    if (Player != null) Player.InputEnabled = false;
                    break;
            }
        }

        /// <summary>重来：重载同一关并直接开局。</summary>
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

        /// <summary>重载当前场景：记住「加载哪一关（-1 = 第 1 关 / 不指定）」和「加载后进哪个状态」。</summary>
        private void LoadLevel(int levelIndex, GameState initialState)
        {
            Time.timeScale = 1f;
            s_pendingLevelIndex = levelIndex;
            s_initialState = initialState;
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

            // 实体 1：玩家
            var playerGo = CreatePrimitive(PrimitiveType.Capsule, "Player", entitiesRoot,
                Grid.CellToWorld(Grid.PlayerStart, PlayerY), new Vector3(0.62f, 0.56f, 0.62f), _playerMat);
            Player = playerGo.AddComponent<PlayerController>();
            Player.Init(this, Grid.PlayerStart);

            SO_LevelConfig level = CurrentLevel;

            // 实体 2：水果（功能扩展 v6）
            //   地图字符 'F' → SO_GameConfig.defaultFruit（默认水果类型，如静态水果）
            //   关卡 fruitSpawns 列表 → 指定水果类型（如会移动的水果）
            foreach (Vector2Int cell in Grid.FruitCells)
                SpawnFruit(cell, config.defaultFruit);

            if (level != null && level.fruitSpawns != null)
            {
                foreach (FruitSpawn spawn in level.fruitSpawns)
                {
                    if (spawn == null || spawn.fruit == null) continue;
                    SpawnFruit(new Vector2Int(spawn.x, spawn.y), spawn.fruit);
                }
            }

            // 实体 3：敌人（功能扩展 v4）
            //   地图字符 'E' → SO_GameConfig.defaultEnemy（默认类型）
            //   关卡 enemySpawns 列表 → 指定类型（可在一关里混放多种敌人）
            var enemies = new List<EnemyAI>();
            foreach (Vector2Int cell in Grid.EnemyStarts)
                enemies.Add(SpawnEnemy(cell, config.defaultEnemy));

            if (level != null && level.enemySpawns != null)
            {
                foreach (EnemySpawn spawn in level.enemySpawns)
                {
                    if (spawn == null || spawn.enemy == null) continue;
                    enemies.Add(SpawnEnemy(new Vector2Int(spawn.x, spawn.y), spawn.enemy));
                }
            }
            Enemies = enemies.ToArray();

            // 实体 4：冰块（地图里的 'B' 也生成实体，可被空格破坏；玩家造的冰墙走同一个生成入口）
            var initialIce = new List<Vector2Int>(Grid.IceCells);
            foreach (Vector2Int cell in initialIce) SpawnIceBlock(cell);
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

        // ---------- 水果（功能扩展 v6：配置驱动 / 可移动） ----------

        /// <summary>按水果配置生成一个水果：外观（颜色/大小）与行为（静态/移动、间隔）都来自 SO_FruitConfig。</summary>
        private Fruit SpawnFruit(Vector2Int cell, SO_FruitConfig fruitConfig)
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

        /// <summary>移动水果想走进某格时查询：被其它水果或敌人占着就不能走（墙/冰由 LevelGrid.IsWalkable 挡）。</summary>
        public bool IsBlockedByActorForFruit(Vector2Int cell, Fruit self)
        {
            for (int i = 0; i < _fruits.Count; i++)
                if (_fruits[i] != null && !ReferenceEquals(_fruits[i], self) && _fruits[i].Cell == cell) return true;
            if (Enemies != null)
            {
                foreach (EnemyAI enemy in Enemies)
                    if (enemy != null && enemy.Cell == cell) return true;
            }
            return false;
        }

        /// <summary>水果移动到某格后通知：若玩家在那一格（水果撞上玩家）就被吃掉。</summary>
        public void OnFruitEnteredCell(Vector2Int cell, Fruit fruit)
        {
            if (!IsPlaying || fruit == null) return;
            if (Player != null && Player.Cell == cell) CollectFruitAt(cell);
        }

        // ---------- 冰块机制（功能扩展：空格破冰 / 造冰墙） ----------

        /// <summary>空格键入口：面向方向破冰或造冰墙；带冷却与状态守卫。真正的规则判定在 UseIceAction。</summary>
        public void OnIceActionInput()
        {
            if (!IsPlaying || Player == null || Player.IsMoving) return;
            if (_iceActionCooldownTimer > 0f) return;

            IceActionResult result = UseIceAction(Player.Cell, Player.Facing);
            if (result.Type == IceActionType.None) return;
            _iceActionCooldownTimer = config.iceActionCooldown;
        }

        /// <summary>
        /// 执行一次冰技能（供输入与 PlayMode 测试直接调用，不带冷却）：
        /// 规则由纯逻辑 IceRules.Resolve 决定；这里负责生成/销毁 IceBlock 并同步网格冰层。
        /// </summary>
        public IceActionResult UseIceAction(Vector2Int fromCell, Vector2Int facing)
        {
            if (!IsPlaying) return IceActionResult.Empty;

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
                    int buildIndex = 0;
                    foreach (Vector2Int cell in result.Cells)
                        SpawnIceBlock(cell, buildIndex++ * IceStaggerSeconds);
                    Debug.Log($"[Ice] 生成冰墙 {result.Cells.Count} 格（从 ({result.Cells[0].x}, {result.Cells[0].y}) 起）");
                    break;
            }
            return result;
        }

        /// <summary>某格是否被水果 / 敌人 / 玩家占据（造冰射线遇到它们要停，不能把角色冻进冰里）。</summary>
        private bool IsCellOccupiedByActor(Vector2Int cell)
        {
            if (Player != null && Player.Cell == cell) return true;
            for (int i = 0; i < _fruits.Count; i++)
                if (_fruits[i] != null && _fruits[i].Cell == cell) return true;
            if (Enemies != null)
            {
                foreach (EnemyAI enemy in Enemies)
                    if (enemy != null && enemy.Cell == cell) return true;
            }
            return false;
        }

        private IceBlock SpawnIceBlock(Vector2Int cell, float appearDelay = 0f)
        {
            var go = CreatePrimitive(PrimitiveType.Cube, $"IceBlock_{cell.x}_{cell.y}", _entitiesRoot,
                Grid.CellToWorld(cell, IceY), new Vector3(0.94f, 0.7f, 0.94f), _iceMat);
            var block = go.AddComponent<IceBlock>();
            block.Init(cell, appearDelay);
            Grid.SetIce(cell, true);
            _iceBlocks[cell] = block;
            return block;
        }

        /// <summary>逻辑上立即解除该格冰层并从实体表移除；实体对象按 delay 播放完收缩动画后自行销毁。</summary>
        private bool DestroyIceBlock(Vector2Int cell, float disappearDelay = 0f)
        {
            if (!Grid.IsIce(cell)) return false;
            if (_iceBlocks.TryGetValue(cell, out IceBlock block))
            {
                _iceBlocks.Remove(cell);
                if (block != null) block.BeginDisappear(disappearDelay);
            }
            Grid.SetIce(cell, false);
            return true;
        }

        /// <summary>当前冰块实体数量（供测试/调试核对网格冰层与实体是否一致）。</summary>
        public int IceBlockCount => _iceBlocks.Count;

        // ---------- 玩法判定 ----------

        public void OnPlayerEnteredCell(Vector2Int cell, PlayerController player)
        {
            if (!IsPlaying) return;

            CollectFruitAt(cell);
            if (!IsPlaying) return;

            if (Enemies != null)
            {
                foreach (EnemyAI enemy in Enemies)
                {
                    if (enemy != null && enemy.Cell == cell)
                    {
                        OnPlayerCaught();
                        return;
                    }
                }
            }
        }

        public void OnEnemyEnteredCell(Vector2Int cell, EnemyAI enemy)
        {
            if (!IsPlaying) return;
            if (Player != null && Player.Cell == cell) OnPlayerCaught();
        }

        private void CollectFruitAt(Vector2Int cell)
        {
            for (int i = _fruits.Count - 1; i >= 0; i--)
            {
                if (_fruits[i].Cell != cell) continue;

                Destroy(_fruits[i].gameObject);
                _fruits.RemoveAt(i);

                int fruitScore = ScoreRules.ScoreForFruit(config);
                Score += fruitScore;
                _events.Publish(new ScoreChangedEvent(Score, fruitScore, true));
                _events.Publish(new FruitCountChangedEvent(RemainingFruits, TotalFruits, true));
                Debug.Log($"[Level] 吃到水果，剩余 {_fruits.Count}");

                if (_fruits.Count == 0)
                {
                    int bonus = ScoreRules.ClearBonus(config);
                    Score += bonus;
                    _events.Publish(new ScoreChangedEvent(Score, bonus, false));
                    Debug.Log("[Level] 全部水果收集完成 —— 过关！");
                    FinishLevel(true);
                }
                return;
            }
        }

        public void OnPlayerCaught()
        {
            if (!IsPlaying) return;
            Debug.Log("[Level] 被敌人抓到 —— 失败！");
            FinishLevel(false);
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
            _playerMat = CreateMaterial(new Color(1.00f, 0.82f, 0.25f));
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
