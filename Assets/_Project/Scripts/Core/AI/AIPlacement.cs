namespace BlockParty.Core.AI
{
    /// <summary>
    /// AI 放置决策数据
    /// </summary>
    public struct AIPlacement
    {
        /// <summary>目标中心X坐标</summary>
        public int TargetX;

        /// <summary>目标旋转状态(0-3)</summary>
        public int TargetRotation;

        /// <summary>评估分数</summary>
        public float Score;

        /// <summary>是否为有效决策</summary>
        public bool IsValid;
    }
}
