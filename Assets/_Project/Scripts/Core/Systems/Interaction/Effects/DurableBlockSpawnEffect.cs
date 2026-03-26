using UnityEngine;
using BlockParty.Configuration;

namespace BlockParty.Core.Systems.Interaction.Effects
{
    /// <summary>
    /// 单个耐久方块生成效果（即时）
    /// 用于点赞触发：生成1个带指定耐久的随机方块
    /// </summary>
    public class DurableBlockSpawnEffect : GameEffectBase
    {
        public override string EffectId => $"DurableBlockSpawn_D{_durability}";
        public override string EffectName => _durability > 1 ? $"耐久方块({_durability}消)" : "普通方块";
        public override bool IsInstant => true;

        private readonly int _durability;

        public DurableBlockSpawnEffect(int durability)
            : base(0f)
        {
            _durability = durability;
        }

        public override void Activate(InteractionContext ctx, float decayFactor)
        {
            var factory = ctx.BlockFactory;
            var spawner = ctx.BlockSpawner;
            string[] shapes = BlockConfig.AllShapeIds;

            string shapeId = shapes[Random.Range(0, shapes.Length)];
            int spawnY = spawner.CurrentViewTopY;
            var block = factory.CreateWithDurability(shapeId, spawnY, _durability);

            if (spawner.SpawnExternalBlock(block) != null)
            {
                Debug.Log($"[DurableBlockSpawnEffect] Spawned {shapeId} with durability {_durability}");
            }
            else
            {
                Debug.LogWarning($"[DurableBlockSpawnEffect] Failed to spawn block (no space)");
            }
        }
    }
}
