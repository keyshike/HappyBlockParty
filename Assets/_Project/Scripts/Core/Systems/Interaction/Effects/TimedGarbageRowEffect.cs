using UnityEngine;

namespace BlockParty.Core.Systems.Interaction.Effects
{
    /// <summary>
    /// 定时垃圾行生成效果（持续性 + 可更新）
    /// 用于礼物 LV4-8：在持续时间内按速率生成带耐久的垃圾行
    /// </summary>
    public class TimedGarbageRowEffect : GameEffectBase, IUpdatableEffect
    {
        public override string EffectId => $"TimedGarbage_D{_durability}";
        public override string EffectName => $"垃圾行({_durability}消 {_rowsPerSecond}/s {Duration}s)";

        private readonly int _durability;
        private readonly float _rowsPerSecond;
        private readonly int _holesPerRow;
        private float _accumulator;

        /// <param name="durability">垃圾行格子耐久度</param>
        /// <param name="rowsPerSecond">每秒生成行数</param>
        /// <param name="duration">持续时间（秒）</param>
        /// <param name="holesPerRow">每行空洞数</param>
        public TimedGarbageRowEffect(int durability, float rowsPerSecond, float duration, int holesPerRow = 1)
            : base(duration)
        {
            _durability = durability;
            _rowsPerSecond = rowsPerSecond;
            _holesPerRow = holesPerRow;
            _accumulator = 0f;
        }

        public override void Activate(InteractionContext ctx, float decayFactor)
        {
            _accumulator = 0f;
            Debug.Log($"[TimedGarbageRowEffect] Started: {_durability}消 x {_rowsPerSecond}/s for {Duration}s");
        }

        public void UpdateEffect(InteractionContext ctx, float deltaTime)
        {
            _accumulator += deltaTime * _rowsPerSecond;

            while (_accumulator >= 1f)
            {
                _accumulator -= 1f;
                ctx.GridModel.AddGarbageRows(1, _holesPerRow, _durability);

                // 垃圾行从底部插入后，将所有活跃（未锁定）方块上推 1 行
                // 保持方块与已固定格子的相对位置不变，避免方块陷入垃圾行
                var activeBlocks = ctx.BlockSpawner.ActiveBlocks;
                for (int i = 0; i < activeBlocks.Count; i++)
                {
                    if (!activeBlocks[i].IsLocked)
                    {
                        activeBlocks[i].Move(Vector2Int.up);
                    }
                }
            }
        }

        public override void Deactivate(InteractionContext ctx)
        {
            Debug.Log($"[TimedGarbageRowEffect] Ended");
        }
    }
}
