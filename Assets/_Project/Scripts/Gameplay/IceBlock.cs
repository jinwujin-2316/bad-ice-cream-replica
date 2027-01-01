using UnityEngine;

namespace BadIceCream
{
    /// <summary>
    /// 冰块实体（功能扩展）：地图初始的 'B' 与玩家按空格生成的冰墙共用这个组件。
    /// 格子坐标存在 Cell 上，是否阻挡由 LevelGrid 的冰层统一管理（IsWalkable 会查冰层）。
    /// 功能扩展 v5：生成 / 破坏不再瞬间完成——
    ///   · 生成：可设 AppearDelay（从玩家位置逐格向外 0.1s 一块），延迟后从很小弹到原大小（AppearDuration）；
    ///   · 破坏：BeginDisappear(delay) 先在原地等延迟，再缩小（DisappearDuration）后销毁自己；
    /// 逻辑层的冰层与实体表在调用那一刻立即更新，动画只是表现（不会出现「冰还没出现就能走过去」的漏洞）。
    /// </summary>
    public sealed class IceBlock : MonoBehaviour
    {
        public const float AppearDuration = 0.15f;
        public const float DisappearDuration = 0.12f;

        public Vector2Int Cell { get; private set; }

        /// <summary>生成延迟（秒），即从玩家位置算起的逐格节奏：第 i 格 = i × 0.1s。</summary>
        public float AppearDelay { get; private set; }

        /// <summary>破坏动画开始前的延迟（秒）；未开始破坏时为 -1。</summary>
        public float DisappearDelay { get; private set; } = -1f;

        /// <summary>功能扩展 v8：该冰块是否封住了水果（用半透明冰材质，水果可见但不可吃）。</summary>
        public bool IsFrozenFruit { get; private set; }

        public bool IsDisappearing => _disappearing;

        private Vector3 _baseScale;
        private float _appearWait;
        private float _appearProgress;
        private bool _disappearing;
        private float _disappearWait;
        private float _disappearProgress;

        public void Init(Vector2Int cell, float appearDelay = 0f, bool frozenFruit = false)
        {
            Cell = cell;
            IsFrozenFruit = frozenFruit;
            AppearDelay = Mathf.Max(0f, appearDelay);
            _appearWait = AppearDelay;
            _appearProgress = 0f;
            _baseScale = transform.localScale;
            transform.localScale = _baseScale * 0.01f; // 等待延迟期间几乎不可见，避免提前弹出
        }

        /// <summary>开始破坏：等 delay 秒后收缩并在 DisappearDuration 内销毁自己。</summary>
        public void BeginDisappear(float delay)
        {
            if (_disappearing) return;
            _disappearing = true;
            DisappearDelay = Mathf.Max(0f, delay);
            _disappearWait = DisappearDelay;
            _disappearProgress = 0f;
            _baseScale = transform.localScale;
        }

        private void Update()
        {
            if (_disappearing)
            {
                if (_disappearWait > 0f)
                {
                    _disappearWait -= Time.deltaTime;
                    return;
                }
                _disappearProgress = Mathf.Min(1f, _disappearProgress + Time.deltaTime / DisappearDuration);
                float k = 1f - Mathf.SmoothStep(0f, 1f, _disappearProgress);
                transform.localScale = _baseScale * Mathf.Max(0.01f, k);
                if (_disappearProgress >= 1f) Destroy(gameObject);
                return;
            }

            if (_appearProgress >= 1f) return;

            if (_appearWait > 0f)
            {
                _appearWait -= Time.deltaTime;
                return;
            }
            _appearProgress = Mathf.Min(1f, _appearProgress + Time.deltaTime / AppearDuration);
            float grow = Mathf.Lerp(0.05f, 1f, Mathf.SmoothStep(0f, 1f, _appearProgress));
            transform.localScale = _baseScale * grow;
        }
    }
}
