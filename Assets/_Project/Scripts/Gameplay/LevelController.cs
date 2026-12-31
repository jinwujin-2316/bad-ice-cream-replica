using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BadIceCream
{
    /// <summary>
    /// 关卡与流程入口（挂在场景的 "Game" 对象上）：
    ///   1. 校验配置（LevelValidator）：坏配置直接停在错误面板，不静默继续；
    ///   2. 按 SO_LevelConfig 的字符地图，用占位方块拼出地板 / 冰墙 / 冰块；
    ///   3. 生成三个实体：玩家、水果、敌人；
    ///   4. L3.2：流程交给 GameStateMachine（白名单迁移），对外只通过 GameEventBus 通信——
    ///      发布 状态变化 / 得分 / 水果数 / 结算 / 配置错误 事件；订阅 UI 发来的请求事件。
    ///      本类不引用任何界面视图，界面也不引用本类；副作用（时间缩放、输入开关）仍由本类掌控。
    /// </summary>
    public sealed class LevelController : MonoBehaviour
    {
        // L3.1：数值与关卡都外置到 Assets/_Project/Config/ 下的 SO 资产，这里只留序列化引用
        [SerializeField] private SO_GameConfig config = null;

        private const float PlayerY = 0.56f;   // 胶囊半高：贴地
        private const float FruitY = 0.42f;
        private const float EnemyY = 0.42f;

        // 玩家与敌人的平面距离小于它就判抓到（0.6 格：刚好在双方身体开始重叠时，又不误伤相邻格 1.0 格）
        private const float CatchDistance = 0.6f;

        // 重来 = 重载场景；用静态标记告诉新场景「加载后直接开玩，不要回主菜单」
        private static bool s_autoStartOnLoad;

        public static LevelController Instance { get; private set; }

        /// <summary>全局数值配置（玩家/敌人脚本通过它读移速、节奏等）。</summary>
        public SO_GameConfig Config => config;

        /// <summary>事件总线（调试/测试时可直接读流水）。</summary>
        public GameEventBus Events => _events;

        public LevelGrid Grid { get; private set; }
        public PlayerController Player { get; private set; }
        public EnemyAI[] Enemies { get; private set; }

        public GameState CurrentState => _fsm.Current;
        public bool IsPlaying => _fsm.Current == GameState.Playing;

        public int TotalFruits { get; private set; }
        public int RemainingFruits => _fruits.Count;
        public int Score { get; private set; }

        private readonly List<Fruit> _fruits = new List<Fruit>();
        private readonly GameStateMachine _fsm = new GameStateMachine();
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

            // L3.3：启动时读档（失败自动回退默认值），把最高分通过事件交给界面展示
            _save = SaveService.Load();
            _events.Publish(new SaveDataLoadedEvent(_save.bestScore, _save.clearCount));

            // L3.1：先校验配置，任何一条不通过就停在错误界面（Console 同时打 Error），不静默继续
            List<string> errors = LevelValidator.Validate(config);
            if (errors.Count > 0)
            {
                foreach (string error in errors) Debug.LogError("[Config] " + error);
                _events.Publish(new ConfigValidationFailedEvent(errors));
                ChangeState(GameState.Error);
                return;
            }

            Grid = new LevelGrid(config.levels[0].grid);

            CreateMaterials();
            BuildBoard();
            SpawnEntities();

            TotalFruits = _fruits.Count;

            if (s_autoStartOnLoad)
            {
                s_autoStartOnLoad = false;
                EnterPlaying();
            }
            else
            {
                ChangeState(GameState.MainMenu);
            }
        }

        private void OnDestroy()
        {
            if (_events != null) _events.Unsubscribe<GameRequestEvent>(OnGameRequest);
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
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

            // Esc：游玩 ⇄ 暂停。发「请求事件」而不是直接改状态，和按钮走同一条路径
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_fsm.Current == GameState.Playing) _events.Publish(new GameRequestEvent(GameRequestType.Pause, "Esc"));
                else if (_fsm.Current == GameState.Paused) _events.Publish(new GameRequestEvent(GameRequestType.Resume, "Esc"));
                return;
            }

            // 结算后按 R 快速重来
            if (_fsm.Current == GameState.Result && Input.GetKeyDown(KeyCode.R))
                _events.Publish(new GameRequestEvent(GameRequestType.Restart, "R"));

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
                    if (_fsm.Current == GameState.MainMenu) EnterPlaying();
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
                case GameRequestType.Quit:
                    QuitGame();
                    break;
            }
        }

        private void EnterPlaying()
        {
            if (!ChangeState(GameState.Playing)) return;

            // 进入游玩时推一次初始数据：HUD 不读战斗数据，完全靠事件刷新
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

        private void Restart()
        {
            Time.timeScale = 1f;
            s_autoStartOnLoad = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void BackToMainMenu()
        {
            Time.timeScale = 1f;
            s_autoStartOnLoad = false;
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

                    if (ch == LevelGrid.Wall)
                    {
                        CreatePrimitive(PrimitiveType.Cube, $"Wall_{col}_{row}", gridRoot,
                            center + new Vector3(0f, 0.5f, 0f), new Vector3(1f, 1f, 1f), _wallMat);
                    }
                    else if (ch == LevelGrid.Ice)
                    {
                        CreatePrimitive(PrimitiveType.Cube, $"IceBlock_{col}_{row}", gridRoot,
                            center + new Vector3(0f, 0.35f, 0f), new Vector3(0.94f, 0.7f, 0.94f), _iceMat);
                    }
                }
            }
        }

        private void SpawnEntities()
        {
            var entitiesRoot = new GameObject("Entities").transform;
            entitiesRoot.SetParent(transform, false);

            // 实体 1：玩家
            var playerGo = CreatePrimitive(PrimitiveType.Capsule, "Player", entitiesRoot,
                Grid.CellToWorld(Grid.PlayerStart, PlayerY), new Vector3(0.62f, 0.56f, 0.62f), _playerMat);
            Player = playerGo.AddComponent<PlayerController>();
            Player.Init(this, Grid.PlayerStart);

            // 实体 2：水果
            foreach (Vector2Int cell in Grid.FruitCells)
            {
                var fruitGo = CreatePrimitive(PrimitiveType.Sphere, $"Fruit_{cell.x}_{cell.y}", entitiesRoot,
                    Grid.CellToWorld(cell, FruitY), Vector3.one * 0.52f, _fruitMat);
                var fruit = fruitGo.AddComponent<Fruit>();
                fruit.Init(cell);
                _fruits.Add(fruit);
            }

            // 实体 3：敌人
            var enemies = new List<EnemyAI>();
            foreach (Vector2Int cell in Grid.EnemyStarts)
            {
                var enemyGo = CreatePrimitive(PrimitiveType.Cube, "Enemy_" + enemies.Count, entitiesRoot,
                    Grid.CellToWorld(cell, EnemyY), new Vector3(0.8f, 0.8f, 0.8f), _enemyMat);
                enemyGo.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
                var enemy = enemyGo.AddComponent<EnemyAI>();
                enemy.Init(this, cell);
                enemies.Add(enemy);
            }
            Enemies = enemies.ToArray();
        }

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

            // L3.3：过关才记入存档（最高分 / 累计通关数），失败不写档
            bool isNewRecord = false;
            if (win)
            {
                _save.clearCount++;
                if (Score > _save.bestScore)
                {
                    _save.bestScore = Score;
                    isNewRecord = true;
                }
                if (!SaveService.Save(_save)) Debug.LogWarning("[Save] 本局成绩未能写入存档");
            }

            if (!ChangeState(GameState.Result)) return;
            _events.Publish(new LevelFinishedEvent(win, Score, _save.bestScore, isNewRecord));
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
