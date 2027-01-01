namespace BadIceCream
{
    /// <summary>
    /// 输入源接口（功能扩展 v7）：每个玩家槽位持有一个实现。
    ///   · 本地同屏：KeyboardInputSource（按 PlayerKeyMap 读键盘）；
    ///   · 将来联网：NetworkInputSource（从收到的包/队列里取出该玩家的命令）。
    /// 这样「本地双人」和「联网联机」在逻辑层完全一样：都是 每 tick 向每个玩家的输入源要一条命令，
    /// 再交给 PlayerController 执行。
    /// </summary>
    public interface IInputSource
    {
        /// <summary>取该玩家在当前 tick 的操作意图；没有输入时返回 PlayerInputCommand.Idle(tick, playerIndex)。</summary>
        PlayerInputCommand Poll(int tick, int playerIndex);
    }
}
