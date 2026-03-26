using UnityEngine;
using BlockParty.Core.Models.Block;
using BlockParty.Core.Models.Grid;
using BlockParty.Configuration;

namespace BlockParty.Core.Systems.Collision
{
    /// <summary>
    /// 墙踢系统 (SRS - Super Rotation System)
    /// 当方块旋转遇到碰撞时，尝试偏移位置来完成旋转
    /// </summary>
    public class WallKickSystem
    {
        private readonly GridModel _gridModel;
        private readonly CollisionDetector _collisionDetector;

        public WallKickSystem(GridModel gridModel)
        {
            _gridModel = gridModel;
        }

        public WallKickSystem(GridModel gridModel, CollisionDetector collisionDetector)
        {
            _gridModel = gridModel;
            _collisionDetector = collisionDetector;
        }

        /// <summary>
        /// 尝试旋转方块（带墙踢）
        /// </summary>
        /// <param name="block">要旋转的方块</param>
        /// <param name="clockwise">是否顺时针旋转</param>
        /// <param name="kickOffset">输出：最终使用的偏移量</param>
        /// <returns>旋转是否成功</returns>
        public bool TryRotate(BlockInstance block, bool clockwise, out Vector2Int kickOffset)
        {
            kickOffset = Vector2Int.zero;
            
            int newRotation = clockwise 
                ? (block.Rotation + 1) % 4 
                : (block.Rotation + 3) % 4;

            // O型方块不需要墙踢
            if (block.ShapeId == "O")
            {
                var cells = block.GetCellsAfterRotation(newRotation);
                if (CanPlace(cells, block))
                {
                    return true;
                }
                return false;
            }

            // 获取墙踢偏移列表
            var kickOffsets = BlockConfig.GetWallKickOffsets(block.ShapeId);

            // 依次尝试每个偏移
            foreach (var offset in kickOffsets)
            {
                if (TryRotationWithOffset(block, newRotation, offset))
                {
                    kickOffset = offset;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 尝试使用指定偏移进行旋转
        /// </summary>
        private bool TryRotationWithOffset(BlockInstance block, int newRotation, Vector2Int offset)
        {
            // 获取旋转后的单元格坐标
            var rotatedCells = BlockConfig.GetCells(block.ShapeId, newRotation);
            var testCells = new Vector2Int[rotatedCells.Length];

            // 应用偏移
            var testPos = block.Position + offset;
            for (int i = 0; i < rotatedCells.Length; i++)
            {
                testCells[i] = testPos + rotatedCells[i];
            }

            return CanPlace(testCells, block);
        }

        /// <summary>
        /// 统一碰撞检测：优先使用 CollisionDetector（含活跃方块检测），降级到纯网格检测
        /// </summary>
        private bool CanPlace(Vector2Int[] cells, BlockInstance self)
        {
            if (_collisionDetector != null)
            {
                // 通过 CollisionDetector 检测网格 + 其他活跃方块
                return _collisionDetector.CanPlaceCells(cells, self);
            }
            // 降级：仅检测网格（兼容旧构造函数）
            return _gridModel.CanPlace(cells);
        }

        /// <summary>
        /// 仅检查固定网格的旋转（AI专用，忽略其他活跃方块）
        /// </summary>
        public bool TryRotateGridOnly(BlockInstance block, bool clockwise, out Vector2Int kickOffset)
        {
            kickOffset = Vector2Int.zero;

            int newRotation = clockwise
                ? (block.Rotation + 1) % 4
                : (block.Rotation + 3) % 4;

            if (block.ShapeId == "O")
            {
                var cells = block.GetCellsAfterRotation(newRotation);
                if (_gridModel.CanPlace(cells))
                    return true;
                return false;
            }

            var kickOffsets = BlockConfig.GetWallKickOffsets(block.ShapeId);

            foreach (var offset in kickOffsets)
            {
                var rotatedCells = BlockConfig.GetCells(block.ShapeId, newRotation);
                var testCells = new Vector2Int[rotatedCells.Length];
                var testPos = block.Position + offset;
                for (int i = 0; i < rotatedCells.Length; i++)
                {
                    testCells[i] = testPos + rotatedCells[i];
                }

                if (_gridModel.CanPlace(testCells))
                {
                    kickOffset = offset;
                    return true;
                }
            }

            return false;
        }
    }
}
