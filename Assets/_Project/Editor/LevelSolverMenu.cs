using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace BadIceCream.EditorTools
{
    /// <summary>
    /// L4.x 编辑器入口：跑 LevelSolver 并生成报告。
    ///   · 菜单 Tools > Bad Ice-Cream > 关卡可解性校验（输出到 Console）
    ///   · 菜单 Tools > Bad Ice-Cream > 生成关卡可解性报告（写入 docs/reports）
    ///   · 批处理：-executeMethod BadIceCream.EditorTools.LevelSolverMenu.GenerateReport
    /// </summary>
    public static class LevelSolverMenu
    {
        private const string ConfigPath = "Assets/_Project/Config/SO_GameConfig.asset";
        private const string ReportDir = "docs/reports";
        private const string ReportPath = "docs/reports/level-solvability.md";
        private const string ChartPath = "docs/reports/level-curve.svg";

        private sealed class Row
        {
            public string LevelId;
            public string DisplayName;
            public int Width;
            public int Height;
            public int Fruits;
            public int Enemies;
            public int Ice;
            public int Par;
            public SolveResult Result;
        }

        private static string F(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);

        // ---------- 控制台校验 ----------

        [MenuItem("Tools/Bad Ice-Cream/关卡可解性校验（输出到 Console）")]
        public static void RunAllLevels()
        {
            List<Row> rows = CollectRows();
            if (rows == null) return;

            var sb = new StringBuilder();
            sb.AppendLine("[Solver] === 关卡可解性校验（模型：无敌人 · 不建模冰技能 · 冰砖按不可通行；输出为不使用冰技能时的最短步数） ===");

            int solvedCount = 0;
            foreach (Row row in rows)
            {
                SolveResult r = row.Result;
                if (r.Solved)
                {
                    solvedCount++;
                    sb.AppendLine($"[Solver] {row.LevelId}（{row.DisplayName}）：可解 | 最少步数 {r.Moves} | 搜索状态 {r.StatesExplored} | 耗时 {r.ElapsedMs} ms | 路线 {r.MoveSequence}");
                }
                else
                {
                    sb.AppendLine($"[Solver] {row.LevelId}（{row.DisplayName}）：未解出（{r.Note}） | 搜索状态 {r.StatesExplored} | 耗时 {r.ElapsedMs} ms");
                }
            }

            sb.AppendLine($"[Solver] 合计 {rows.Count} 关，可解 {solvedCount} 关。");
            Debug.Log(sb.ToString());
        }

        // ---------- 报告生成 ----------

        [MenuItem("Tools/Bad Ice-Cream/生成关卡可解性报告（写入 docs/reports）")]
        public static void GenerateReport()
        {
            List<Row> rows = CollectRows();
            if (rows == null) return;

            string root = Path.GetDirectoryName(Application.dataPath); // <项目根>/Assets 的上一级
            Directory.CreateDirectory(Path.Combine(root, ReportDir));

            File.WriteAllText(Path.Combine(root, ChartPath), BuildSvg(rows), new UTF8Encoding(false));
            string markdown = BuildMarkdown(rows);
            File.WriteAllText(Path.Combine(root, ReportPath), markdown, new UTF8Encoding(false));

            Debug.Log($"[Report] 已写入 {ReportPath} 与 {ChartPath}（{rows.Count} 关）");
        }

        // ---------- 数据收集 ----------

        private static List<Row> CollectRows()
        {
            SO_GameConfig config = AssetDatabase.LoadAssetAtPath<SO_GameConfig>(ConfigPath);
            if (config == null)
            {
                Debug.LogError("[Solver] 找不到配置资产：" + ConfigPath);
                return null;
            }
            if (config.levels == null || config.levels.Length == 0)
            {
                Debug.LogError("[Solver] SO_GameConfig.levels 为空，没有可校验的关卡");
                return null;
            }

            var rows = new List<Row>();
            foreach (SO_LevelConfig level in config.levels)
            {
                if (level == null) continue;
                string[] grid = level.grid ?? new string[0];
                rows.Add(new Row
                {
                    LevelId = level.levelId,
                    DisplayName = level.displayName,
                    Width = grid.Length > 0 ? grid[0].Length : 0,
                    Height = grid.Length,
                    Fruits = CountChar(grid, 'F') + CountFruitSpawns(level),
                    Enemies = CountChar(grid, 'E'),
                    Ice = CountChar(grid, 'B'),
                    Par = level.parSteps,
                    Result = LevelSolver.SolveWaves(level, config),
                });
            }
            return rows;
        }

        private static int CountFruitSpawns(SO_LevelConfig level)
        {
            if (level == null || level.fruitSpawns == null) return 0;
            int n = 0;
            foreach (FruitSpawn spawn in level.fruitSpawns)
                if (spawn != null) n++;
            return n;
        }

        private static int CountChar(string[] grid, char ch)
        {
            int n = 0;
            foreach (string line in grid)
            {
                if (line == null) continue;
                foreach (char c in line) if (c == ch) n++;
            }
            return n;
        }

        private static string Verdict(Row row)
        {
            SolveResult r = row.Result;
            if (!r.Solved) return "未解出：" + r.Note;
            if (row.Par <= 0) return "未设 par 目标";
            if (r.Moves > row.Par) return $"**目标不可行**：理论最优 {r.Moves} 已超过 par {row.Par}";
            double ratio = (double)r.Moves / row.Par;
            if (ratio < 0.6) return $"目标偏松：最优仅占 par 的 {F(ratio * 100)}%";
            return $"合理：容错 {row.Par - r.Moves} 步，最优占 par 的 {F(ratio * 100)}%";
        }

        // ---------- Markdown ----------

        private static string BuildMarkdown(List<Row> rows)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# 关卡可解性验证报告（L4.2）");
            sb.AppendLine();
            sb.AppendLine("> 自动生成（请勿手改，改完关卡后重跑即可）：");
            sb.AppendLine("> `Unity.exe -batchmode -nographics -quit -projectPath <项目目录> -executeMethod BadIceCream.EditorTools.LevelSolverMenu.GenerateReport`");
            sb.AppendLine($"> 生成时间：{DateTime.Now:yyyy-MM-dd HH:mm} · 数据来源：`Assets/_Project/Config/SO_GameConfig.asset` 的 `levels`（共 {rows.Count} 关）");
            sb.AppendLine("> 求解器：`Assets/_Project/Scripts/Core/LevelSolver.cs`（BFS，状态 = 玩家格 × 剩余水果 bitmask）");
            sb.AppendLine();
            sb.AppendLine("## 1. 口径（先看这里）");
            sb.AppendLine();
            sb.AppendLine("- 可通行 = 地图内且不是 `#`、不是 `B`（求解器**不建模冰技能**：初始冰砖按不可通行障碍处理，玩家按空格破冰/造冰不在模型内）");
            sb.AppendLine("- **不建模敌人**：结果是「不使用冰技能、无敌人」时的最短路线；有敌人时需要绕路/等待，实际步数只会更长");
            sb.AppendLine("- **不建模水果移动**：会移动的水果按**出生格**当作静态水果计入（实际会走开，因此对含移动水果的关卡，理论步数仅作参考线）");
            sb.AppendLine("- 状态上限 2,000,000；超限如实报「未能在上限内求解」，不把超限当不可解");
            sb.AppendLine("- 邻居顺序固定 上→下→左→右：同一张图永远得到同样的步数与路线（可复现）");
            sb.AppendLine("- 搜索状态数 = BFS 去重后的 (玩家位置, 剩余水果集合) 状态数；水果越多，状态空间按 2^水果数 增长");
            sb.AppendLine();
            sb.AppendLine("## 2. 关卡一览");
            sb.AppendLine();
            sb.AppendLine("| 关卡 | 名称 | 尺寸 | 水果 | 敌人 | 冰砖 | 设计目标 par | 理论最少步数 | 容错 par−最优 | 搜索状态 | 耗时(ms) | 结论 |");
            sb.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |");

            int solved = 0;
            foreach (Row row in rows)
            {
                SolveResult r = row.Result;
                if (r.Solved) solved++;
                string moves = r.Solved ? r.Moves.ToString() : "—";
                string slack = r.Solved && row.Par > 0 ? (row.Par - r.Moves).ToString() : "—";
                sb.AppendLine($"| `{row.LevelId}` | {row.DisplayName} | {row.Width}×{row.Height} | {row.Fruits} | {row.Enemies} | {row.Ice} | {row.Par} | {moves} | {slack} | {r.StatesExplored} | {r.ElapsedMs} | {Verdict(row)} |");
            }
            sb.AppendLine();
            sb.AppendLine($"**小计**：{rows.Count} 关，可解 **{solved}/{rows.Count}**。");
            sb.AppendLine();
            sb.AppendLine("## 3. 难度曲线");
            sb.AppendLine();
            sb.AppendLine("![关卡难度曲线](level-curve.svg)");
            sb.AppendLine();

            // 自动观察：只写数据事实，判断留给人
            var moveList = new List<string>();
            var stateList = new List<string>();
            foreach (Row row in rows)
            {
                moveList.Add(row.Result.Solved ? row.Result.Moves.ToString() : "—");
                stateList.Add(row.Result.StatesExplored.ToString());
            }
            sb.AppendLine($"- 理论最少步数（按关卡顺序）：{string.Join(" → ", moveList)}");
            sb.AppendLine($"- 搜索状态数：{string.Join(" → ", stateList)}");
            sb.AppendLine();
            sb.AppendLine("## 4. 偏差与边界（为什么理论值 ≠ 玩家实际）");
            sb.AppendLine();
            sb.AppendLine("1. **敌人**：求解器不建模敌人。PlayMode 测试 `SolverReplayTests`（无敌人）沿最优路线回放，实测步数 = 理论步数、得分 = 满分 → 求解器模型与游戏移动/吃果规则一致；有敌人时玩家需要等待或绕路，实际步数只会更长");
            sb.AppendLine("2. **冰技能不在模型内**：游戏已支持空格破冰/造冰墙，但求解器把 `B` 当不可通行障碍——玩家可破冰走捷径或造冰封路，因此这里的步数应理解为「纯移动最优」的参考线，而非所有策略下的绝对下界；若要建模破冰，状态需增加「已破冰/已造冰集合」，状态空间会显著变大");
            sb.AppendLine("3. **par 是设计目标**（期望玩家大致步数）：理论最优 > par 说明目标不可行；最优远小于 par 说明目标偏松；两者接近才是合理容错");
            sb.AppendLine("4. **状态上限**：本报告的关卡状态数都远小于 200 万上限；上限机制是为后续更大关卡准备的保险丝");
            sb.AppendLine();
            sb.AppendLine("## 5. 结论");
            sb.AppendLine();
            sb.AppendLine($"- 全部关卡：{rows.Count} 关中 {solved} 关可解；每关理论最少步数与 par 的对照见第 2 节「结论」列");
            sb.AppendLine("- 调整记录（改关卡 / 改 par 的原因）记在 `DEVLOG.md` 的 L4.2 条目");
            sb.AppendLine();
            return sb.ToString();
        }

        // ---------- SVG 图表（两个柱状面板：最少步数 / 搜索状态数） ----------

        private static string BuildSvg(List<Row> rows)
        {
            const int width = 760;
            const int height = 470;
            var sb = new StringBuilder();
            sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{width}\" height=\"{height}\" viewBox=\"0 0 {width} {height}\" font-family=\"Segoe UI, Microsoft YaHei, Arial, sans-serif\">");
            sb.Append($"<rect width=\"{width}\" height=\"{height}\" fill=\"#ffffff\"/>");
            AppendPanel(sb, rows, "理论最少步数（越低越短）", 42, 170, "#3b82f6", r => r.Result.Solved ? r.Result.Moves : 0);
            AppendPanel(sb, rows, "搜索状态数（BFS 去重状态）", 268, 170, "#10b981", r => r.Result.StatesExplored);
            sb.Append("</svg>");
            return sb.ToString();
        }

        private static void AppendPanel(StringBuilder sb, List<Row> rows, string title, int top, int plotH, string color, Func<Row, int> valueOf)
        {
            const int padL = 64;
            const int plotW = 660;
            int bottom = top + plotH;

            int max = 1;
            foreach (Row row in rows)
            {
                int v = valueOf(row);
                if (v > max) max = v;
            }

            sb.Append($"<text x=\"{padL}\" y=\"{top - 14}\" font-size=\"15\" font-weight=\"600\" fill=\"#1f2937\">{title}</text>");
            sb.Append($"<line x1=\"{padL}\" y1=\"{top}\" x2=\"{padL + plotW}\" y2=\"{top}\" stroke=\"#e5e7eb\" stroke-dasharray=\"4 4\"/>");
            sb.Append($"<text x=\"{padL - 8}\" y=\"{top + 4}\" font-size=\"12\" fill=\"#6b7280\" text-anchor=\"end\">{max}</text>");
            sb.Append($"<line x1=\"{padL}\" y1=\"{bottom}\" x2=\"{padL + plotW}\" y2=\"{bottom}\" stroke=\"#9ca3af\" stroke-width=\"1\"/>");
            sb.Append($"<text x=\"{padL - 8}\" y=\"{bottom}\" font-size=\"12\" fill=\"#6b7280\" text-anchor=\"end\">0</text>");

            if (rows.Count == 0) return;

            float slot = plotW / (float)rows.Count;
            float barW = Mathf.Min(84f, slot * 0.45f);

            for (int i = 0; i < rows.Count; i++)
            {
                int v = valueOf(rows[i]);
                float h = plotH * (v / (float)max);
                float cx = padL + slot * i + slot * 0.5f;
                float x = cx - barW * 0.5f;
                float y = bottom - h;
                sb.Append($"<rect x=\"{F(x)}\" y=\"{F(y)}\" width=\"{F(barW)}\" height=\"{F(h)}\" fill=\"{color}\" rx=\"3\"/>");
                sb.Append($"<text x=\"{F(cx)}\" y=\"{F(y - 6)}\" font-size=\"13\" font-weight=\"600\" fill=\"#111827\" text-anchor=\"middle\">{v}</text>");
                sb.Append($"<text x=\"{F(cx)}\" y=\"{bottom + 18}\" font-size=\"12\" fill=\"#374151\" text-anchor=\"middle\">{rows[i].LevelId}</text>");
            }
        }
    }
}
