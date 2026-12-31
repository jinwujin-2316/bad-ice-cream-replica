using UnityEngine;

namespace BadIceCream
{
    /// <summary>
    /// 冰块实体（功能扩展）：地图初始的 'B' 与玩家按空格生成的冰墙共用这个组件。
    /// 格子坐标存在 Cell 上，是否阻挡由 LevelGrid 的冰层统一管理（IsWalkable 会查冰层）；
    /// 被破坏时由 LevelController 销毁本对象并同步清掉冰层。生成时有一个 0.15s 的弹出动画。
    /// </summary>
    public sealed class IceBlock : MonoBehaviour
    {
        public Vector2Int Cell { get; private set; }

        private Vector3 _baseScale;
        private float _spawnProgress;

        public void Init(Vector2Int cell)
        {
            Cell = cell;
            _baseScale = transform.localScale;
            _spawnProgress = 0f;
            transform.localScale = _baseScale * 0.2f;
        }

        private void Update()
        {
            if (_spawnProgress >= 1f) return;
            _spawnProgress = Mathf.Min(1f, _spawnProgress + Time.deltaTime / 0.15f);
            float k = Mathf.SmoothStep(0.2f, 1f, _spawnProgress);
            transform.localScale = _baseScale * k;
        }
    }
}
