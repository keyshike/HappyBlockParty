using UnityEngine;

namespace BlockParty.Core.Systems.Interaction.Effects
{
    /// <summary>
    /// AI 速度提升效果（持续性）
    /// 降低 AI 操作延迟，可选同时缩短生成间隔
    /// 用于 AI 进化 / AI 终极技能
    /// </summary>
    public class AISpeedBoostEffect : GameEffectBase, IParameterEffect
    {
        public override string EffectId => "AISpeedBoost";
        public override string EffectName => $"AI加速({_speedBoostRatio * 100:F0}%)";

        private readonly float _speedBoostRatio;
        private readonly float _spawnReduction;

        public float SpawnIntervalDelta { get; private set; }
        public float DropIntervalDelta => 0f;

        /// <param name="speedBoostRatio">AI 操作速度提升比例（0.5 = 50%更快）</param>
        /// <param name="spawnReduction">生成间隔缩短比例（0.3 = 缩短30%），0=不影响</param>
        /// <param name="duration">持续时间，0=永久</param>
        public AISpeedBoostEffect(float speedBoostRatio, float spawnReduction = 0f, float duration = 0f)
            : base(duration)
        {
            _speedBoostRatio = speedBoostRatio;
            _spawnReduction = spawnReduction;
        }

        public override bool IsInstant => Duration <= 0f;

        public override void Activate(InteractionContext ctx, float decayFactor)
        {
            // 修改 AI 操作延迟
            if (ctx.AIAutoPlayer != null)
            {
                float factor = 1f / (1f + _speedBoostRatio);
                ctx.AIAutoPlayer.ThinkDelay *= factor;
                ctx.AIAutoPlayer.MoveStepInterval *= factor;
                ctx.AIAutoPlayer.DescendStepInterval *= factor;
            }

            // 修改生成间隔
            if (_spawnReduction > 0f)
            {
                SpawnIntervalDelta = -_spawnReduction;
            }

            Debug.Log($"[AISpeedBoostEffect] AI speed +{_speedBoostRatio * 100:F0}%, spawn reduction {_spawnReduction * 100:F0}%");
        }

        public override void Deactivate(InteractionContext ctx)
        {
            // 恢复 AI 操作延迟
            if (ctx.AIAutoPlayer != null)
            {
                float factor = 1f + _speedBoostRatio;
                ctx.AIAutoPlayer.ThinkDelay *= factor;
                ctx.AIAutoPlayer.MoveStepInterval *= factor;
                ctx.AIAutoPlayer.DescendStepInterval *= factor;
            }

            SpawnIntervalDelta = 0f;
        }
    }
}
