using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BadIceCream.Tests
{
    /// <summary>事件总线测试：订阅/退订、多订阅者、异常隔离、事件流水（谁发的、发了什么）。</summary>
    public class GameEventBusTests
    {
        [Test]
        public void Publish_ReachesSubscriber_AndCountsPublished()
        {
            var bus = new GameEventBus();
            int received = -1;

            bus.Subscribe<ScoreChangedEvent>(e => received = e.Score);
            bus.Publish(new ScoreChangedEvent(250, 100, true));

            Assert.AreEqual(250, received);
            Assert.AreEqual(1, bus.PublishedCount);
        }

        [Test]
        public void Unsubscribe_StopsDelivery()
        {
            var bus = new GameEventBus();
            int count = 0;
            Action<ScoreChangedEvent> handler = e => count++;

            bus.Subscribe(handler);
            bus.Publish(new ScoreChangedEvent(100, 100, true));
            bus.Unsubscribe(handler);
            bus.Publish(new ScoreChangedEvent(200, 100, true));

            Assert.AreEqual(1, count, "退订后不应再收到事件");
        }

        [Test]
        public void MultipleSubscribers_AllReceive()
        {
            var bus = new GameEventBus();
            var order = new List<int>();

            bus.Subscribe<ScoreChangedEvent>(e => order.Add(1));
            bus.Subscribe<ScoreChangedEvent>(e => order.Add(2));
            bus.Publish(new ScoreChangedEvent(0, 0, false));

            CollectionAssert.AreEqual(new[] { 1, 2 }, order);
        }

        [Test]
        public void Publish_WithoutSubscribers_DoesNotThrow_AndStillCounts()
        {
            var bus = new GameEventBus();
            Assert.DoesNotThrow(() => bus.Publish(new GameRequestEvent(GameRequestType.Pause, "test")));
            Assert.AreEqual(1, bus.PublishedCount);
        }

        [Test]
        public void ThrowingSubscriber_IsIsolated_AndOtherSubscribersStillReceive()
        {
            var bus = new GameEventBus();
            bool healthyReceived = false;

            bus.Subscribe<ScoreChangedEvent>(_ => throw new InvalidOperationException("boom"));
            bus.Subscribe<ScoreChangedEvent>(_ => healthyReceived = true);

            LogAssert.Expect(LogType.Error, new Regex("\\[EventBus\\]"));

            Assert.DoesNotThrow(() => bus.Publish(new ScoreChangedEvent(1, 1, false)));
            Assert.IsTrue(healthyReceived, "一个订阅者抛异常不应影响其它订阅者");
        }

        [Test]
        public void Trace_RecordsEventName_Payload_And_PublishingMethod()
        {
            var bus = new GameEventBus();
            bus.Publish(new ScoreChangedEvent(100, 100, true));

            string trace = bus.DumpRecentTrace(20);

            StringAssert.Contains("ScoreChangedEvent", trace);
            StringAssert.Contains("Score=100", trace);
            StringAssert.Contains("Delta=100", trace);
            StringAssert.Contains("Trace_RecordsEventName_Payload_And_PublishingMethod", trace,
                "流水里应带 [CallerMemberName] 自动填的发布方法名");
        }

        [Test]
        public void Trace_KeepsOnlyRecentEntries()
        {
            var bus = new GameEventBus();
            for (int i = 0; i < 80; i++)
                bus.Publish(new ScoreChangedEvent(i, 1, false));

            string trace = bus.DumpRecentTrace(200);

            StringAssert.Contains("ScoreChangedEvent", trace);
            Assert.AreEqual(80, bus.PublishedCount);
            Assert.IsFalse(trace.Contains("Score=0,"), "最早的流水应已被环形裁剪掉");
            StringAssert.Contains("Score=79", trace);
        }
    }
}
