using UnityEngine;

namespace BlockParty.Core.Systems.Interaction.Effects
{
    /// <summary>
    /// 效果基类
    /// 提供通用字段和衰减计算
    /// </summary>
    public abstract class GameEffectBase : IGameEffect
    {
        public abstract string EffectId { get; }
        public abstract string EffectName { get; }
        public float Duration { get; }
        public virtual bool IsInstant => false;

        /// <summary>效果强度值（百分比或数值）</summary>
        protected float BaseValue { get; }

        /// <summary>激活时实际应用的调整量（含衰减）</summary>
        protected float AppliedDelta { get; set; }

        protected GameEffectBase(float duration, float baseValue = 0f)
        {
            Duration = duration;
            BaseValue = baseValue;
        }

        public abstract void Activate(InteractionContext ctx, float decayFactor);

        public virtual void Deactivate(InteractionContext ctx)
        {
            // 默认无操作，子类按需覆盖
        }

        /// <summary>
        /// 计算衰减后的实际值
        /// </summary>
        protected float GetDecayedValue(float decayFactor)
        {
            return BaseValue * decayFactor;
        }
    }
}
