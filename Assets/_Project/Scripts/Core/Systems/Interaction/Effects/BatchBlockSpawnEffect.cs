using UnityEngine;
using BlockParty.Configuration;

namespace BlockParty.Core.Systems.Interaction.Effects
{
    /// <summary>
    /// 批量生成带耐久方块效果（即时）
    /// 用于礼物 LV1-3：一次性生成N个指定耐久的随机方块
    /// </summary>
    public class BatchBlockSpawnEffect : GameEffectBase
    {
        public override string EffectId => $"BatchBlockSpawn_D{_durability}";
        public override string EffectName => $"消方块x{_count}({_durability}消)";
        public override bool IsInstant => true;

        private readonly int _count;
        private readonly int _durability;

        public BatchBlockSpawnEffect(int count, int durability)
            : base(0f)
        {
            _count = count;
            _durability = durability;
        }

        public override void Activate(InteractionContext ctx, float decayFactor)
        {
            var factory = ctx.BlockFactory;
            var spawner = ctx.BlockSpawner;
            string[] shapes = BlockParty.Configuration.BlockConfig.AllShapeIds;

            int spawned = 0;
            for (int i = 0; i < _count; i++)
            {
                string shapeId = shapes[Random.Range(0, shapes.Length)];
                int spawnY = spawner.CurrentViewTopY;
                var block = factory.CreateWithDurability(shapeId, spawnY, _durability);
                if (spawner.SpawnExternalBlock(block) != null)
                {
                    spawned++;
                }
            }

            Debug.Log($"[BatchBlockSpawnEffect] Spawned {spawned}/{_count} blocks with durability {_durability}");
        }
    }
}
