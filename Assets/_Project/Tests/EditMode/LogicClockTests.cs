using NUnit.Framework;

namespace BadIceCream.Tests
{
    /// <summary>固定步长逻辑时钟测试（功能扩展 v7）：把渲染帧时间换算成固定 60Hz tick 的规则。</summary>
    public class LogicClockTests
    {
        [Test]
        public void Advance_AccumulatesWholeTicks()
        {
            var clock = new LogicClock(1f / 60f);
            float tick = clock.TickSeconds;

            Assert.AreEqual(0, clock.Advance(tick * 0.4f), "不足一个 tick 不推进");
            Assert.AreEqual(1, clock.Advance(tick * 0.7f), "累积到 ≥1 个 tick 才推进一次");
            Assert.AreEqual(3, clock.Advance(tick * 3f), "一帧可推进多个 tick");
            Assert.AreEqual(0, clock.Tick, "Advance 只返回应执行的步数，不自己改 Tick 编号");
        }

        [Test]
        public void NextTick_ReturnsIncreasingNumbers()
        {
            var clock = new LogicClock(1f / 60f);
            Assert.AreEqual(1, clock.NextTick());
            Assert.AreEqual(2, clock.NextTick());
            Assert.AreEqual(2, clock.Tick);
        }

        [Test]
        public void Advance_ZeroOrNegativeDelta_DoesNothing()
        {
            var clock = new LogicClock(1f / 60f);
            Assert.AreEqual(0, clock.Advance(0f));
            Assert.AreEqual(0, clock.Advance(-1f));
        }

        [Test]
        public void Advance_HugeFrame_CappedAtMaxStepsPerFrame_AndDropsBacklog()
        {
            var clock = new LogicClock(1f / 60f);

            int steps = clock.Advance(10f); // 卡顿 10 秒：不能一次补 600 个 tick
            Assert.AreEqual(LogicClock.MaxStepsPerFrame, steps, "单帧最多补 MaxStepsPerFrame 个 tick");

            Assert.AreEqual(0, clock.Advance(0f), "积压时间应被丢弃，下一帧不会继续追帧");
            Assert.AreEqual(1, clock.Advance(clock.TickSeconds), "丢弃积压后恢复正常：一帧一个 tick");
        }

        [Test]
        public void Reset_ClearsTickAndAccumulator()
        {
            var clock = new LogicClock(1f / 60f);
            clock.Advance(clock.TickSeconds * 2f);
            clock.NextTick();
            clock.Reset();

            Assert.AreEqual(0, clock.Tick);
            Assert.AreEqual(0, clock.Advance(clock.TickSeconds * 0.5f), "Reset 后累加器清零");
        }
    }
}
