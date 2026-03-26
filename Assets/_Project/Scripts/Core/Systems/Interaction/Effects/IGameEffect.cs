namespace BlockParty.Core.Systems.Interaction.Effects
{
    /// <summary>
    /// 游戏效果接口
    /// 所有互动触发的效果都实现此接口
    /// </summary>
    public interface IGameEffect
    {
        /// <summary>效果唯一标识（同 ID 的效果会叠加衰减）</summary>
        string EffectId { get; }

        /// <summary>效果显示名称</summary>
        string EffectName { get; }

        /// <summary>持续时间（秒），即时效果为 0</summary>
        float Duration { get; }

        /// <summary>是否为即时效果（如炸弹），执行后不需要计时</summary>
        bool IsInstant { get; }

        /// <summary>
        /// 激活效果
        /// </summary>
        /// <param name="ctx">游戏系统上下文</param>
        /// <param name="decayFactor">叠加衰减系数（1.0=首次, 0.7=第二次...）</param>
        void Activate(InteractionContext ctx, float decayFactor);

        /// <summary>
        /// 效果失效（仅持续性效果调用）
        /// 应恢复 Activate 中所做的参数修改
        /// </summary>
        void Deactivate(InteractionContext ctx);
    }

    /// <summary>
    /// 可更新效果接口
    /// 需要每帧执行逻辑的持续性效果（如定时生成垃圾行）应实现此接口
    /// </summary>
    public interface IUpdatableEffect
    {
        /// <summary>
        /// 每帧更新（在 EffectManager.Update 中调用）
        /// </summary>
        void UpdateEffect(InteractionContext ctx, float deltaTime);
    }
}
