using System;
using System.Collections.Generic;

namespace BlockParty.Infrastructure.LiveSDK
{
    /// <summary>
    /// 排行榜 API 接口
    /// 对接抖音官方排行榜系统
    /// 参考文档: https://developer.open-douyin.com/docs/resource/zh-CN/interaction/develop/server/live-room-scope/user-scores-rank
    /// </summary>
    public interface ILeaderboardAPI
    {
        /// <summary>
        /// 上传世界榜单列表数据
        /// API: gaming_con/world_rank/upload_rank_list
        /// </summary>
        /// <param name="rankList">排行榜数据列表（最多 Top 150）</param>
        /// <param name="worldRankVersion">榜单版本（可选，不传则上传到当前生效版本）</param>
        /// <param name="isOnlineVersion">是否线上版本，false 为测试数据</param>
        /// <param name="callback">完成回调</param>
        void UploadRankList(List<RankListItem> rankList, string worldRankVersion = null, 
            bool isOnlineVersion = false, Action<ApiResponse> callback = null);
        
        /// <summary>
        /// 上报用户战绩数据
        /// </summary>
        /// <param name="records">用户战绩列表</param>
        /// <param name="callback">完成回调</param>
        void UploadUserRecords(List<UserRecordData> records, Action<ApiResponse> callback = null);
        
        /// <summary>
        /// 上报弹幕数据（用户互动统计）
        /// </summary>
        /// <param name="barrageData">弹幕统计数据</param>
        /// <param name="callback">完成回调</param>
        void ReportBarrageData(BarrageReportData barrageData, Action<ApiResponse> callback = null);
        
        /// <summary>
        /// 获取排行榜数据（从服务端）
        /// </summary>
        /// <param name="rankType">榜单类型</param>
        /// <param name="count">获取数量</param>
        /// <param name="callback">回调</param>
        void FetchRankList(RankType rankType, int count, Action<List<RankListItem>> callback);
    }
    
    #region 枚举类型
    
    /// <summary>
    /// 榜单类型
    /// </summary>
    public enum RankType
    {
        /// <summary>当局排行</summary>
        Current,
        /// <summary>周榜</summary>
        Weekly,
        /// <summary>总榜</summary>
        Total
    }
    
    #endregion
    
    #region 请求数据结构
    
    /// <summary>
    /// 排行榜条目（符合官方 rank_list 结构）
    /// 参考: gaming_con/world_rank/upload_rank_list
    /// </summary>
    [Serializable]
    public class RankListItem
    {
        /// <summary>用户 OpenID（必填）</summary>
        public string open_id;
        
        /// <summary>用户昵称（本地使用）</summary>
        public string nick_name;
        
        /// <summary>用户头像URL（本地使用）</summary>
        public string avatar_url;
        
        /// <summary>分数（必填）</summary>
        public long score;
        
        /// <summary>排名（必填）</summary>
        public long rank;
        
        /// <summary>连胜次数（必填）</summary>
        public long winning_streak_count;
        
        /// <summary>获胜积分（必填）</summary>
        public long winning_points;
        
        /// <summary>阵营/分组ID（扩展字段）</summary>
        public string group_id;
    }
    
    /// <summary>
    /// 用户战绩数据
    /// </summary>
    [Serializable]
    public class UserRecordData
    {
        /// <summary>用户 OpenID</summary>
        public string open_id;
        
        /// <summary>用户昵称</summary>
        public string nick_name;
        
        /// <summary>游戏场次</summary>
        public int game_count;
        
        /// <summary>获胜场次</summary>
        public int win_count;
        
        /// <summary>总积分</summary>
        public long total_score;
        
        /// <summary>最高分</summary>
        public long best_score;
        
        /// <summary>当前连胜</summary>
        public int current_streak;
        
        /// <summary>最高连胜</summary>
        public int best_streak;
    }
    
    /// <summary>
    /// 弹幕数据上报
    /// </summary>
    [Serializable]
    public class BarrageReportData
    {
        /// <summary>对局ID</summary>
        public string game_id;
        
        /// <summary>总评论数</summary>
        public int comment_count;
        
        /// <summary>总点赞数</summary>
        public int like_count;
        
        /// <summary>总礼物价值</summary>
        public long gift_value;
        
        /// <summary>参与用户数</summary>
        public int participant_count;
        
        /// <summary>对局时长（秒）</summary>
        public float duration;
    }
    
    /// <summary>
    /// 上传榜单请求体（符合官方结构）
    /// </summary>
    [Serializable]
    public class UploadRankListRequest
    {
        /// <summary>玩法ID（必填）</summary>
        public string app_id;
        
        /// <summary>是否线上版本，默认 false（测试数据）</summary>
        public bool is_online_version;
        
        /// <summary>榜单版本（可选）</summary>
        public string world_rank_version;
        
        /// <summary>排行榜数据列表（最多 Top 150）</summary>
        public List<RankListItem> rank_list;
    }
    
    #endregion
    
    #region 响应数据结构
    
    /// <summary>
    /// API 响应（符合官方响应结构）
    /// </summary>
    [Serializable]
    public class ApiResponse
    {
        /// <summary>错误码，0 表示成功</summary>
        public int err_no;
        
        /// <summary>错误信息</summary>
        public string err_msg;
        
        /// <summary>是否成功</summary>
        public bool IsSuccess => err_no == 0;
    }
    
    #endregion
}
