using UnityEngine;
using BlockParty.Core.Models.Score;
using BlockParty.Configuration;
using BlockParty.Infrastructure.Events;

namespace BlockParty.Core.Presenters
{
    /// <summary>
    /// 得分控制器
    /// 监听游戏事件并更新得分显示
    /// </summary>
    public class ScorePresenter
    {
        private readonly ScoreModel _scoreModel;
        private readonly ScoreConfig _scoreConfig;
        private readonly EventDispatcher _events;

        public ScoreModel ScoreData => _scoreModel;

        public ScorePresenter(ScoreModel scoreModel, ScoreConfig scoreConfig)
        {
            _scoreModel = scoreModel;
            _scoreConfig = scoreConfig;
            _events = EventDispatcher.Instance;
        }

        /// <summary>
        /// 初始化（重置得分）
        /// </summary>
        public void Initialize()
        {
            _scoreModel.Reset();
        }

        /// <summary>
        /// 获取当前总得分
        /// </summary>
        public int GetTotalScore() => _scoreModel.TotalScore;

        /// <summary>
        /// 获取当前连击数
        /// </summary>
        public int GetComboCount() => _scoreModel.Combo.Count;

        /// <summary>
        /// 获取最高连击
        /// </summary>
        public int GetMaxCombo() => _scoreModel.Combo.MaxCombo;

        /// <summary>
        /// 获取总消除行数
        /// </summary>
        public int GetTotalRowsCleared() => _scoreModel.TotalRowsCleared;

        /// <summary>
        /// 获取游戏时长
        /// </summary>
        public float GetGameDuration() => Time.time - _scoreModel.GameStartTime;

        /// <summary>
        /// 获取当前高度
        /// </summary>
        public int GetCurrentHeight() => _scoreModel.CurrentHeight;

        /// <summary>
        /// 获取下一个里程碑信息
        /// </summary>
        public (int height, string title)? GetNextMilestone()
        {
            int nextIdx = _scoreModel.ReachedMilestoneIndex + 1;
            if (nextIdx < _scoreConfig.Milestones.Length)
            {
                var m = _scoreConfig.Milestones[nextIdx];
                return (m.Height, m.Title);
            }
            return null;
        }
    }
}
