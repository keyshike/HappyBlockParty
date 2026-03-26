using UnityEngine;

namespace BlockParty.Core.Systems.Interaction.Effects
{
    /// <summary>
    /// 炸弹效果（即时）
    /// 在最高堆积区域清除指定范围内的格子
    /// 用于 AI 技能：每消N行自动释放
    /// </summary>
    public class BombEffect : GameEffectBase
    {
        public override string EffectId => "Bomb";
        public override string EffectName => $"炸弹({_radius}x{_radius})";
        public override bool IsInstant => true;

        private readonly int _radius;

        public BombEffect(int radius)
            : base(0f)
        {
            _radius = radius;
        }

        public override void Activate(InteractionContext ctx, float decayFactor)
        {
            var grid = ctx.GridModel;
            if (grid.MaxHeight <= 0) return;

            // 找到最高堆积区域的中心X（最密集的列附近）
            int bestX = 0;
            int bestCount = 0;
            for (int x = 0; x < grid.Width; x++)
            {
                int count = grid.GetColumnOccupiedCount(x);
                if (count > bestCount)
                {
                    bestCount = count;
                    bestX = x;
                }
            }

            // 中心Y取最高高度附近
            int centerY = Mathf.Max(0, grid.MaxHeight - _radius / 2);
            int cleared = grid.ClearArea(bestX, centerY, _radius);

            Debug.Log($"[BombEffect] Cleared {cleared} cells at ({bestX},{centerY}) radius={_radius}");
        }
    }
}
