using UnityEngine;

namespace BlockParty.Core.Models.Block
{
    /// <summary>
    /// 方块形状接口
    /// 用于扩展自定义方块类型
    /// </summary>
    public interface IBlockShape
    {
        /// <summary>
        /// 形状唯一标识
        /// </summary>
        string ShapeId { get; }

        /// <summary>
        /// 方块颜色
        /// </summary>
        Color BlockColor { get; }

        /// <summary>
        /// 旋转状态数量
        /// </summary>
        int RotationStates { get; }

        /// <summary>
        /// 获取指定旋转状态的单元格坐标
        /// 坐标以方块中心为原点
        /// </summary>
        Vector2Int[] GetCells(int rotation);

        /// <summary>
        /// 获取墙踢偏移列表
        /// </summary>
        Vector2Int[] GetWallKickOffsets();
    }
}
