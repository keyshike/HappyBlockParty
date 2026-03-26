using System;
using UnityEngine;
using BlockParty.Core.Models.Block;
using BlockParty.Core.Models.Grid;
using BlockParty.Core.Systems.Collision;
using BlockParty.Configuration;
using BlockParty.Infrastructure.Events;

namespace BlockParty.Core.Presenters
{
    /// <summary>
    /// 方块控制器
    /// 管理单个方块的下落、移动、旋转、锁定逻辑
    /// </summary>
    public class BlockPresenter
    {
        private readonly GridModel _gridModel;
        private readonly CollisionDetector _collision;
        private readonly WallKickSystem _wallKick;
        private readonly GameConfig _config;
        private readonly EventDispatcher _events;

        // 当前下落速度（受难度和效果影响）
        private float _currentDropInterval;

        /// <summary>
        /// 方块锁定事件
        /// </summary>
        public event Action<BlockInstance> OnBlockLocked;

        public BlockPresenter(GridModel gridModel, CollisionDetector collision,
            WallKickSystem wallKick, GameConfig config)
        {
            _gridModel = gridModel;
            _collision = collision;
            _wallKick = wallKick;
            _config = config;
            _events = EventDispatcher.Instance;
            _currentDropInterval = config.BlockGeneration.TDropDefault;
        }

        /// <summary>
        /// 更新方块的下落逻辑
        /// </summary>
        public void UpdateBlock(BlockInstance block, float deltaTime)
        {
            if (block == null || block.IsLocked) return;

            // 检查是否触地
            bool grounded = _collision.IsGrounded(block);

            if (grounded)
            {
                block.IsGrounded = true;
                // 锁定延迟计时
                block.LockDelayTimer += deltaTime;
                if (block.LockDelayTimer >= _config.BlockGeneration.LockDelay)
                {
                    LockBlock(block);
                }
            }
            else
            {
                block.IsGrounded = false;
                block.LockDelayTimer = 0f;

                // 所有方块使用相同基础下落速度
                // SoftDropMultiplier 仅在玩家主动软降时由 InputManager 触发
                float dropInterval = _currentDropInterval;
                block.DropTimer += deltaTime;
                if (block.DropTimer >= dropInterval)
                {
                    // 下移一格
                    MoveDown(block);
                    block.ResetDropTimer();
                }
            }
        }

        /// <summary>
        /// 左移方块
        /// </summary>
        public bool MoveLeft(BlockInstance block)
        {
            if (block == null || block.IsLocked) return false;
            if (!_collision.CanMoveLeft(block)) return false;

            var oldPos = block.Position;
            block.Move(Vector2Int.left);

            // 如果触地后移动了，重置锁定延迟
            if (block.IsGrounded)
            {
                block.ResetLockDelayTimer();
            }

            _events.Publish(GameEventType.BlockMoved, new BlockMovedEventData
            {
                BlockId = block.Id,
                OldPosition = oldPos,
                NewPosition = block.Position
            });

            return true;
        }

        /// <summary>
        /// 右移方块
        /// </summary>
        public bool MoveRight(BlockInstance block)
        {
            if (block == null || block.IsLocked) return false;
            if (!_collision.CanMoveRight(block)) return false;

            var oldPos = block.Position;
            block.Move(Vector2Int.right);

            if (block.IsGrounded)
            {
                block.ResetLockDelayTimer();
            }

            _events.Publish(GameEventType.BlockMoved, new BlockMovedEventData
            {
                BlockId = block.Id,
                OldPosition = oldPos,
                NewPosition = block.Position
            });

            return true;
        }

        /// <summary>
        /// 下移方块
        /// </summary>
        public bool MoveDown(BlockInstance block)
        {
            if (block == null || block.IsLocked) return false;
            if (!_collision.CanMoveDown(block)) return false;

            var oldPos = block.Position;
            block.Move(Vector2Int.down);

            _events.Publish(GameEventType.BlockMoved, new BlockMovedEventData
            {
                BlockId = block.Id,
                OldPosition = oldPos,
                NewPosition = block.Position
            });

            return true;
        }

        /// <summary>
        /// 软降（加速下落）
        /// </summary>
        public bool SoftDrop(BlockInstance block)
        {
            return MoveDown(block);
        }

        /// <summary>
        /// 硬降（直接落到底部并锁定）
        /// </summary>
        public void HardDrop(BlockInstance block)
        {
            if (block == null || block.IsLocked) return;

            var oldPos = block.Position;
            int targetY = _collision.CalculateHardDropY(block);
            block.Position = new Vector2Int(block.Position.x, targetY);

            _events.Publish(GameEventType.BlockHardDropped, new BlockMovedEventData
            {
                BlockId = block.Id,
                OldPosition = oldPos,
                NewPosition = block.Position
            });

            // 硬降后立即锁定
            LockBlock(block);
        }

        // ===== AI 专用方法（仅检查固定网格碰撞，忽略其他活跃方块）=====

        /// <summary>
        /// AI专用左移（只检查固定网格）
        /// </summary>
        public bool MoveLeftGridOnly(BlockInstance block)
        {
            if (block == null || block.IsLocked) return false;
            if (!_collision.CanMoveGridOnly(block, Vector2Int.left)) return false;

            var oldPos = block.Position;
            block.Move(Vector2Int.left);

            _events.Publish(GameEventType.BlockMoved, new BlockMovedEventData
            {
                BlockId = block.Id,
                OldPosition = oldPos,
                NewPosition = block.Position
            });
            return true;
        }

        /// <summary>
        /// AI专用右移（只检查固定网格）
        /// </summary>
        public bool MoveRightGridOnly(BlockInstance block)
        {
            if (block == null || block.IsLocked) return false;
            if (!_collision.CanMoveGridOnly(block, Vector2Int.right)) return false;

            var oldPos = block.Position;
            block.Move(Vector2Int.right);

            _events.Publish(GameEventType.BlockMoved, new BlockMovedEventData
            {
                BlockId = block.Id,
                OldPosition = oldPos,
                NewPosition = block.Position
            });
            return true;
        }

        /// <summary>
        /// AI专用顺时针旋转（只检查固定网格）
        /// </summary>
        public bool RotateCWGridOnly(BlockInstance block)
        {
            if (block == null || block.IsLocked) return false;

            int oldRotation = block.Rotation;

            if (_wallKick.TryRotateGridOnly(block, true, out var kickOffset))
            {
                block.RotateCW();
                block.Position += kickOffset;

                _events.Publish(GameEventType.BlockRotated, new BlockRotatedEventData
                {
                    BlockId = block.Id,
                    OldRotation = oldRotation,
                    NewRotation = block.Rotation
                });
                return true;
            }

            return false;
        }

        /// <summary>
        /// 顺时针旋转
        /// </summary>
        public bool RotateCW(BlockInstance block)
        {
            return TryRotate(block, true);
        }

        /// <summary>
        /// 逆时针旋转
        /// </summary>
        public bool RotateCCW(BlockInstance block)
        {
            return TryRotate(block, false);
        }

        // ===== 只检查不执行的方法（供 AI 判断可操作性）=====

        /// <summary>检查方块是否可以左移（不执行）</summary>
        public bool CanMoveLeft(BlockInstance block)
        {
            if (block == null || block.IsLocked) return false;
            return _collision.CanMoveLeft(block);
        }

        /// <summary>检查方块是否可以右移（不执行）</summary>
        public bool CanMoveRight(BlockInstance block)
        {
            if (block == null || block.IsLocked) return false;
            return _collision.CanMoveRight(block);
        }

        /// <summary>检查方块是否可以顺时针旋转（不执行）</summary>
        public bool CanRotateCW(BlockInstance block)
        {
            if (block == null || block.IsLocked) return false;
            return _wallKick.TryRotate(block, true, out _);
        }

        /// <summary>
        /// 尝试旋转（带墙踢）
        /// </summary>
        private bool TryRotate(BlockInstance block, bool clockwise)
        {
            if (block == null || block.IsLocked) return false;

            int oldRotation = block.Rotation;

            if (_wallKick.TryRotate(block, clockwise, out var kickOffset))
            {
                // 应用旋转和偏移
                if (clockwise)
                    block.RotateCW();
                else
                    block.RotateCCW();

                block.Position += kickOffset;

                // 旋转后重置锁定延迟
                if (block.IsGrounded)
                {
                    block.ResetLockDelayTimer();
                }

                _events.Publish(GameEventType.BlockRotated, new BlockRotatedEventData
                {
                    BlockId = block.Id,
                    OldRotation = oldRotation,
                    NewRotation = block.Rotation
                });

                return true;
            }

            return false;
        }

        /// <summary>
        /// 锁定方块到网格
        /// </summary>
        public void LockBlock(BlockInstance block)
        {
            if (block == null || block.IsLocked) return;

            block.IsLocked = true;
            var cells = block.GetOccupiedCells();

            // 将方块写入网格
            _gridModel.LockCells(cells, block.Color, block.Durability, block.ShapeId);

            _events.Publish(GameEventType.BlockLocked, new BlockLockedEventData
            {
                BlockId = block.Id,
                ShapeId = block.ShapeId,
                OccupiedCells = cells,
                LockedRow = block.GetLowestY()
            });

            OnBlockLocked?.Invoke(block);
        }

        /// <summary>
        /// 设置下落间隔
        /// </summary>
        public void SetDropInterval(float interval)
        {
            _currentDropInterval = Mathf.Clamp(
                interval,
                _config.BlockGeneration.TDropMin,
                _config.BlockGeneration.TDropMax
            );
        }

        /// <summary>
        /// 获取当前下落间隔
        /// </summary>
        public float CurrentDropInterval => _currentDropInterval;

        /// <summary>
        /// 获取方块的幽灵位置
        /// </summary>
        public Vector2Int GetGhostPosition(BlockInstance block)
        {
            if (block == null || block.IsLocked)
                return Vector2Int.zero;
            return _collision.CalculateGhostPosition(block);
        }
    }
}
