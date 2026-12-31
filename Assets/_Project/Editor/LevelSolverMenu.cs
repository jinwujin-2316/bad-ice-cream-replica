using System.Text;
using UnityEditor;
using UnityEngine;

namespace BadIceCream.EditorTools
{
    /// <summary>
    /// L4.1 编辑器入口：对 SO_GameConfig.levels 里的每一关跑 LevelSolver，把输出指标打到 Console。
    /// 用法：
    ///   · 菜单：Tools > Bad Ice-Cream > 关卡可解性校验
    ///   · 批处理：Unity.exe -batchmode -nographics -quit -projectPath <项目> -executeMethod BadIceCream.EditorTools.LevelSolverMenu.RunAllLevels -logFile Logs/solver.log
    /// </summary>
    public static class LevelSolverMenu
    {
        private const string ConfigPath = "Assets/_Project/Config/SO_GameConfig.asset";

        [MenuItem("Tools/Bad Ice-Cream/关卡可解性校验（输出到 Console）")]
        public static void RunAllLevels()
        {
            SO_GameConfig config = AssetDatabase.LoadAssetAtPath<SO_GameConfig>(ConfigPath);
            if (config == null)
            {
                Debug.LogError("[Solver] 找不到配置资产：" + ConfigPath);
                return;
            }
            if (config.levels == null || config.levels.Length == 0)
            {
                Debug.LogError("[Solver] SO_GameConfig.levels 为空，没有可校验的关卡");
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine("[Solver] === 关卡可解性校验（模型：无敌人 · 冰砖不可通行；输出为理论下界） ===");

            int solvedCount = 0;
            foreach (SO_LevelConfig level in config.levels)
            {
                if (level == null)
                {
                    sb.AppendLine("[Solver] (空引用关卡，已跳过)");
                    continue;
                }

                SolveResult r = LevelSolver.Solve(level);
                if (r.Solved)
                {
                    solvedCount++;
                    sb.AppendLine($"[Solver] {level.levelId}（{level.displayName}）：可解 | 最少步数 {r.Moves} | 搜索状态 {r.StatesExplored} | 耗时 {r.ElapsedMs} ms | 路线 {r.MoveSequence}");
                }
                else
                {
                    sb.AppendLine($"[Solver] {level.levelId}（{level.displayName}）：未解出（{r.Note}） | 搜索状态 {r.StatesExplored} | 耗时 {r.ElapsedMs} ms");
                }
            }

            sb.AppendLine($"[Solver] 合计 {config.levels.Length} 关，可解 {solvedCount} 关。");
            Debug.Log(sb.ToString());
        }
    }
}
