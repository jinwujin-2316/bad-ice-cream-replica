using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BadIceCream
{
    /// <summary>
    /// 关卡与流程入口（挂在场景的 "Game" 对象上）：
    ///   1. 校验配置（LevelValidator）：坏配置直接停在错误面板，不静默继续；
    ///   2. 按 SO_LevelConfig 里的字符地图，用占位方块拼出地板 / 冰墙 / 冰块；
    ///   3. 生成三个实体：玩家、水果、敌人；
    ///   4. 管流程：主菜单 → 游玩 ⇄ 暂停 → 结算（重来 / 返回主菜单）；
    ///   5. 判定吃水果 / 过关 / 被抓，驱动 HUD 与结算界面。
    /// L3.1 起数值与关卡全部来自 ScriptableObject（SO_GameConfig / SO_LevelConfig）；
    /// L3.2 再把这里的流程改成状态机 + 事件总线。
    /// </summary>
    public sealed class LevelController : MonoBehaviour
    {
        public enum Phase { MainMenu, Playing, Paused, Result, Error }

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

        public LevelGrid Grid { get; private set; }
        public PlayerController Player { get; private set; }
        public EnemyAI[] Enemies { get; private set; }

        public Phase CurrentPhase { get; private set; }
        public bool IsPlaying => CurrentPhase == Phase.Playing;

        public int TotalFruits { get; private set; }
        public int RemainingFruits => _fruits.Count;
        public int Score { get; private set; }

        private readonly List<Fruit> _fruits = new List<Fruit>();
        private UIRoot _ui;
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

            _ui = gameObject.AddComponent<UIRoot>();
            _ui.Build(OnStartClicked, OnQuitClicked, OnPauseClicked, OnResumeClicked, OnRestartClicked, OnBackToMenuClicked);

            // L3.1：先校验配置，任何一条不通过就停在错误界面（Console 同时打 Error），不静默继续
            List<string> errors = LevelValidator.Validate(config);
            if (errors.Count > 0)
            {
                CurrentPhase = Phase.Error;
                foreach (string error in errors) Debug.LogError("[Config] " + error);
                _ui.ShowFatalError("配置校验失败", errors);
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
                EnterMainMenu();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            // 连续碰撞检查：玩家和敌人相向而行、在同一帧互换格子时，双方都会“到达对方原来的格子”，
            // 只比较格子编号会漏判（看起来就是互相穿过去）。这里每帧按平面距离再查一次，把这种情形补上。
            if (CurrentPhase == Phase.Playing && Player != null && Enemies != null)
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

            // Esc：游玩 ⇄ 暂停；结算后按 R 快速重来
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (CurrentPhase == Phase.Playing) PauseGame();
                else if (CurrentPhase == Phase.Paused) ResumeGame();
                return;
            }

            if (CurrentPhase == Phase.Result && Input.GetKeyDown(KeyCode.R))
                Restart();
        }

        // ---------- 流程：主菜单 → 游玩 ⇄ 暂停 → 结算 ----------

        private void EnterMainMenu()
        {
            CurrentPhase = Phase.MainMenu;
            Time.timeScale = 1f;
            Player.InputEnabled = false;
            _ui.Hud.Hide();
            _ui.Pause.Hide();
            _ui.Result.Hide();
            _ui.MainMenu.Show();
        }

        private void EnterPlaying()
        {
            CurrentPhase = Phase.Playing;
            Time.timeScale = 1f;
            _ui.MainMenu.Hide();
            _ui.Pause.Hide();
            _ui.Result.Hide();
            _ui.Hud.Show();
            _ui.Hud.SetFruitCount(RemainingFruits, TotalFruits);
            _ui.Hud.SetScore(Score);
            Player.InputEnabled = true;
        }

        private void PauseGame()
        {
            if (CurrentPhase != Phase.Playing) return;
            CurrentPhase = Phase.Paused;
            Time.timeScale = 0f;          // 冻结敌人 / 水果浮动 / 计时
            Player.InputEnabled = false;
            _ui.Pause.Show();
        }

        private void ResumeGame()
        {
            if (CurrentPhase != Phase.Paused) return;
            CurrentPhase = Phase.Playing;
            Time.timeScale = 1f;
            Player.InputEnabled = true;
            _ui.Pause.Hide();
        }

        private void FinishLevel(bool win)
        {
            if (CurrentPhase != Phase.Playing) return;
            CurrentPhase = Phase.Result;
            Time.timeScale = 1f;
            Player.InputEnabled = false;
            _ui.Pause.Hide();
            _ui.Result.Show(win, Score);
        }

        // ---------- 按钮 / 快捷键回调 ----------

        private void OnStartClicked() { if (CurrentPhase == Phase.MainMenu) EnterPlaying(); }

        private void OnQuitClicked() { QuitGame(); }

        private void OnPauseClicked() { PauseGame(); }

        private void OnResumeClicked() { ResumeGame(); }

        private void OnRestartClicked() { Restart(); }

        private void OnBackToMenuClicked() { BackToMainMenu(); }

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
            if (CurrentPhase != Phase.Playing) return;

            CollectFruitAt(cell);
            if (CurrentPhase != Phase.Playing) return;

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
            if (CurrentPhase != Phase.Playing) return;
            if (Player != null && Player.Cell == cell) OnPlayerCaught();
        }

        private void CollectFruitAt(Vector2Int cell)
        {
            for (int i = _fruits.Count - 1; i >= 0; i--)
            {
                if (_fruits[i].Cell != cell) continue;

                Destroy(_fruits[i].gameObject);
                _fruits.RemoveAt(i);

                Score += config.scorePerFruit;
                _ui.Hud.SetScore(Score, true);
                _ui.Hud.SetFruitCount(RemainingFruits, TotalFruits, true);
                Debug.Log($"[Level] 吃到水果，剩余 {_fruits.Count}");

                if (_fruits.Count == 0)
                {
                    Score += config.clearBonus;
                    _ui.Hud.SetScore(Score);
                    Debug.Log("[Level] 全部水果收集完成 —— 过关！");
                    FinishLevel(true);
                }
                return;
            }
        }

        public void OnPlayerCaught()
        {
            if (CurrentPhase != Phase.Playing) return;
            Debug.Log("[Level] 被敌人抓到 —— 失败！");
            FinishLevel(false);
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
