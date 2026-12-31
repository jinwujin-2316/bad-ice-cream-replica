using System.Collections.Generic;
using UnityEngine;

namespace BadIceCream
{
    /// <summary>
    /// 纯数据的网格地图：解析字符地图、坐标换算、可通行判断。
    /// 坐标约定：格子 (col,row)，col 向右增大，row 向下增大（row 越小越靠屏幕上方）。
    /// 世界坐标：棋盘中心在原点，1 格 = 1 个单位，棋盘铺在 XZ 水平面上。
    /// </summary>
    public sealed class LevelGrid
    {
        public const char Wall = '#';
        public const char Ice = 'B';
        public const char Fruit = 'F';
        public const char Player = 'P';
        public const char Enemy = 'E';

        public int Width { get; private set; }
        public int Height { get; private set; }
        public Vector2Int PlayerStart { get; private set; }
        public List<Vector2Int> FruitCells { get; } = new List<Vector2Int>();
        public List<Vector2Int> EnemyStarts { get; } = new List<Vector2Int>();

        private readonly char[,] _cells;

        public LevelGrid(string[] rows)
        {
            if (rows == null || rows.Length == 0)
                throw new System.ArgumentException("地图为空");

            Height = rows.Length;
            Width = rows[0].Length;
            _cells = new char[Width, Height];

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
                        case Player: PlayerStart = cell; break;
                        case Fruit: FruitCells.Add(cell); break;
                        case Enemy: EnemyStarts.Add(cell); break;
                    }
                }
            }
        }

        public bool InBounds(Vector2Int cell) => cell.x >= 0 && cell.x < Width && cell.y >= 0 && cell.y < Height;

        public char Get(Vector2Int cell) => InBounds(cell) ? _cells[cell.x, cell.y] : Wall;

        /// <summary>墙、冰块、越界都不可通行；水果格和出生点格可通行。</summary>
        public bool IsWalkable(Vector2Int cell) => InBounds(cell) && Get(cell) != Wall && Get(cell) != Ice;

        /// <summary>格子中心的世界坐标；y 传 0 表示贴地。</summary>
        public Vector3 CellToWorld(Vector2Int cell, float y = 0f)
        {
            float x = cell.x - (Width - 1) * 0.5f;
            float z = (Height - 1) * 0.5f - cell.y;
            return new Vector3(x, y, z);
        }
    }
}
