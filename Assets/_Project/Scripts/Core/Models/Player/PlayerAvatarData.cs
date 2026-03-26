using System;

namespace BlockParty.Core.Models.Player
{
    /// <summary>
    /// 玩家头像数据
    /// 代表一个直播间观众的信息，用于在UI两侧显示
    /// </summary>
    [Serializable]
    public class PlayerAvatarData
    {
        /// <summary>抖音用户ID（唯一标识）</summary>
        public string UserId { get; set; }
        
        /// <summary>用户昵称</summary>
        public string DisplayName { get; set; }
        
        /// <summary>头像图片URL</summary>
        public string AvatarUrl { get; set; }
        
        /// <summary>所在侧（左/右）</summary>
        public Side Side { get; set; }
        
        /// <summary>在该侧的槽位索引（从上到下 0,1,2...）</summary>
        public int SlotIndex { get; set; }
        
        /// <summary>最后活跃时间（用于超时移除）</summary>
        public float LastActiveTime { get; set; }
        
        /// <summary>累计贡献值（礼物价值总和）</summary>
        public int Contribution { get; set; }
        
        /// <summary>是否为VIP用户（可选扩展）</summary>
        public bool IsVIP { get; set; }
        
        public PlayerAvatarData(string userId, string displayName, string avatarUrl, Side side, int slotIndex)
        {
            UserId = userId;
            DisplayName = displayName;
            AvatarUrl = avatarUrl;
            Side = side;
            SlotIndex = slotIndex;
            LastActiveTime = UnityEngine.Time.time;
            Contribution = 0;
            IsVIP = false;
        }
        
        /// <summary>
        /// 更新活跃时间
        /// </summary>
        public void Touch()
        {
            LastActiveTime = UnityEngine.Time.time;
        }
        
        /// <summary>
        /// 增加贡献值
        /// </summary>
        public void AddContribution(int value)
        {
            Contribution += value;
            Touch();
        }
        
        public override string ToString()
        {
            return $"Player[{UserId}] {DisplayName} ({Side} #{SlotIndex}) contrib={Contribution}";
        }
    }
    
    /// <summary>
    /// 玩家所在侧
    /// </summary>
    public enum Side
    {
        Left,
        Right
    }
}