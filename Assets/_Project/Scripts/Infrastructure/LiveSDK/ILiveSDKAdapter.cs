using System;

namespace BlockParty.Infrastructure.LiveSDK
{
    /// <summary>
    /// 直播 SDK 抽象接口
    /// 定义游戏所需的最小 SDK 能力集合
    /// </summary>
    public interface ILiveSDKAdapter
    {
        /// <summary>是否已连接</summary>
        bool IsConnected { get; }

        /// <summary>当前直播间在线人数</summary>
        int OnlineViewerCount { get; }

        /// <summary>初始化 SDK</summary>
        void Initialize(string appId);

        /// <summary>连接直播间</summary>
        void Connect();

        /// <summary>断开连接</summary>
        void Disconnect();

        /// <summary>每帧更新（Mock 用于检测键盘输入）</summary>
        void Update();

        /// <summary>收到礼物</summary>
        event Action<GiftData> OnGiftReceived;

        /// <summary>收到评论</summary>
        event Action<CommentData> OnCommentReceived;

        /// <summary>收到点赞</summary>
        event Action<LikeData> OnLikeReceived;

        /// <summary>收到选队（小摇杆/快捷选队）</summary>
        event Action<TeamData> OnTeamReceived;
        
        /// <summary>用户进入直播间</summary>
        event Action<UserEnterData> OnUserEnter;
        
        /// <summary>用户离开直播间</summary>
        event Action<UserLeaveData> OnUserLeave;
    }
    
    // ===== 数据结构 =====
    
    public struct GiftData
    {
        public string UserId;
        public string UserName;
        public string GiftId;
        public string GiftName;
        public int GiftValue;
        public int Count;
    }
    
    public struct CommentData
    {
        public string UserId;
        public string UserName;
        public string Content;
    }
    
    public struct LikeData
    {
        public string UserId;
        public int LikeCount;
    }
    
    public struct TeamData
    {
        public string UserId;
        public string UserName;
        public string GroupId;
    }
    
    public struct UserEnterData
    {
        public string UserId;
        public string UserName;
        public string AvatarUrl;
    }
    
    public struct UserLeaveData
    {
        public string UserId;
        public string UserName;
    }
}
