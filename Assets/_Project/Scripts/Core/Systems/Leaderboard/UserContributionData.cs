using System;

namespace BlockParty.Core.Systems.Leaderboard
{
    /// <summary>
    /// 用户贡献数据
    /// 记录单个用户在本局的所有互动贡献
    /// </summary>
    [Serializable]
    public class UserContributionData
    {
        public string UserId;
        public string UserName;
        public string Faction;  // "Guardian" / "Troublemaker"
        
        // 原始贡献数据
        public int GiftValue;       // 礼物总价值（抖币）
        public int GiftCount;       // 礼物次数
        public int CommentCount;    // 评论次数
        public int LikeCount;       // 点赞次数
        
        // 计算得分（用于排名）
        public int TotalScore => CalculateScore();
        
        /// <summary>
        /// 计算贡献总分
        /// 礼物价值权重最高，评论和点赞为辅助
        /// </summary>
        private int CalculateScore()
        {
            // 礼物: 1抖币 = 10分
            // 评论: 每条 = 5分
            // 点赞: 每100赞 = 1分
            return GiftValue * 10 + CommentCount * 5 + LikeCount / 100;
        }
        
        /// <summary>
        /// 添加礼物贡献
        /// </summary>
        public void AddGift(int value, int count = 1)
        {
            GiftValue += value * count;
            GiftCount += count;
        }
        
        /// <summary>
        /// 添加评论贡献
        /// </summary>
        public void AddComment()
        {
            CommentCount++;
        }
        
        /// <summary>
        /// 添加点赞贡献
        /// </summary>
        public void AddLikes(int count)
        {
            LikeCount += count;
        }
        
        /// <summary>
        /// 重置数据
        /// </summary>
        public void Reset()
        {
            GiftValue = 0;
            GiftCount = 0;
            CommentCount = 0;
            LikeCount = 0;
        }
        
        public override string ToString()
        {
            return $"{UserName}[{Faction}]: Score={TotalScore} (Gift={GiftValue}, Comment={CommentCount}, Like={LikeCount})";
        }
    }
}
