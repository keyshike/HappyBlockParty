using System;
using System.Collections.Generic;
using UnityEngine;
using BlockParty.Configuration;

namespace BlockParty.Core.Models.Block
{
    /// <summary>
    /// 方块运行时实例
    /// 表示一个正在游戏中的方块
    /// </summary>
    [Serializable]
    public class BlockInstance
    {
        // 唯一ID
        private static int _nextId = 0;

        /// <summary>
        /// 重置 ID 计数器（新游戏开始时调用）
        /// </summary>
        public static void ResetIdCounter()
        {
            _nextId = 0;
        }
        
        /// <summary>
        /// 方块唯一ID
        /// </summary>
        public int Id { get; private set; }

        /// <summary>
        /// 方块形状ID（I, O, T, S, Z, J, L）
        /// </summary>
        public string ShapeId { get; private set; }

        /// <summary>
        /// 方块颜色
        /// </summary>
        public Color Color { get; private set; }

        /// <summary>
        /// 中心位置（网格坐标）
        /// </summary>
        public Vector2Int Position { get; set; }

        /// <summary>
        /// 旋转状态（0-3）
        /// </summary>
        public int Rotation { get; set; }

        /// <summary>
        /// 是否为焦点方块
        /// </summary>
        public bool IsFocused { get; set; }

        /// <summary>
        /// 是否已锁定
        /// </summary>
        public bool IsLocked { get; set; }

        /// <summary>
        /// 下落计时器
        /// </summary>
        public float DropTimer { get; set; }

        /// <summary>
        /// 锁定延迟计时器
        /// </summary>
        public float LockDelayTimer { get; set; }

        /// <summary>
        /// 是否正在触地（等待锁定）
        /// </summary>
        public bool IsGrounded { get; set; }

        /// <summary>
        /// 方块耐久度（锁定后写入网格，1=普通，2+=需多次消行才能消除）
        /// </summary>
        public int Durability { get; set; } = 1;

        /// <summary>
        /// 生成时间
        /// </summary>
        public float SpawnTime { get; private set; }

        /// <summary>
        /// 创建方块实例
        /// </summary>
        public BlockInstance(string shapeId, Vector2Int position, int rotation = 0)
        {
            Id = _nextId++;
            ShapeId = shapeId;
            Color = BlockConfig.GetColor(shapeId);
            Position = position;
            Rotation = rotation;
            IsFocused = false;
            IsLocked = false;
            DropTimer = 0f;
            LockDelayTimer = 0f;
            IsGrounded = false;
            SpawnTime = Time.time;
        }

        /// <summary>
        /// 获取当前占据的单元格坐标（世界坐标）
        /// </summary>
        public Vector2Int[] GetOccupiedCells()
        {
            var localCells = BlockConfig.GetCells(ShapeId, Rotation);
            var worldCells = new Vector2Int[localCells.Length];
            
            for (int i = 0; i < localCells.Length; i++)
            {
                worldCells[i] = Position + localCells[i];
            }
            
            return worldCells;
        }

        /// <summary>
        /// 获取移动后将占据的单元格坐标
        /// </summary>
        public Vector2Int[] GetCellsAfterMove(Vector2Int offset)
        {
            var cells = GetOccupiedCells();
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i] += offset;
            }
            return cells;
        }

        /// <summary>
        /// 获取旋转后将占据的单元格坐标
        /// </summary>
        public Vector2Int[] GetCellsAfterRotation(int newRotation)
        {
            var localCells = BlockConfig.GetCells(ShapeId, newRotation);
            var worldCells = new Vector2Int[localCells.Length];
            
            for (int i = 0; i < localCells.Length; i++)
            {
                worldCells[i] = Position + localCells[i];
            }
            
            return worldCells;
        }

        /// <summary>
        /// 获取当前方块的最低Y坐标
        /// </summary>
        public int GetLowestY()
        {
            var cells = GetOccupiedCells();
            int minY = int.MaxValue;
            
            foreach (var cell in cells)
            {
                if (cell.y < minY)
                {
                    minY = cell.y;
                }
            }
            
            return minY;
        }

        /// <summary>
        /// 获取当前方块的最高Y坐标
        /// </summary>
        public int GetHighestY()
        {
            var cells = GetOccupiedCells();
            int maxY = int.MinValue;
            
            foreach (var cell in cells)
            {
                if (cell.y > maxY)
                {
                    maxY = cell.y;
                }
            }
            
            return maxY;
        }

        /// <summary>
        /// 执行移动
        /// </summary>
        public void Move(Vector2Int offset)
        {
            Position += offset;
        }

        /// <summary>
        /// 执行旋转（顺时针）
        /// </summary>
        public void RotateCW()
        {
            Rotation = (Rotation + 1) % 4;
        }

        /// <summary>
        /// 执行旋转（逆时针）
        /// </summary>
        public void RotateCCW()
        {
            Rotation = (Rotation + 3) % 4; // +3 等于 -1
        }

        /// <summary>
        /// 重置下落计时器
        /// </summary>
        public void ResetDropTimer()
        {
            DropTimer = 0f;
        }

        /// <summary>
        /// 重置锁定延迟计时器
        /// </summary>
        public void ResetLockDelayTimer()
        {
            LockDelayTimer = 0f;
        }

        /// <summary>
        /// 获取墙踢偏移列表
        /// </summary>
        public Vector2Int[] GetWallKickOffsets()
        {
            return BlockConfig.GetWallKickOffsets(ShapeId);
        }

        /// <summary>
        /// 克隆方块实例
        /// </summary>
        public BlockInstance Clone()
        {
            return new BlockInstance(ShapeId, Position, Rotation)
            {
                IsFocused = this.IsFocused,
                IsLocked = this.IsLocked,
                DropTimer = this.DropTimer,
                LockDelayTimer = this.LockDelayTimer,
                IsGrounded = this.IsGrounded,
                Durability = this.Durability
            };
        }

        public override string ToString()
        {
            return $"Block[{Id}] {ShapeId} at {Position} rot={Rotation} " +
                   $"(Focused={IsFocused}, Locked={IsLocked}, Grounded={IsGrounded})";
        }
    }
}
