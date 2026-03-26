using System;
using UnityEngine;

namespace BlockParty.Configuration
{
    /// <summary>
    /// 方块形状配置
    /// 定义7种标准方块的形状数据
    /// </summary>
    [Serializable]
    public class BlockShapeConfig
    {
        public string ShapeId;
        public Color Color;
        public Vector2Int[][] Rotations; // 4种旋转状态的单元格坐标
    }

    /// <summary>
    /// 方块配置数据
    /// </summary>
    public static class BlockConfig
    {
        // 方块颜色定义
        public static readonly Color ColorI = new Color(0f, 1f, 1f, 1f);      // 青色 #00FFFF
        public static readonly Color ColorO = new Color(1f, 1f, 0f, 1f);      // 黄色 #FFFF00
        public static readonly Color ColorT = new Color(0.5f, 0f, 0.5f, 1f);  // 紫色 #800080
        public static readonly Color ColorS = new Color(0f, 1f, 0f, 1f);      // 绿色 #00FF00
        public static readonly Color ColorZ = new Color(1f, 0f, 0f, 1f);      // 红色 #FF0000
        public static readonly Color ColorJ = new Color(0f, 0f, 1f, 1f);      // 蓝色 #0000FF
        public static readonly Color ColorL = new Color(1f, 0.65f, 0f, 1f);   // 橙色 #FFA500

        /// <summary>
        /// 获取所有方块形状ID
        /// </summary>
        public static readonly string[] AllShapeIds = { "I", "O", "T", "S", "Z", "J", "L" };

        /// <summary>
        /// 获取方块颜色
        /// </summary>
        public static Color GetColor(string shapeId)
        {
            return shapeId switch
            {
                "I" => ColorI,
                "O" => ColorO,
                "T" => ColorT,
                "S" => ColorS,
                "Z" => ColorZ,
                "J" => ColorJ,
                "L" => ColorL,
                _ => Color.white
            };
        }

        /// <summary>
        /// 获取方块在指定旋转状态下的单元格坐标
        /// 坐标以方块中心为原点
        /// </summary>
        public static Vector2Int[] GetCells(string shapeId, int rotation)
        {
            rotation = rotation % 4;
            if (rotation < 0) rotation += 4;

            return shapeId switch
            {
                "I" => GetICells(rotation),
                "O" => GetOCells(rotation),
                "T" => GetTCells(rotation),
                "S" => GetSCells(rotation),
                "Z" => GetZCells(rotation),
                "J" => GetJCells(rotation),
                "L" => GetLCells(rotation),
                _ => Array.Empty<Vector2Int>()
            };
        }

        /// <summary>
        /// 获取方块旋转状态数量
        /// </summary>
        public static int GetRotationStates(string shapeId)
        {
            return shapeId == "O" ? 1 : 4; // O型只有1种状态
        }

        #region 各方块形状定义

        // I型方块
        // ┌─┬─┬─┬─┐
        // │■│■│■│■│
        // └─┴─┴─┴─┘
        private static Vector2Int[] GetICells(int rotation)
        {
            return rotation switch
            {
                0 => new[] { new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0) },
                1 => new[] { new Vector2Int(0, -1), new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(0, 2) },
                2 => new[] { new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0) },
                3 => new[] { new Vector2Int(0, -1), new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(0, 2) },
                _ => Array.Empty<Vector2Int>()
            };
        }

        // O型方块
        // ┌─┬─┐
        // │■│■│
        // ├─┼─┤
        // │■│■│
        // └─┴─┘
        private static Vector2Int[] GetOCells(int rotation)
        {
            // O型不旋转
            return new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1) };
        }

        // T型方块
        //   ┌─┐
        //   │■│
        // ┌─┼─┼─┐
        // │■│■│■│
        // └─┴─┴─┘
        private static Vector2Int[] GetTCells(int rotation)
        {
            return rotation switch
            {
                0 => new[] { new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1) },
                1 => new[] { new Vector2Int(0, -1), new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0) },
                2 => new[] { new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, -1) },
                3 => new[] { new Vector2Int(0, -1), new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(-1, 0) },
                _ => Array.Empty<Vector2Int>()
            };
        }

        // S型方块
        //   ┌─┬─┐
        //   │■│■│
        // ┌─┼─┼─┘
        // │■│■│
        // └─┴─┘
        private static Vector2Int[] GetSCells(int rotation)
        {
            return rotation switch
            {
                0 => new[] { new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 1) },
                1 => new[] { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, -1) },
                2 => new[] { new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 1) },
                3 => new[] { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, -1) },
                _ => Array.Empty<Vector2Int>()
            };
        }

        // Z型方块
        // ┌─┬─┐
        // │■│■│
        // └─┼─┼─┐
        //   │■│■│
        //   └─┴─┘
        private static Vector2Int[] GetZCells(int rotation)
        {
            return rotation switch
            {
                0 => new[] { new Vector2Int(-1, 1), new Vector2Int(0, 1), new Vector2Int(0, 0), new Vector2Int(1, 0) },
                1 => new[] { new Vector2Int(1, 1), new Vector2Int(1, 0), new Vector2Int(0, 0), new Vector2Int(0, -1) },
                2 => new[] { new Vector2Int(-1, 1), new Vector2Int(0, 1), new Vector2Int(0, 0), new Vector2Int(1, 0) },
                3 => new[] { new Vector2Int(1, 1), new Vector2Int(1, 0), new Vector2Int(0, 0), new Vector2Int(0, -1) },
                _ => Array.Empty<Vector2Int>()
            };
        }

        // J型方块
        // ┌─┐
        // │■│
        // ┌─┼─┼─┐
        // │■│■│■│
        // └─┴─┴─┘
        private static Vector2Int[] GetJCells(int rotation)
        {
            return rotation switch
            {
                0 => new[] { new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(-1, 1) },
                1 => new[] { new Vector2Int(0, -1), new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 1) },
                2 => new[] { new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(1, -1) },
                3 => new[] { new Vector2Int(0, -1), new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(-1, -1) },
                _ => Array.Empty<Vector2Int>()
            };
        }

        // L型方块
        //     ┌─┐
        //     │■│
        // ┌─┬─┼─┤
        // │■│■│■│
        // └─┴─┴─┘
        private static Vector2Int[] GetLCells(int rotation)
        {
            return rotation switch
            {
                0 => new[] { new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(1, 1) },
                1 => new[] { new Vector2Int(0, -1), new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, -1) },
                2 => new[] { new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(-1, -1) },
                3 => new[] { new Vector2Int(0, -1), new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(-1, 1) },
                _ => Array.Empty<Vector2Int>()
            };
        }

        #endregion

        #region 墙踢数据 (SRS)

        /// <summary>
        /// SRS墙踢偏移表
        /// </summary>
        public static readonly Vector2Int[][] WallKickOffsets = {
            new[] { Vector2Int.zero, new(-1, 0), new(1, 0), new(0, 1), new(-1, 1), new(1, 1) }
        };

        /// <summary>
        /// I型方块专用墙踢偏移表
        /// </summary>
        public static readonly Vector2Int[][] IWallKickOffsets = {
            new[] { Vector2Int.zero, new(-2, 0), new(2, 0), new(0, 1), new(-2, 1), new(2, 1) }
        };

        /// <summary>
        /// 获取墙踢偏移列表
        /// </summary>
        public static Vector2Int[] GetWallKickOffsets(string shapeId)
        {
            return shapeId == "I" ? IWallKickOffsets[0] : WallKickOffsets[0];
        }

        #endregion
    }
}
