namespace BlockParty.Core.Models.Grid
{
    /// <summary>
    /// 单元格状态
    /// </summary>
    public enum CellState
    {
        /// <summary>空闲</summary>
        Empty = 0,
        
        /// <summary>已锁定（有方块占据）</summary>
        Occupied = 1,
        
        /// <summary>正在下落的方块占据（临时状态）</summary>
        Falling = 2
    }
}
