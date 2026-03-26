using UnityEngine;
using BlockParty.Configuration;
using BlockParty.Core.Animations;
using BlockParty.Core.Managers;
using BlockParty.Core.Models.Player;
using BlockParty.Core.Views.Player;

namespace BlockParty.Core.Systems.Interaction.Effects
{
    /// <summary>
    /// 带动画的批量生成带耐久方块效果
    /// 用于礼物 LV1-3：播放扔方块动画后生成N个指定耐久的随机方块
    /// </summary>
    public class AnimatedBatchBlockSpawnEffect : GameEffectBase
    {
        public override string EffectId => $"AnimatedBatchBlockSpawn_D{_durability}";
        public override string EffectName => $"动画消方块x{_count}({_durability}消)";
        public override bool IsInstant => false;
        
        private readonly int _count;
        private readonly int _durability;
        private readonly string _senderUserId;
        
        // 依赖组件
        private PlayerManager _playerManager;
        private PlayerAvatarPanel _leftPanel;
        private PlayerAvatarPanel _rightPanel;
        private ThrowAnimation _throwAnimation;
        private MonoBehaviour _coroutineHost; // 用于启动协程的宿主
        
        public AnimatedBatchBlockSpawnEffect(int count, int durability, string senderUserId)
            : base(0.5f)
        {
            _count = count;
            _durability = durability;
            _senderUserId = senderUserId;
        }
        
        /// <summary>
        /// 设置依赖组件（在激活前调用）
        /// </summary>
        public void SetDependencies(
            PlayerManager playerManager,
            PlayerAvatarPanel leftPanel,
            PlayerAvatarPanel rightPanel,
            ThrowAnimation throwAnimation,
            MonoBehaviour coroutineHost)
        {
            _playerManager = playerManager;
            _leftPanel = leftPanel;
            _rightPanel = rightPanel;
            _throwAnimation = throwAnimation;
            _coroutineHost = coroutineHost;
        }
        
        public override void Activate(InteractionContext ctx, float decayFactor)
        {
            if (_coroutineHost != null)
            {
                _coroutineHost.StartCoroutine(AnimateAndSpawn(ctx));
            }
            else
            {
                // fallback：无动画宿主，直接同步生成
                SpawnDirectly(ctx);
            }
        }
        
        private void SpawnDirectly(InteractionContext ctx)
        {
            var factory = ctx.BlockFactory;
            var spawner = ctx.BlockSpawner;
            string[] shapes = BlockConfig.AllShapeIds;
            int spawned = 0;
            
            for (int i = 0; i < _count; i++)
            {
                string shapeId = shapes[Random.Range(0, shapes.Length)];
                int spawnY = spawner.CurrentViewTopY;
                var block = factory.CreateWithDurability(shapeId, spawnY, _durability);
                if (spawner.SpawnExternalBlock(block) != null)
                    spawned++;
            }
            
            Debug.Log($"[AnimatedBatchBlockSpawnEffect] Direct spawned {spawned}/{_count} blocks with durability {_durability}");
        }
        
        private System.Collections.IEnumerator AnimateAndSpawn(InteractionContext ctx)
        {
            var factory = ctx.BlockFactory;
            var spawner = ctx.BlockSpawner;
            string[] shapes = BlockConfig.AllShapeIds;
            
            Vector3 startPosition = GetSenderAvatarPosition();
            Vector3 endPosition = GetGridTargetPosition(spawner.CurrentViewTopY);
            
            int spawned = 0;
            
            for (int i = 0; i < _count; i++)
            {
                // 1. 播放头像投掷动画
                if (_playerManager != null)
                {
                    var player = _playerManager.GetPlayer(_senderUserId);
                    if (player != null)
                    {
                        var panel = player.Side == Side.Left ? _leftPanel : _rightPanel;
                        if (panel != null)
                        {
                            panel.PlayThrowAnimation(_senderUserId);
                        }
                    }
                }
                
                // 2. 播放飞行动画
                string shapeId = shapes[Random.Range(0, shapes.Length)];
                int spawnY = spawner.CurrentViewTopY;
                var blockTemplate = factory.CreateWithDurability(shapeId, spawnY, _durability);
                
                if (_throwAnimation != null)
                {
                    var parms = ThrowAnimation.CreateParabolicThrow(startPosition, endPosition, 0.4f);
                    parms.OnComplete = (finalBlock) =>
                    {
                        if (finalBlock != null && spawner.SpawnExternalBlock(finalBlock) != null)
                        {
                            spawned++;
                        }
                    };
                    
                    _throwAnimation.Play(parms, blockTemplate);
                }
                else
                {
                    if (spawner.SpawnExternalBlock(blockTemplate) != null)
                    {
                        spawned++;
                    }
                }
                
                if (i < _count - 1)
                    yield return new WaitForSeconds(0.1f);
            }
            
            Debug.Log($"[AnimatedBatchBlockSpawnEffect] Spawned {spawned}/{_count} blocks with durability {_durability}");
        }
        
        private Vector3 GetSenderAvatarPosition()
        {
            if (_playerManager == null) return Vector3.zero;
            
            var player = _playerManager.GetPlayer(_senderUserId);
            if (player == null) return Vector3.zero;
            
            float screenWidth = Screen.width;
            float screenHeight = Screen.height;
            float x = player.Side == Side.Left ? screenWidth * 0.1f : screenWidth * 0.9f;
            float y = screenHeight * 0.5f;
            
            return new Vector3(x, y, 0);
        }
        
        private Vector3 GetGridTargetPosition(int spawnY)
        {
            return new Vector3(10, spawnY, 0);
        }
    }
}
