using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BadIceCream
{
    /// <summary>
    /// 关卡入口（挂在本场景的 "Game" 对象上）：
    ///   1. 读写死的地图字符串，用占位方块拼出地板 / 冰墙 / 冰块；
    ///   2. 生成三个实体：玩家、水果、敌人；
    ///   3. 判定吃水果 / 过关 / 被抓，驱动 HUD 显示得分与结算横幅，结算后按 R 重开。
    /// 后续：L2 加主菜单与暂停；L3.1 地图与数值挪到 ScriptableObject；L3.2 换成状态机 + 事件总线。
    /// </summary>
    public sealed class LevelController : MonoBehaviour
    {
        // 13 x 9：# 冰墙  B 可破坏冰砖（暂按障碍处理）  P 玩家  F 水果  E 敌人  . 空地
        private static readonly string[] DefaultMap =
        {
            "#############",
            "#P.........F#",
            "#..##..#....#",
            "#..#B..#.F..#",
            "#..#...#....#",
            "#......#..E.#",
            "#..###.#....#",
            "#F.....#....#",
            "#############",
        };

        private const float PlayerY = 0.56f;   // 胶囊半高：贴地
        private const float FruitY = 0.42f;
        private const float EnemyY = 0.42f;

        private const int ScorePerFruit = 100;
        private const int ClearBonus = 200;

        public static LevelController Instance { get; private set; }

        public LevelGrid Grid { get; private set; }
        public PlayerController Player { get; private set; }
        public EnemyAI[] Enemies { get; private set; }
        public HudController Hud { get; private set; }

        public int TotalFruits { get; private set; }
        public int RemainingFruits => _fruits.Count;
        public int Score { get; private set; }
        public bool IsFinished { get; private set; }

        private readonly List<Fruit> _fruits = new List<Fruit>();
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
            Grid = new LevelGrid(DefaultMap);
            Hud = gameObject.AddComponent<HudController>();
            CreateMaterials();
            BuildBoard();
            SpawnEntities();

            TotalFruits = _fruits.Count;
            Hud.SetFruitCount(RemainingFruits, TotalFruits);
            Hud.SetScore(Score);
        }

        private void Update()
        {
            // L1.3：结算后按 R 重开。直接重载当前场景，所有状态自然回到初始值。
            if (IsFinished && Input.GetKeyDown(KeyCode.R))
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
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

        // ---------- 玩法判定（L1 只打日志） ----------

        public void OnPlayerEnteredCell(Vector2Int cell, PlayerController player)
        {
            if (IsFinished) return;

            CollectFruitAt(cell);
            if (IsFinished) return;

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
            if (IsFinished) return;
            if (Player != null && Player.Cell == cell) OnPlayerCaught();
        }

        private void CollectFruitAt(Vector2Int cell)
        {
            for (int i = _fruits.Count - 1; i >= 0; i--)
            {
                if (_fruits[i].Cell != cell) continue;

                Destroy(_fruits[i].gameObject);
                _fruits.RemoveAt(i);

                Score += ScorePerFruit;
                Hud.SetScore(Score, true);
                Hud.SetFruitCount(RemainingFruits, TotalFruits, true);
                Debug.Log($"[Level] 吃到水果，剩余 {_fruits.Count}");

                if (_fruits.Count == 0)
                {
                    IsFinished = true;
                    Player.InputEnabled = false;
                    Score += ClearBonus;
                    Hud.SetScore(Score);
                    Hud.ShowBanner("过关！");
                    Debug.Log("[Level] 全部水果收集完成 —— 过关！");
                }
                return;
            }
        }

        public void OnPlayerCaught()
        {
            if (IsFinished) return;
            IsFinished = true;
            Player.InputEnabled = false;
            Hud.ShowBanner("被抓住了！");
            Debug.Log("[Level] 被敌人抓到 —— 失败！");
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
