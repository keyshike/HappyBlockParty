using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using BlockParty.Infrastructure.Events;
using BlockParty.Infrastructure.LiveSDK;

namespace BlockParty.Core.Systems.Leaderboard
{
    /// <summary>
    /// 排行榜管理器
    /// 追踪所有用户贡献，提供实时排名
    /// </summary>
    public class LeaderboardManager
    {
        private readonly Dictionary<string, UserContributionData> _contributions = new();
        private readonly EventDispatcher _events;
        
        // 缓存的排序列表
        private List<UserContributionData> _guardianRanking = new();
        private List<UserContributionData> _troublemakerRanking = new();
        private List<UserContributionData> _overallRanking = new();
        private bool _rankingDirty = true;
        
        // 事件
        public event Action OnRankingUpdated;
        public event Action<UserContributionData> OnMVPChanged;
        
        private UserContributionData _currentMVP;
        
        public LeaderboardManager()
        {
            _events = EventDispatcher.Instance;
            SubscribeEvents();
        }
        
        private void SubscribeEvents()
        {
            _events.Subscribe<GiftReceivedEventData>(GameEventType.GiftReceived, OnGiftReceived);
            _events.Subscribe<CommentReceivedEventData>(GameEventType.CommentReceived, OnCommentReceived);
            _events.Subscribe<LikeReceivedEventData>(GameEventType.LikeReceived, OnLikeReceived);
        }
        
        private void UnsubscribeEvents()
        {
            _events.Unsubscribe<GiftReceivedEventData>(GameEventType.GiftReceived, OnGiftReceived);
            _events.Unsubscribe<CommentReceivedEventData>(GameEventType.CommentReceived, OnCommentReceived);
            _events.Unsubscribe<LikeReceivedEventData>(GameEventType.LikeReceived, OnLikeReceived);
        }
        
        #region Event Handlers
        
        private void OnGiftReceived(GiftReceivedEventData data)
        {
            var user = GetOrCreateUser(data.UserId, data.UserName, data.Faction);
            user.AddGift(data.GiftValue, data.Count);
            MarkDirty();
            
            Debug.Log($"[Leaderboard] {data.UserName} contributed gift value {data.GiftValue * data.Count}");
        }
        
        private void OnCommentReceived(CommentReceivedEventData data)
        {
            // 评论时用户可能还没有阵营，使用空字符串
            var user = GetOrCreateUser(data.UserId, data.UserName, "");
            user.AddComment();
            MarkDirty();
        }
        
        private void OnLikeReceived(LikeReceivedEventData data)
        {
            // 点赞通常是匿名的，使用统一的 "点赞用户" 分类
            var user = GetOrCreateUser(data.UserId ?? "anonymous_liker", "点赞用户", "");
            user.AddLikes(data.LikeCount);
            MarkDirty();
        }
        
        #endregion
        
        #region User Management
        
        private UserContributionData GetOrCreateUser(string userId, string userName, string faction)
        {
            if (!_contributions.TryGetValue(userId, out var data))
            {
                data = new UserContributionData
                {
                    UserId = userId,
                    UserName = userName,
                    Faction = faction
                };
                _contributions[userId] = data;
            }
            else
            {
                // 更新用户名和阵营（可能变化）
                if (!string.IsNullOrEmpty(userName))
                    data.UserName = userName;
                if (!string.IsNullOrEmpty(faction))
                    data.Faction = faction;
            }
            return data;
        }
        
        /// <summary>
        /// 更新用户阵营
        /// </summary>
        public void UpdateUserFaction(string userId, string faction)
        {
            if (_contributions.TryGetValue(userId, out var data))
            {
                data.Faction = faction;
                MarkDirty();
            }
        }
        
        #endregion
        
        #region Ranking
        
        private void MarkDirty()
        {
            _rankingDirty = true;
        }
        
        private void RefreshRankings()
        {
            if (!_rankingDirty) return;
            
            var all = _contributions.Values.ToList();
            
            // 按总分排序
            _overallRanking = all.OrderByDescending(u => u.TotalScore).ToList();
            
            // 按阵营分开排序
            _guardianRanking = all
                .Where(u => u.Faction == "Guardian")
                .OrderByDescending(u => u.TotalScore)
                .ToList();
                
            _troublemakerRanking = all
                .Where(u => u.Faction == "Troublemaker")
                .OrderByDescending(u => u.TotalScore)
                .ToList();
            
            // 检查 MVP 变化
            var newMVP = _overallRanking.FirstOrDefault();
            if (newMVP != null && newMVP != _currentMVP && newMVP.TotalScore > 0)
            {
                _currentMVP = newMVP;
                OnMVPChanged?.Invoke(_currentMVP);
            }
            
            _rankingDirty = false;
            OnRankingUpdated?.Invoke();
        }
        
        /// <summary>
        /// 获取守护派排行榜
        /// </summary>
        public List<UserContributionData> GetGuardianRanking(int topN = 5)
        {
            RefreshRankings();
            return _guardianRanking.Take(topN).ToList();
        }
        
        /// <summary>
        /// 获取捣蛋派排行榜
        /// </summary>
        public List<UserContributionData> GetTroublemakerRanking(int topN = 5)
        {
            RefreshRankings();
            return _troublemakerRanking.Take(topN).ToList();
        }
        
        /// <summary>
        /// 获取总排行榜
        /// </summary>
        public List<UserContributionData> GetOverallRanking(int topN = 10)
        {
            RefreshRankings();
            return _overallRanking.Take(topN).ToList();
        }
        
        /// <summary>
        /// 获取当前 MVP
        /// </summary>
        public UserContributionData GetMVP()
        {
            RefreshRankings();
            return _currentMVP;
        }
        
        /// <summary>
        /// 获取守护派 Top 1
        /// </summary>
        public UserContributionData GetGuardianTop1()
        {
            RefreshRankings();
            return _guardianRanking.FirstOrDefault();
        }
        
        /// <summary>
        /// 获取捣蛋派 Top 1
        /// </summary>
        public UserContributionData GetTroublemakerTop1()
        {
            RefreshRankings();
            return _troublemakerRanking.FirstOrDefault();
        }
        
        /// <summary>
        /// 获取用户排名
        /// </summary>
        public int GetUserRank(string userId)
        {
            RefreshRankings();
            for (int i = 0; i < _overallRanking.Count; i++)
            {
                if (_overallRanking[i].UserId == userId)
                    return i + 1;
            }
            return -1;
        }
        
        /// <summary>
        /// 获取用户贡献数据
        /// </summary>
        public UserContributionData GetUserContribution(string userId)
        {
            return _contributions.GetValueOrDefault(userId);
        }
        
        #endregion
        
        #region Statistics
        
        /// <summary>
        /// 获取守护派总贡献
        /// </summary>
        public int GetGuardianTotalScore()
        {
            return _contributions.Values
                .Where(u => u.Faction == "Guardian")
                .Sum(u => u.TotalScore);
        }
        
        /// <summary>
        /// 获取捣蛋派总贡献
        /// </summary>
        public int GetTroublemakerTotalScore()
        {
            return _contributions.Values
                .Where(u => u.Faction == "Troublemaker")
                .Sum(u => u.TotalScore);
        }
        
        /// <summary>
        /// 获取参与人数
        /// </summary>
        public int GetParticipantCount()
        {
            return _contributions.Count;
        }
        
        /// <summary>
        /// 获取总评论数
        /// </summary>
        public int GetTotalCommentCount()
        {
            return _contributions.Values.Sum(u => u.CommentCount);
        }
        
        /// <summary>
        /// 获取总点赞数
        /// </summary>
        public int GetTotalLikeCount()
        {
            return _contributions.Values.Sum(u => u.LikeCount);
        }
        
        /// <summary>
        /// 获取总礼物价值
        /// </summary>
        public long GetTotalGiftValue()
        {
            return _contributions.Values.Sum(u => (long)u.GiftValue);
        }
        
        #endregion
        
        #region API 数据导出
        
        /// <summary>
        /// 导出排行榜数据为官方 API 格式
        /// </summary>
        /// <param name="topN">导出前 N 名（最大 150）</param>
        public List<RankListItem> ExportToRankList(int topN = 150)
        {
            RefreshRankings();
            
            var result = new List<RankListItem>();
            var count = Math.Min(topN, _overallRanking.Count);
            
            for (int i = 0; i < count; i++)
            {
                var user = _overallRanking[i];
                result.Add(new RankListItem
                {
                    open_id = user.UserId,
                    nick_name = user.UserName,
                    score = user.TotalScore,
                    rank = i + 1,
                    winning_streak_count = 0, // 本游戏不追踪连胜
                    winning_points = user.TotalScore,
                    group_id = user.Faction
                });
            }
            
            return result;
        }
        
        /// <summary>
        /// 导出弹幕统计数据
        /// </summary>
        /// <param name="gameId">对局ID</param>
        /// <param name="duration">对局时长</param>
        public BarrageReportData ExportBarrageData(string gameId, float duration)
        {
            return new BarrageReportData
            {
                game_id = gameId,
                comment_count = GetTotalCommentCount(),
                like_count = GetTotalLikeCount(),
                gift_value = GetTotalGiftValue(),
                participant_count = GetParticipantCount(),
                duration = duration
            };
        }
        
        #endregion
        
        /// <summary>
        /// 重置本局数据
        /// </summary>
        public void Reset()
        {
            _contributions.Clear();
            _guardianRanking.Clear();
            _troublemakerRanking.Clear();
            _overallRanking.Clear();
            _currentMVP = null;
            _rankingDirty = true;
        }
        
        /// <summary>
        /// 关闭管理器
        /// </summary>
        public void Shutdown()
        {
            UnsubscribeEvents();
            Reset();
        }
    }
}
