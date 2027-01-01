namespace BadIceCream
{
    /// <summary>
    /// 固定步长逻辑时钟（功能扩展 v7：输入命令化 + 本地同屏多人，为将来联网预留接口）。
    /// 原理：渲染帧率是不稳定的（60/144/掉帧），游戏规则不能按渲染帧推进，否则：
    ///   1. 不同机器算出来的结果会不一样（无法回放/无法帧同步）；
    ///   2. 联网时「服务器 30Hz、客户端 144Hz」根本对不上号。
    /// 所以把时间切成固定步长（默认 1/60 秒）的 tick：一帧里可能累积出 0 个、1 个或多个 tick，
    /// 规则逻辑只在 tick 上推进；渲染/补间仍按渲染帧插值（只影响观感，不影响规则）。
    /// </summary>
    public sealed class LogicClock
    {
        public const float DefaultTickSeconds = 1f / 60f;

        /// <summary>单个渲染帧最多补多少个 tick（卡顿后不要一次补几百步，避免越补越卡）。</summary>
        public const int MaxStepsPerFrame = 8;

        // 浮点容差：deltaTime 累加与 TickSeconds 比较时允许 1e-5 秒误差，避免「刚好 60fps 却偶尔少跑一个 tick」
        private const float Epsilon = 1e-5f;

        /// <summary>每个 tick 的秒数（固定）。</summary>
        public float TickSeconds { get; }

        /// <summary>已经执行过的 tick 数（每个 tick 开始前由 NextTick 自增；联网时它就是「帧号」）。</summary>
        public int Tick { get; private set; }

        private float _accumulator;

        public LogicClock(float tickSeconds = DefaultTickSeconds)
        {
            TickSeconds = tickSeconds > 0f ? tickSeconds : DefaultTickSeconds;
        }

        /// <summary>把这一帧的真实时间累加进来，返回本帧应执行几个 tick（不改 Tick，Tick 由 NextTick 推进）。</summary>
        public int Advance(float deltaTime)
        {
            if (deltaTime <= 0f) return 0;

            _accumulator += deltaTime;
            int steps = 0;
            while (_accumulator + Epsilon >= TickSeconds && steps < MaxStepsPerFrame)
            {
                _accumulator -= TickSeconds;
                steps++;
            }
            if (_accumulator < 0f) _accumulator = 0f;

            // 极端卡顿：积压超过上限时丢弃剩余时间，避免下一帧继续「追帧」
            if (steps >= MaxStepsPerFrame && _accumulator > TickSeconds)
                _accumulator = 0f;

            return steps;
        }

        /// <summary>推进一个 tick 并返回它的编号（1 起）。</summary>
        public int NextTick()
        {
            Tick++;
            return Tick;
        }

        /// <summary>清空未消费的时间（例如重载关卡后重新计时）。</summary>
        public void Reset()
        {
            _accumulator = 0f;
            Tick = 0;
        }
    }
}
