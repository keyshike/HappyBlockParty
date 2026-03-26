using System.Collections.Generic;
using UnityEngine;
using BlockParty.Core.Models.Grid;
using BlockParty.Core.Models.Block;

namespace BlockParty.Core.Systems.Collision
{
    /// <summary>
    /// 碰撞检测器
    /// 统一处理方块与网格、方块与方块的碰撞判定
    /// </summary>
    public class CollisionDetector
    {
        private readonly GridModel _gridModel;

        // 其他活跃方块列表（用于多方块互碰检测）
        private IReadOnlyList<BlockInstance> _otherBlocks;

        public CollisionDetector(GridModel gridModel)
        {
            _gridModel = gridModel;
        }

        /// <summary>
        /// 设置活跃方块列表（每帧更新，用于多方块碰撞检测）
        /// </summary>
        public void SetActiveBlocks(IReadOnlyList<BlockInstance> activeBlocks)
        {
            _otherBlocks = activeBlocks;
        }

        /// <summary>
        /// 检查方块是否可以移动到指定偏移位置
        /// </summary>
        public bool CanMove(BlockInstance block, Vector2Int offset)
        {
            var newCells = block.GetCellsAfterMove(offset);
            return CanPlaceWithOtherBlocks(newCells, block);
        }

        /// <summary>
        /// 仅检查固定网格的移动（忽略其他活跃方块，AI专用）
        /// </summary>
        public bool CanMoveGridOnly(BlockInstance block, Vector2Int offset)
        {
            var newCells = block.GetCellsAfterMove(offset);
            return _gridModel.CanPlace(newCells);
        }

        /// <summary>
        /// 检查方块是否可以左移
        /// </summary>
        public bool CanMoveLeft(BlockInstance block)
        {
            return CanMove(block, Vector2Int.left);
        }

        /// <summary>
        /// 检查方块是否可以右移
        /// </summary>
        public bool CanMoveRight(BlockInstance block)
        {
            return CanMove(block, Vector2Int.right);
        }

        /// <summary>
        /// 检查方块是否可以下移
        /// </summary>
        public bool CanMoveDown(BlockInstance block)
        {
            return CanMove(block, Vector2Int.down);
        }

        /// <summary>
        /// 检查方块是否已经触地（无法再下移）
        /// 锁定判定只检查固定网格，不检查其他活跃方块
        /// 避免方块因为下方有其他下落中的方块而在半空中锁定
        /// </summary>
        public bool IsGrounded(BlockInstance block)
        {
            var newCells = block.GetCellsAfterMove(Vector2Int.down);
            return !_gridModel.CanPlace(newCells);
        }

        /// <summary>
        /// 检查方块旋转后是否有效
        /// </summary>
        public bool CanRotate(BlockInstance block, int newRotation)
        {
            var newCells = block.GetCellsAfterRotation(newRotation);
            return CanPlaceWithOtherBlocks(newCells, block);
        }

        /// <summary>
        /// 检查方块当前位置是否有效
        /// </summary>
        public bool IsValidPosition(BlockInstance block)
        {
            var cells = block.GetOccupiedCells();
            return CanPlaceWithOtherBlocks(cells, block);
        }

        /// <summary>
        /// 计算方块硬降后的Y坐标（只检查固定网格，忽略其他活跃方块）
        /// </summary>
        public int CalculateHardDropY(BlockInstance block)
        {
            var currentPos = block.Position;
            int dropY = currentPos.y;

            while (true)
            {
                dropY--;
                var testCells = block.GetCellsAfterMove(new Vector2Int(0, dropY - currentPos.y));
                if (!_gridModel.CanPlace(testCells))
                {
                    return dropY + 1;
                }
            }
        }

        /// <summary>
        /// 计算幽灵方块位置（硬降预览位置）
        /// </summary>
        public Vector2Int CalculateGhostPosition(BlockInstance block)
        {
            int ghostY = CalculateHardDropY(block);
            return new Vector2Int(block.Position.x, ghostY);
        }

        /// <summary>
        /// 检查生成位置是否有碰撞（游戏结束条件F2）
        /// 注意：生成检测只检查网格，不检查其他下落方块（它们会让开位置）
        /// </summary>
        public bool IsSpawnBlocked(BlockInstance block)
        {
            var cells = block.GetOccupiedCells();
            return !_gridModel.CanPlace(cells);
        }

        /// <summary>
        /// 综合检测：网格碰撞 + 其他活跃方块碰撞（供外部如 WallKickSystem 调用）
        /// </summary>
        public bool CanPlaceCells(Vector2Int[] cells, BlockInstance self)
        {
            return CanPlaceWithOtherBlocks(cells, self);
        }

        /// <summary>
        /// 综合检测：网格碰撞 + 其他活跃方块碰撞
        /// </summary>
        private bool CanPlaceWithOtherBlocks(Vector2Int[] cells, BlockInstance self)
        {
            // 先检查网格碰撞
            if (!_gridModel.CanPlace(cells))
                return false;

            // 再检查与其他活跃方块的碰撞
            if (_otherBlocks != null)
            {
                foreach (var other in _otherBlocks)
                {
                    if (other == self || other.IsLocked) continue;

                    var otherCells = other.GetOccupiedCells();
                    foreach (var cell in cells)
                    {
                        foreach (var otherCell in otherCells)
                        {
                            if (cell.x == otherCell.x && cell.y == otherCell.y)
                                return false;
                        }
                    }
                }
            }

            return true;
        }
    }
}
