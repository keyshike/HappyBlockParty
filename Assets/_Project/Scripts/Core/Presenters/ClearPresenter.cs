using System;
using UnityEngine;
using BlockParty.Core.Models.Grid;
using BlockParty.Core.Models.Score;
using BlockParty.Configuration;
using BlockParty.Infrastructure.Events;

namespace BlockParty.Core.Presenters
{
    /// <summary>
    /// 消除控制器
    /// 负责检测满行、执行耐久感知消除、触发得分
    /// </summary>
    public class ClearPresenter
    {
        private readonly GridModel _gridModel;
        private readonly ScoreModel _scoreModel;
        private readonly ScoreConfig _scoreConfig;
        private readonly EventDispatcher _events;

        /// <summary>
        /// 行消除事件（返回消除的行号数组和得分）
        /// </summary>
        public event Action<int[], int> OnRowsCleared;

        /// <summary>
        /// 连击更新事件
        /// </summary>
        public event Action<int, float> OnComboUpdated;

        /// <summary>
        /// 连击中断事件
        /// </summary>
        public event Action OnComboBroken;

        public ClearPresenter(GridModel gridModel, ScoreModel scoreModel, ScoreConfig scoreConfig)
        {
            _gridModel = gridModel;
            _scoreModel = scoreModel;
            _scoreConfig = scoreConfig;
            _events = EventDispatcher.Instance;
        }

        /// <summary>
        /// 方块锁定后检查并执行消除
        /// </summary>
        /// <returns>实际坍塌的行数</returns>
        public int CheckAndClear()
        {
            var fullRows = _gridModel.GetFullRows();

            if (fullRows.Length > 0)
            {
                Debug.Log($"[ClearPresenter] Found {fullRows.Length} full rows: [{string.Join(",", fullRows)}]");

                // 耐久感知消除：减耐久，归零的格子清除，整行清空则坍塌
                int[] collapsedRows = _gridModel.ProcessFullRowsWithDurability(fullRows);
                int collapsedCount = collapsedRows.Length;

                if (collapsedCount > 0)
                {
                    int score = _scoreModel.AddClearScore(collapsedCount, _scoreConfig);

                    _events.Publish(GameEventType.RowsCleared, new RowsClearedEventData
                    {
                        ClearedRows = fullRows,
                        CollapsedRows = collapsedRows,
                        RowCount = collapsedCount,
                        BaseScore = score
                    });

                    float multiplier = _scoreConfig.GetComboMultiplier(_scoreModel.Combo.Count);
                    _events.Publish(GameEventType.ComboUpdated, new ComboUpdatedEventData
                    {
                        ComboCount = _scoreModel.Combo.Count,
                        Multiplier = multiplier,
                        BonusScore = _scoreConfig.GetComboBonus(_scoreModel.Combo.Count)
                    });

                    _events.Publish(GameEventType.ScoreUpdated, new ScoreUpdatedEventData
                    {
                        TotalScore = _scoreModel.TotalScore,
                        AddedScore = score,
                        ScoreSource = $"Clear {collapsedCount} rows (hit {fullRows.Length})"
                    });

                    OnRowsCleared?.Invoke(fullRows, score);
                    OnComboUpdated?.Invoke(_scoreModel.Combo.Count, multiplier);
                }
                else
                {
                    // 满行被命中但没有坍塌（全是高耐久格子），不算消除
                    if (_scoreModel.Combo.IsActive)
                    {
                        _scoreModel.BreakCombo();
                        _events.Publish(GameEventType.ComboBroken);
                        OnComboBroken?.Invoke();
                    }
                }

                return collapsedCount;
            }
            else
            {
                // 没有消除行，中断连击
                if (_scoreModel.Combo.IsActive)
                {
                    _scoreModel.BreakCombo();
                    _events.Publish(GameEventType.ComboBroken);
                    OnComboBroken?.Invoke();
                }
                return 0;
            }
        }

        /// <summary>
        /// 检查指定范围内的消除（用于方块锁定后只检查受影响的行）
        /// </summary>
        public int CheckAndClearRange(int minRow, int maxRow)
        {
            var fullRows = _gridModel.GetFullRowsInRange(minRow, maxRow);

            if (fullRows.Length > 0)
            {
                int[] collapsedRows = _gridModel.ProcessFullRowsWithDurability(fullRows);
                int collapsedCount = collapsedRows.Length;

                if (collapsedCount > 0)
                {
                    int score = _scoreModel.AddClearScore(collapsedCount, _scoreConfig);

                    _events.Publish(GameEventType.RowsCleared, new RowsClearedEventData
                    {
                        ClearedRows = fullRows,
                        CollapsedRows = collapsedRows,
                        RowCount = collapsedCount,
                        BaseScore = score
                    });

                    float multiplier = _scoreConfig.GetComboMultiplier(_scoreModel.Combo.Count);
                    _events.Publish(GameEventType.ComboUpdated, new ComboUpdatedEventData
                    {
                        ComboCount = _scoreModel.Combo.Count,
                        Multiplier = multiplier,
                        BonusScore = _scoreConfig.GetComboBonus(_scoreModel.Combo.Count)
                    });

                    _events.Publish(GameEventType.ScoreUpdated, new ScoreUpdatedEventData
                    {
                        TotalScore = _scoreModel.TotalScore,
                        AddedScore = score,
                        ScoreSource = $"Clear {collapsedCount} rows (hit {fullRows.Length})"
                    });

                    OnRowsCleared?.Invoke(fullRows, score);
                    OnComboUpdated?.Invoke(_scoreModel.Combo.Count, multiplier);
                }
                else
                {
                    if (_scoreModel.Combo.IsActive)
                    {
                        _scoreModel.BreakCombo();
                        _events.Publish(GameEventType.ComboBroken);
                        OnComboBroken?.Invoke();
                    }
                }

                return collapsedCount;
            }
            else
            {
                if (_scoreModel.Combo.IsActive)
                {
                    _scoreModel.BreakCombo();
                    _events.Publish(GameEventType.ComboBroken);
                    OnComboBroken?.Invoke();
                }
                return 0;
            }
        }

        /// <summary>
        /// 检查里程碑
        /// </summary>
        public void CheckMilestones(int currentHeight)
        {
            _scoreModel.CurrentHeight = currentHeight;

            for (int i = 0; i < _scoreConfig.Milestones.Length; i++)
            {
                if (currentHeight >= _scoreConfig.Milestones[i].Height && i > _scoreModel.ReachedMilestoneIndex)
                {
                    int bonus = _scoreModel.AddMilestoneScore(i, _scoreConfig);
                    if (bonus > 0)
                    {
                        _events.Publish(GameEventType.MilestoneReached, new MilestoneReachedEventData
                        {
                            Height = _scoreConfig.Milestones[i].Height,
                            MilestoneName = _scoreConfig.Milestones[i].Title,
                            BonusScore = bonus
                        });

                        _events.Publish(GameEventType.ScoreUpdated, new ScoreUpdatedEventData
                        {
                            TotalScore = _scoreModel.TotalScore,
                            AddedScore = bonus,
                            ScoreSource = $"Milestone: {_scoreConfig.Milestones[i].Title}"
                        });
                    }
                }
            }
        }
    }
}
