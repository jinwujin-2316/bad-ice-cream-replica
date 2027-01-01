using System.Collections.Generic;
using UnityEngine;

namespace BadIceCream
{
    /// <summary>
    /// 纯数据的网格地图：解析字符地图、坐标换算、可通行判断。
    /// 坐标约定：格子 (col,row)，col 向右增大，row 向下增大（row 越小越靠屏幕上方）。
    /// 世界坐标：棋盘中心在原点，1 格 = 1 个单位，棋盘铺在 XZ 水平面上。
    /// 功能扩展（冰块机制）：地图里的 'B' 不再当永久墙，而是作为「可破坏/可生成的冰层」——
    /// 运行时用 SetIce 增删冰块，IsWalkable 会自动把冰格视为不可通行（玩家、敌人、寻路共用）。
    /// </summary>
    public sealed class LevelGrid
    {
        public const char Wall = '#';
        public const char Ice = 'B';
        public const char Fruit = 'F';
        public const char Player = 'P';
        /// <summary>功能扩展 v7：第二玩家出生点（本地同屏双人 / 将来联机的 2 号槽位；每关最多 1 个）。</summary>
        public const char Player2 = 'Q';
        public const char Enemy = 'E';

        public int Width { get; private set; }
        public int Height { get; private set; }
        public Vector2Int PlayerStart { get; private set; }

        /// <summary>功能扩展 v7：本关是否配了第二玩家出生点 'Q'。</summary>
        public bool HasSecondPlayerStart { get; private set; }

        /// <summary>第二玩家出生点（仅 HasSecondPlayerStart 为 true 时有效）。</summary>
        public Vector2Int SecondPlayerStart { get; private set; }

        /// <summary>全部玩家出生点（按玩家槽位顺序：P 在前、Q 在后）；1 人关只有 1 个。</summary>
        public IReadOnlyList<Vector2Int> PlayerStarts => _playerStarts;

        public List<Vector2Int> FruitCells { get; } = new List<Vector2Int>();
        public List<Vector2Int> EnemyStarts { get; } = new List<Vector2Int>();

        private readonly char[,] _cells;
        private readonly HashSet<Vector2Int> _ice = new HashSet<Vector2Int>();
        private readonly List<Vector2Int> _playerStarts = new List<Vector2Int>();

        public LevelGrid(string[] rows)
        {
            if (rows == null || rows.Length == 0)
                throw new System.ArgumentException("地图为空");

            Height = rows.Length;
            Width = rows[0].Length;
            _cells = new char[Width, Height];
            bool hasPlayer = false;

            for (int row = 0; row < Height; row++)
            {
                if (rows[row].Length != Width)
                    throw new System.ArgumentException($"地图第 {row} 行长度 {rows[row].Length} 与第一行 {Width} 不一致");

                for (int col = 0; col < Width; col++)
                {
                    char ch = rows[row][col];
                    _cells[col, row] = ch;
                    var cell = new Vector2Int(col, row);
                    switch (ch)
                    {
                        case Player: PlayerStart = cell; hasPlayer = true; break;
                        case Player2: HasSecondPlayerStart = true; SecondPlayerStart = cell; break;
                        case Fruit: FruitCells.Add(cell); break;
                        case Enemy: EnemyStarts.Add(cell); break;
                        case Ice: _ice.Add(cell); break;
                    }
                }
            }

            // 玩家槽位顺序固定：P = 槽位 0，Q = 槽位 1（与地图里字符出现顺序无关）
            if (hasPlayer) _playerStarts.Add(PlayerStart);
            if (HasSecondPlayerStart) _playerStarts.Add(SecondPlayerStart);
        }

        public bool InBounds(Vector2Int cell) => cell.x >= 0 && cell.x < Width && cell.y >= 0 && cell.y < Height;

        public char Get(Vector2Int cell) => InBounds(cell) ? _cells[cell.x, cell.y] : Wall;

        /// <summary>地图初始冰块（'B'）以及运行时生成的冰块：不直接暴露集合，避免外部改坏内部状态。</summary>
        public IReadOnlyCollection<Vector2Int> IceCells => _ice;

        /// <summary>当前所有冰块所在格（地图初始 'B' + 玩家生成的冰墙）。</summary>
        public bool IsIce(Vector2Int cell) => _ice.Contains(cell);

        /// <summary>墙或越界（射线/造冰遇到它停止）。</summary>
        public bool IsWall(Vector2Int cell) => !InBounds(cell) || Get(cell) == Wall;

        /// <summary>运行时增删冰块（例如玩家空格造冰/破冰）。越界格忽略。</summary>
        public void SetIce(Vector2Int cell, bool present)
        {
            if (!InBounds(cell)) return;
            if (present) _ice.Add(cell);
            else _ice.Remove(cell);
        }

        /// <summary>墙、冰块（含运行时生成的）、越界都不可通行；水果格和出生点格可通行。</summary>
        public bool IsWalkable(Vector2Int cell) => InBounds(cell) && Get(cell) != Wall && !IsIce(cell);

        /// <summary>格子中心的世界坐标；y 传 0 表示贴地。</summary>
        public Vector3 CellToWorld(Vector2Int cell, float y = 0f)
        {
            float x = cell.x - (Width - 1) * 0.5f;
            float z = (Height - 1) * 0.5f - cell.y;
            return new Vector3(x, y, z);
        }
    }
}
