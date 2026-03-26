using System;
using UnityEngine;
using BlockParty.Configuration;

namespace BlockParty.Core.Models.Score
{
    /// <summary>
    /// 得分数据模型
    /// 管理游戏得分、连击、统计数据
    /// </summary>
    [Serializable]
    public class ScoreModel
    {
        /// <summary>总得分</summary>
        public int TotalScore { get; private set; }

        /// <summary>总消除行数</summary>
        public int TotalRowsCleared { get; private set; }

        /// <summary>连击数据</summary>
        public ComboData Combo { get; private set; } = new();

        /// <summary>当前最高高度</summary>
        public int CurrentHeight { get; set; }

        /// <summary>达到的最高里程碑索引</summary>
        public int ReachedMilestoneIndex { get; private set; } = -1;

        /// <summary>游戏开始时间</summary>
        public float GameStartTime { get; set; }

        /// <summary>
        /// 添加消除得分
        /// </summary>
        /// <param name="rowCount">消除的行数</param>
        /// <param name="scoreConfig">得分配置</param>
        /// <returns>本次获得的总分（基础分+连击分）</returns>
        public int AddClearScore(int rowCount, ScoreConfig scoreConfig)
        {
            // 基础分数
            int baseScore = scoreConfig.GetBaseScore(rowCount);
            
            // 连击计数
            Combo.Increment();
            
            // 连击倍率和奖励
            float multiplier = scoreConfig.GetComboMultiplier(Combo.Count);
            int comboBonus = scoreConfig.GetComboBonus(Combo.Count);

            // 最终分数
            int finalScore = Mathf.RoundToInt(baseScore * multiplier) + comboBonus;
            
            TotalScore += finalScore;
            TotalRowsCleared += rowCount;

            return finalScore;
        }

        /// <summary>
        /// 添加里程碑奖励分数
        /// </summary>
        public int AddMilestoneScore(int milestoneIndex, ScoreConfig scoreConfig)
        {
            if (milestoneIndex <= ReachedMilestoneIndex) return 0;
            if (milestoneIndex >= scoreConfig.Milestones.Length) return 0;

            ReachedMilestoneIndex = milestoneIndex;
            int bonus = scoreConfig.Milestones[milestoneIndex].Score;
            TotalScore += bonus;
            return bonus;
        }

        /// <summary>
        /// 中断连击（方块锁定但未消除行时调用）
        /// </summary>
        public void BreakCombo()
        {
            Combo.Break();
        }

        /// <summary>
        /// 重置所有得分
        /// </summary>
        public void Reset()
        {
            TotalScore = 0;
            TotalRowsCleared = 0;
            Combo.Reset();
            CurrentHeight = 0;
            ReachedMilestoneIndex = -1;
            GameStartTime = Time.time;
        }
    }
}
