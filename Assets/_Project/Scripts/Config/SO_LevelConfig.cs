using System;
using UnityEngine;

namespace BadIceCream
{
    /// <summary>一条「额外敌人摆放」（功能扩展 v4）：把指定敌人类型放在指定格子上（坐标 0 起，col=x / row=y）。</summary>
    [Serializable]
    public sealed class EnemySpawn
    {
        [Tooltip("敌人类型资产（EN_ 前缀）")]
        public SO_EnemyConfig enemy = null;

        [Tooltip("列（0 起，与 grid 第 1 个字符对齐）")]
        [Min(0)] public int x = 0;

        [Tooltip("行（0 起，与 grid 第 1 行对齐）")]
        [Min(0)] public int y = 0;
    }

    /// <summary>一条「额外水果摆放」（功能扩展 v6）：把指定水果类型放在指定格子上（坐标 0 起，col=x / row=y）。</summary>
    [Serializable]
    public sealed class FruitSpawn
    {
        [Tooltip("水果类型资产（FR_ 前缀）")]
        public SO_FruitConfig fruit = null;

        [Tooltip("列（0 起，与 grid 第 1 个字符对齐）")]
        [Min(0)] public int x = 0;

        [Tooltip("行（0 起，与 grid 第 1 行对齐）")]
        [Min(0)] public int y = 0;
    }

    /// <summary>
    /// 单个关卡的配置（L3.1 数据外置）：字符地图 + 关卡元信息 + 额外敌人摆放（v4）+ 额外水果摆放（v6）。
    /// 资产位置：Assets/_Project/Config/LV_01.asset 等；启动时由 LevelValidator 校验。
    /// </summary>
    [CreateAssetMenu(fileName = "LV_01", menuName = "Bad Ice-Cream/Level Config")]
    public sealed class SO_LevelConfig : ScriptableObject
    {
        [Tooltip("关卡唯一 ID（用于报错定位与后续存档），例如 LV_01")]
        public string levelId = "LV_01";

        [Tooltip("界面/日志显示名")]
        public string displayName = "第一关";

        [Tooltip("字符地图：. 空地  # 冰墙  B 初始冰块(可破坏)  P 玩家  F 水果  E 默认敌人  （每关恰好 1 个 P、至少 1 个 F、至少 1 个 E）\n每行长度必须一致；最外圈必须是 #")]
        [TextArea(9, 12)]
        public string[] grid = new string[0];

        [Tooltip("设计目标步数（L4 关卡可解性验证用，0 = 未设定）")]
        [Min(0)] public int parSteps = 0;

        [Tooltip("额外敌人摆放（多敌人类型）：字符 'E' 仍表示默认敌人（SO_GameConfig.defaultEnemy）；这里放的敌人必须落在空地 '.' 上且不能重复")]
        public EnemySpawn[] enemySpawns = new EnemySpawn[0];

        [Tooltip("额外水果摆放（多水果类型）：字符 'F' 仍表示默认水果（SO_GameConfig.defaultFruit）；这里放的水果必须落在空地 '.' 上且不能与其它摆放重叠")]
        public FruitSpawn[] fruitSpawns = new FruitSpawn[0];
    }
}
