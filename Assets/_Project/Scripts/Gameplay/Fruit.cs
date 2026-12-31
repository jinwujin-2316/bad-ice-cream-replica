using UnityEngine;

namespace BadIceCream
{
    /// <summary>
    /// 水果实体：占位球体，慢慢自转 + 上下浮动，方便在 60° 俯视下看清。
    /// 被吃到时由 LevelController 销毁；格子坐标存在 Cell 上供判定用。
    /// </summary>
    public sealed class Fruit : MonoBehaviour
    {
        public Vector2Int Cell { get; private set; }

        private float _baseY;
        private float _phase;

        public void Init(Vector2Int cell)
        {
            Cell = cell;
            _baseY = transform.position.y;
            _phase = cell.x * 0.7f + cell.y * 0.5f;
        }

        private void Update()
        {
            transform.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
            Vector3 p = transform.position;
            p.y = _baseY + Mathf.Sin(Time.time * 3f + _phase) * 0.06f;
            transform.position = p;
        }
    }
}
