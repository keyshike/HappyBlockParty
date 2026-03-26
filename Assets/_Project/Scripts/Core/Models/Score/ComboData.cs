using System;

namespace BlockParty.Core.Models.Score
{
    /// <summary>
    /// 连击数据
    /// 跟踪连续消除的连击状态
    /// </summary>
    [Serializable]
    public class ComboData
    {
        /// <summary>
        /// 当前连击次数
        /// </summary>
        public int Count { get; private set; }

        /// <summary>
        /// 是否有活跃连击
        /// </summary>
        public bool IsActive => Count > 0;

        /// <summary>
        /// 历史最高连击
        /// </summary>
        public int MaxCombo { get; private set; }

        /// <summary>
        /// 增加连击计数
        /// </summary>
        public void Increment()
        {
            Count++;
            if (Count > MaxCombo)
            {
                MaxCombo = Count;
            }
        }

        /// <summary>
        /// 中断连击
        /// </summary>
        public void Break()
        {
            Count = 0;
        }

        /// <summary>
        /// 重置连击数据
        /// </summary>
        public void Reset()
        {
            Count = 0;
            MaxCombo = 0;
        }
    }
}
