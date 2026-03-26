using System;
using System.Collections.Generic;
using UnityEngine;
using BlockParty.Core.Models.Block;
using BlockParty.Core.Systems.Collision;
using BlockParty.Configuration;
using BlockParty.Infrastructure.Events;

namespace BlockParty.Core.Systems.Spawn
{
    /// <summary>
    /// 方块生成器
    /// 管理方块的生成时机和活跃方块列表
    /// </summary>
    public class BlockSpawner
    {
        private readonly BlockFactory _factory;
        private readonly CollisionDetector _collisionDetector;
        private readonly GameConfig _config;
        private readonly EventDispatcher _events;

        // 活跃方块列表（当前在下落的方块）
        private readonly List<BlockInstance> _activeBlocks = new();

        // 生成计时器
        private float _spawnTimer;

        // 当前生成间隔（受难度和互动效果影响）
        private float _currentSpawnInterval;

        // 当前可视区域顶部Y坐标
        private int _currentViewTopY;

        /// <summary>当前可视区域顶部Y坐标（供外部效果获取生成位置）</summary>
        public int CurrentViewTopY => _currentViewTopY;

        /// <summary>
        /// 活跃方块只读列表
        /// </summary>
        public IReadOnlyList<BlockInstance> ActiveBlocks => _activeBlocks;

        /// <summary>
        /// 活跃方块数量
        /// </summary>
        public int ActiveBlockCount => _activeBlocks.Count;

        /// <summary>
        /// 当前生成间隔
        /// </summary>
        public float CurrentSpawnInterval => _currentSpawnInterval;

        /// <summary>
        /// 生成计时器当前值
        /// </summary>
        public float SpawnTimer => _spawnTimer;

        /// <summary>
        /// 方块生成事件
        /// </summary>
        public event Action<BlockInstance> OnBlockSpawned;

        /// <summary>
        /// 生成被阻塞事件（游戏结束条件）
        /// </summary>
        public event Action OnSpawnBlocked;

        public BlockSpawner(BlockFactory factory, CollisionDetector collisionDetector, GameConfig config)
        {
            _factory = factory;
            _collisionDetector = collisionDetector;
            _config = config;
            _events = EventDispatcher.Instance;
            _currentSpawnInterval = config.BlockGeneration.TSpawnDefault;
            _spawnTimer = 0f;
            _currentViewTopY = config.Grid.VisibleRows;
        }

        /// <summary>
        /// 更新生成计时器
        /// </summary>
        public void Update(float deltaTime)
        {
            // 如果活跃方块未达上限，倒计时生成
            if (_activeBlocks.Count < _config.BlockGeneration.MaxActiveBlocks)
            {
                _spawnTimer += deltaTime;
                if (_spawnTimer >= _currentSpawnInterval)
                {
                    SpawnBlock();
                    _spawnTimer = 0f;
                }
            }
        }

        /// <summary>
        /// 生成一个新方块
        /// </summary>
        public BlockInstance SpawnBlock()
        {
            int spawnY = _currentViewTopY;
            var block = _factory.CreateNext(spawnY);

            // 检查生成位置是否被网格固定格子阻塞（真正的 Game Over）
            if (_collisionDetector.IsSpawnBlocked(block))
            {
                OnSpawnBlocked?.Invoke();
                return null;
            }

            // 如果与活跃方块重叠，先水平找空位，再往上抬
            if (!_collisionDetector.IsValidPosition(block))
            {
                if (!TryFindSpawnPosition(block))
                {
                    // 超过搜索上限仍无空位，放弃本次生成，等下轮重试
                    return null;
                }
            }

            _activeBlocks.Add(block);

            // 发布事件
            _events.Publish(GameEventType.BlockSpawned, new BlockSpawnedEventData
            {
                BlockId = block.Id,
                ShapeId = block.ShapeId,
                Position = block.Position
            });

            OnBlockSpawned?.Invoke(block);

            return block;
        }

        /// <summary>
        /// 尝试为方块寻找无碰撞的生成位置（仅水平平移，不向上抬）
        /// 找不到则放弃本次生成，保证方块密度不超出可视区域
        /// </summary>
        private bool TryFindSpawnPosition(BlockInstance block)
        {
            return TryFindHorizontalPosition(block, block.Position.y);
        }

        /// <summary>
        /// 在指定Y坐标处水平搜索无碰撞位置
        /// </summary>
        private bool TryFindHorizontalPosition(BlockInstance block, int y)
        {
            int originalX = block.Position.x;
            int width = _config.Grid.Width;

            // 先检查原始位置
            block.Position = new UnityEngine.Vector2Int(originalX, y);
            if (_collisionDetector.IsValidPosition(block))
                return true;

            // 获取该形状在rotation=0时的X合法范围
            var cells = BlockParty.Configuration.BlockConfig.GetCells(block.ShapeId, 0);
            int minCellX = int.MaxValue, maxCellX = int.MinValue;
            foreach (var c in cells)
            {
                if (c.x < minCellX) minCellX = c.x;
                if (c.x > maxCellX) maxCellX = c.x;
            }
            int xMin = -minCellX;
            int xMax = width - 1 - maxCellX;

            // 从原始X向两侧交替搜索
            for (int dx = 1; dx <= xMax - xMin; dx++)
            {
                int rightX = originalX + dx;
                if (rightX <= xMax)
                {
                    block.Position = new UnityEngine.Vector2Int(rightX, y);
                    if (_collisionDetector.IsValidPosition(block))
                        return true;
                }

                int leftX = originalX - dx;
                if (leftX >= xMin)
                {
                    block.Position = new UnityEngine.Vector2Int(leftX, y);
                    if (_collisionDetector.IsValidPosition(block))
                        return true;
                }
            }

            // 水平方向无空位，恢复原始位置
            block.Position = new UnityEngine.Vector2Int(originalX, y);
            return false;
        }

        /// <summary>
        /// 尝试为外部方块寻找位置：先水平搜索，失败后逐层向上搜索
        /// 最多向上搜索 maxUpwardLayers 层
        /// </summary>
        private bool TryFindSpawnPositionWithUpward(BlockInstance block, int maxUpwardLayers = 20)
        {
            int originalX = block.Position.x;
            int originalY = block.Position.y;

            // 先在原始Y层水平搜索
            if (TryFindHorizontalPosition(block, originalY))
                return true;

            // 水平搜索失败，逐层向上尝试
            for (int dy = 1; dy <= maxUpwardLayers; dy++)
            {
                int tryY = originalY + dy;
                if (TryFindHorizontalPosition(block, tryY))
                    return true;
            }

            // 所有层都找不到，恢复原始位置
            block.Position = new UnityEngine.Vector2Int(originalX, originalY);
            return false;
        }

        /// <summary>
        /// 立即生成一个方块（不走计时器）
        /// </summary>
        public BlockInstance SpawnImmediate()
        {
            return SpawnBlock();
        }

        /// <summary>
        /// 生成一个预创建的外部方块（由互动效果调用）
        /// 执行碰撞检测后加入活跃列表
        /// </summary>
        public BlockInstance SpawnExternalBlock(BlockInstance block)
        {
            if (block == null) return null;

            // 外部方块使用支持向上搜索的位置查找
            if (!_collisionDetector.IsValidPosition(block))
            {
                if (!TryFindSpawnPositionWithUpward(block))
                {
                    return null;
                }
            }

            _activeBlocks.Add(block);

            _events.Publish(GameEventType.BlockSpawned, new BlockSpawnedEventData
            {
                BlockId = block.Id,
                ShapeId = block.ShapeId,
                Position = block.Position
            });

            OnBlockSpawned?.Invoke(block);

            return block;
        }

        /// <summary>
        /// 从活跃列表中移除方块（方块锁定后调用）
        /// </summary>
        public void RemoveBlock(BlockInstance block)
        {
            _activeBlocks.Remove(block);
        }

        /// <summary>
        /// 更新可视区域顶部Y坐标
        /// </summary>
        public void UpdateViewTop(int viewTopY)
        {
            _currentViewTopY = viewTopY;
        }

        /// <summary>
        /// 设置生成间隔（受难度和效果影响）
        /// </summary>
        public void SetSpawnInterval(float interval)
        {
            _currentSpawnInterval = Mathf.Clamp(
                interval,
                _config.BlockGeneration.TSpawnMin,
                _config.BlockGeneration.TSpawnMax
            );
        }

        /// <summary>
        /// 获取预览方块列表
        /// </summary>
        public string[] GetPreviewShapes()
        {
            return _factory.PreviewShapes;
        }

        /// <summary>
        /// 重置生成器
        /// </summary>
        public void Reset()
        {
            _activeBlocks.Clear();
            _spawnTimer = 0f;
            _currentSpawnInterval = _config.BlockGeneration.TSpawnDefault;
            _factory.Reset();
        }

        /// <summary>
        /// 重置生成计时器
        /// </summary>
        public void ResetSpawnTimer()
        {
            _spawnTimer = 0f;
        }
    }
}
