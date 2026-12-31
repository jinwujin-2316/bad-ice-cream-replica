using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;

namespace BadIceCream
{
    /// <summary>
    /// 事件总线（L3.2）：逻辑层发布、UI 订阅；UI 的按钮请求也以事件形式进来——UI 不直接碰任何战斗数据，也不认识 LevelController。
    /// 调试：每次 Publish 记录一条流水（时间 + 事件名 + 载荷 + 发布方法名），保留最近 50 条，DumpRecentTrace() 可打印，
    /// 解决「事件总线会不会导致调试困难 / 怎么定位谁发的事件」：看流水就知道谁在什么时间发了什么。
    /// 约定：订阅方必须在销毁时 Unsubscribe（UIRoot 与 LevelController 都在 OnDestroy 里退订），否则重载场景后会重复触发。
    /// </summary>
    public sealed class GameEventBus
    {
        private const int TraceCapacity = 50;

        private readonly Dictionary<Type, Delegate> _handlers = new Dictionary<Type, Delegate>();
        private readonly Queue<string> _trace = new Queue<string>();

        /// <summary>累计发布过的事件数（调试/测试用）。</summary>
        public int PublishedCount { get; private set; }

        public void Subscribe<T>(Action<T> handler) where T : struct
        {
            Type type = typeof(T);
            _handlers.TryGetValue(type, out Delegate existing);
            _handlers[type] = Delegate.Combine(existing, handler);
        }

        public void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            Type type = typeof(T);
            if (!_handlers.TryGetValue(type, out Delegate existing)) return;

            Delegate left = Delegate.Remove(existing, handler);
            if (left == null) _handlers.Remove(type);
            else _handlers[type] = left;
        }

        /// <summary>
        /// 发布事件。caller 由编译器自动填成「调用 Publish 的方法名」，写进事件流水，方便定位来源。
        /// 单个订阅者抛异常不会影响其它订阅者（逐个 try/catch 并打 LogError）。
        /// </summary>
        public void Publish<T>(T evt, [CallerMemberName] string caller = "") where T : struct
        {
            PublishedCount++;
            Type type = typeof(T);
            RecordTrace(type, evt, caller);

            if (!_handlers.TryGetValue(type, out Delegate handlers)) return;

            foreach (Delegate handler in handlers.GetInvocationList())
            {
                try
                {
                    ((Action<T>)handler)(evt);
                }
                catch (Exception ex)
                {
                    UnityEngine.Debug.LogError($"[EventBus] 处理 {type.Name} 的订阅者抛出异常（发布自 {caller}）：{ex}");
                }
            }
        }

        /// <summary>打印最近 count 条事件流水（时间 / 事件 / 载荷 / 发布方法）。调试用，可接到快捷键或 Console。</summary>
        public string DumpRecentTrace(int count = 20)
        {
            if (_trace.Count == 0) return "（暂无事件流水）";

            string[] all = _trace.ToArray();
            int start = Math.Max(0, all.Length - Math.Max(1, count));

            var sb = new StringBuilder();
            sb.Append("最近 ").Append(all.Length - start).Append(" 条事件（共发布 ").Append(PublishedCount).Append(" 条）：");
            for (int i = start; i < all.Length; i++)
            {
                sb.Append('\n').Append(all[i]);
            }
            return sb.ToString();
        }

        private void RecordTrace(Type type, object evt, string caller)
        {
            string payload = Describe(type, evt);
            string line = $"[{UnityEngine.Time.realtimeSinceStartup:F2}s] {type.Name}";
            if (payload.Length > 0) line += " " + payload;
            line += "  ← " + caller;

            _trace.Enqueue(line);
            while (_trace.Count > TraceCapacity) _trace.Dequeue();
        }

        private static string Describe(Type type, object evt)
        {
            FieldInfo[] fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance);
            if (fields.Length == 0) return string.Empty;

            var sb = new StringBuilder("{");
            for (int i = 0; i < fields.Length; i++)
            {
                if (i > 0) sb.Append(", ");
                object value = fields[i].GetValue(evt);
                sb.Append(fields[i].Name).Append('=');
                if (value == null) sb.Append("null");
                else if (value is string s) sb.Append('\'').Append(s).Append('\'');
                else if (value is ICollection collection) sb.Append('<').Append(collection.Count).Append(" 项>");
                else sb.Append(value);
            }
            sb.Append('}');
            return sb.ToString();
        }
    }
}
