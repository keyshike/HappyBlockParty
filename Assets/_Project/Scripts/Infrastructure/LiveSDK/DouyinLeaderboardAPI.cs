using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace BlockParty.Infrastructure.LiveSDK
{
    /// <summary>
    /// 抖音官方排行榜 API 实现
    /// 对接抖音直播互动进阶能力 - 用户战绩与排行榜
    /// 文档: https://developer.open-douyin.com/docs/resource/zh-CN/interaction/develop/server/live-room-scope/user-scores-rank
    /// </summary>
    public class DouyinLeaderboardAPI : ILeaderboardAPI
    {
        #region 常量定义
        
        /// <summary>API 基础 URL</summary>
        private const string BaseUrl = "https://webcast.bytedance.com/api/gaming_con/";
        
        /// <summary>上传世界榜单列表数据</summary>
        private const string UploadRankListEndpoint = "world_rank/upload_rank_list";
        
        /// <summary>上传用户战绩数据</summary>
        private const string UploadUserRecordsEndpoint = "user_record/upload";
        
        /// <summary>弹幕数据上报</summary>
        private const string BarrageReportEndpoint = "barrage/report";
        
        /// <summary>获取排行榜数据</summary>
        private const string FetchRankListEndpoint = "world_rank/query";
        
        /// <summary>接口限流 QPS</summary>
        private const int RateLimitQPS = 5;
        
        #endregion
        
        #region 私有字段
        
        private readonly string _appId;
        private readonly string _accessToken;
        private readonly MonoBehaviour _coroutineRunner;
        private float _lastRequestTime;
        
        #endregion
        
        #region 构造函数
        
        /// <summary>
        /// 创建抖音排行榜 API 实例
        /// </summary>
        /// <param name="appId">玩法 ID（必填）</param>
        /// <param name="accessToken">访问令牌（调用 token 接口生成）</param>
        /// <param name="coroutineRunner">协程执行器（用于异步请求）</param>
        public DouyinLeaderboardAPI(string appId, string accessToken, MonoBehaviour coroutineRunner = null)
        {
            _appId = appId;
            _accessToken = accessToken;
            _coroutineRunner = coroutineRunner;
            
            if (string.IsNullOrEmpty(_appId))
            {
                Debug.LogWarning("[DouyinLeaderboardAPI] app_id is required");
            }
            if (string.IsNullOrEmpty(_accessToken))
            {
                Debug.LogWarning("[DouyinLeaderboardAPI] access_token is required");
            }
        }
        
        #endregion
        
        #region ILeaderboardAPI 实现
        
        /// <summary>
        /// 上传世界榜单列表数据
        /// POST https://webcast.bytedance.com/api/gaming_con/world_rank/upload_rank_list
        /// </summary>
        public void UploadRankList(List<RankListItem> rankList, string worldRankVersion = null, 
            bool isOnlineVersion = false, Action<ApiResponse> callback = null)
        {
            if (rankList == null || rankList.Count == 0)
            {
                Debug.LogWarning("[DouyinLeaderboardAPI] UploadRankList: rank_list is empty");
                callback?.Invoke(new ApiResponse { err_no = -1, err_msg = "rank_list is empty" });
                return;
            }
            
            // 限制最多 150 条
            if (rankList.Count > 150)
            {
                Debug.LogWarning($"[DouyinLeaderboardAPI] UploadRankList: truncating to 150 items (was {rankList.Count})");
                rankList = rankList.GetRange(0, 150);
            }
            
            // 构建请求体
            var request = new UploadRankListRequest
            {
                app_id = _appId,
                is_online_version = isOnlineVersion,
                world_rank_version = worldRankVersion,
                rank_list = rankList
            };
            
            var json = JsonUtility.ToJson(request);
            Debug.Log($"[DouyinLeaderboardAPI] UploadRankList: {rankList.Count} items, online={isOnlineVersion}");
            
            PostRequest(UploadRankListEndpoint, json, callback);
        }
        
        /// <summary>
        /// 上报用户战绩数据
        /// </summary>
        public void UploadUserRecords(List<UserRecordData> records, Action<ApiResponse> callback = null)
        {
            if (records == null || records.Count == 0)
            {
                Debug.LogWarning("[DouyinLeaderboardAPI] UploadUserRecords: records is empty");
                callback?.Invoke(new ApiResponse { err_no = -1, err_msg = "records is empty" });
                return;
            }
            
            var wrapper = new UserRecordsWrapper
            {
                app_id = _appId,
                records = records
            };
            
            var json = JsonUtility.ToJson(wrapper);
            Debug.Log($"[DouyinLeaderboardAPI] UploadUserRecords: {records.Count} users");
            
            PostRequest(UploadUserRecordsEndpoint, json, callback);
        }
        
        /// <summary>
        /// 上报弹幕数据（互动统计）
        /// </summary>
        public void ReportBarrageData(BarrageReportData barrageData, Action<ApiResponse> callback = null)
        {
            if (barrageData == null)
            {
                Debug.LogWarning("[DouyinLeaderboardAPI] ReportBarrageData: data is null");
                callback?.Invoke(new ApiResponse { err_no = -1, err_msg = "data is null" });
                return;
            }
            
            var wrapper = new BarrageReportWrapper
            {
                app_id = _appId,
                data = barrageData
            };
            
            var json = JsonUtility.ToJson(wrapper);
            Debug.Log($"[DouyinLeaderboardAPI] ReportBarrageData: comments={barrageData.comment_count}, " +
                     $"likes={barrageData.like_count}, gifts={barrageData.gift_value}");
            
            PostRequest(BarrageReportEndpoint, json, callback);
        }
        
        /// <summary>
        /// 获取排行榜数据
        /// </summary>
        public void FetchRankList(RankType rankType, int count, Action<List<RankListItem>> callback)
        {
            var typeStr = rankType switch
            {
                RankType.Current => "current",
                RankType.Weekly => "weekly",
                RankType.Total => "total",
                _ => "current"
            };
            
            var queryParams = $"?app_id={_appId}&type={typeStr}&count={count}";
            Debug.Log($"[DouyinLeaderboardAPI] FetchRankList: type={typeStr}, count={count}");
            
            GetRequest(FetchRankListEndpoint + queryParams, response =>
            {
                if (response != null && response.IsSuccess)
                {
                    // 解析响应中的 rank_list
                    // 实际实现需要根据响应格式解析
                    callback?.Invoke(new List<RankListItem>());
                }
                else
                {
                    Debug.LogWarning($"[DouyinLeaderboardAPI] FetchRankList failed: {response?.err_msg}");
                    callback?.Invoke(new List<RankListItem>());
                }
            });
        }
        
        #endregion
        
        #region HTTP 请求方法
        
        /// <summary>
        /// 发送 POST 请求
        /// </summary>
        private void PostRequest(string endpoint, string jsonBody, Action<ApiResponse> callback)
        {
            if (_coroutineRunner == null)
            {
                // 无协程执行器时，仅打印日志
                Debug.Log($"[DouyinLeaderboardAPI] POST {BaseUrl}{endpoint}");
                Debug.Log($"[DouyinLeaderboardAPI] Body: {jsonBody}");
                callback?.Invoke(new ApiResponse { err_no = 0, err_msg = "Mock success (no coroutine runner)" });
                return;
            }
            
            _coroutineRunner.StartCoroutine(PostRequestCoroutine(endpoint, jsonBody, callback));
        }
        
        /// <summary>
        /// POST 请求协程
        /// </summary>
        private IEnumerator PostRequestCoroutine(string endpoint, string jsonBody, Action<ApiResponse> callback)
        {
            // 限流检查
            yield return CheckRateLimit();
            
            var url = BaseUrl + endpoint;
            var bodyBytes = Encoding.UTF8.GetBytes(jsonBody);
            
            using var request = new UnityWebRequest(url, "POST");
            request.uploadHandler = new UploadHandlerRaw(bodyBytes);
            request.downloadHandler = new DownloadHandlerBuffer();
            
            // 设置请求头（符合官方要求）
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("X-Token", _accessToken);
            
            Debug.Log($"[DouyinLeaderboardAPI] POST {url}");
            
            yield return request.SendWebRequest();
            
            _lastRequestTime = Time.time;
            
            ApiResponse response;
            if (request.result == UnityWebRequest.Result.Success)
            {
                var responseText = request.downloadHandler.text;
                Debug.Log($"[DouyinLeaderboardAPI] Response: {responseText}");
                
                try
                {
                    response = JsonUtility.FromJson<ApiResponse>(responseText);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[DouyinLeaderboardAPI] Parse error: {e.Message}");
                    response = new ApiResponse { err_no = -1, err_msg = "Parse error" };
                }
            }
            else
            {
                Debug.LogError($"[DouyinLeaderboardAPI] Request failed: {request.error}");
                response = new ApiResponse 
                { 
                    err_no = (int)request.responseCode, 
                    err_msg = request.error 
                };
            }
            
            // 处理常见错误码
            HandleErrorCode(response);
            
            callback?.Invoke(response);
        }
        
        /// <summary>
        /// 发送 GET 请求
        /// </summary>
        private void GetRequest(string endpoint, Action<ApiResponse> callback)
        {
            if (_coroutineRunner == null)
            {
                Debug.Log($"[DouyinLeaderboardAPI] GET {BaseUrl}{endpoint}");
                callback?.Invoke(new ApiResponse { err_no = 0, err_msg = "Mock success (no coroutine runner)" });
                return;
            }
            
            _coroutineRunner.StartCoroutine(GetRequestCoroutine(endpoint, callback));
        }
        
        /// <summary>
        /// GET 请求协程
        /// </summary>
        private IEnumerator GetRequestCoroutine(string endpoint, Action<ApiResponse> callback)
        {
            yield return CheckRateLimit();
            
            var url = BaseUrl + endpoint;
            
            using var request = UnityWebRequest.Get(url);
            request.SetRequestHeader("X-Token", _accessToken);
            
            Debug.Log($"[DouyinLeaderboardAPI] GET {url}");
            
            yield return request.SendWebRequest();
            
            _lastRequestTime = Time.time;
            
            ApiResponse response;
            if (request.result == UnityWebRequest.Result.Success)
            {
                var responseText = request.downloadHandler.text;
                Debug.Log($"[DouyinLeaderboardAPI] Response: {responseText}");
                
                try
                {
                    response = JsonUtility.FromJson<ApiResponse>(responseText);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[DouyinLeaderboardAPI] Parse error: {e.Message}");
                    response = new ApiResponse { err_no = -1, err_msg = "Parse error" };
                }
            }
            else
            {
                Debug.LogError($"[DouyinLeaderboardAPI] Request failed: {request.error}");
                response = new ApiResponse 
                { 
                    err_no = (int)request.responseCode, 
                    err_msg = request.error 
                };
            }
            
            callback?.Invoke(response);
        }
        
        /// <summary>
        /// 限流检查（5 QPS）
        /// </summary>
        private IEnumerator CheckRateLimit()
        {
            var interval = 1f / RateLimitQPS;
            var elapsed = Time.time - _lastRequestTime;
            
            if (elapsed < interval)
            {
                var waitTime = interval - elapsed;
                Debug.Log($"[DouyinLeaderboardAPI] Rate limiting, waiting {waitTime:F2}s");
                yield return new WaitForSeconds(waitTime);
            }
        }
        
        /// <summary>
        /// 处理错误码
        /// </summary>
        private void HandleErrorCode(ApiResponse response)
        {
            if (response.IsSuccess) return;
            
            switch (response.err_no)
            {
                case 40001:
                    Debug.LogError("[DouyinLeaderboardAPI] Error 40001: 参数错误 - 检查必传参数、玩法ID与token匹配性");
                    break;
                case 4014034:
                    Debug.LogError("[DouyinLeaderboardAPI] Error 4014034: 请求过于频繁 - 接口限流5QPS，请降低并发量");
                    break;
                case 40004:
                    Debug.LogError("[DouyinLeaderboardAPI] Error 40004: access_token过期 - 请重新生成access_token");
                    break;
                default:
                    Debug.LogWarning($"[DouyinLeaderboardAPI] Error {response.err_no}: {response.err_msg}");
                    break;
            }
        }
        
        #endregion
        
        #region 内部数据结构
        
        [Serializable]
        private class UserRecordsWrapper
        {
            public string app_id;
            public List<UserRecordData> records;
        }
        
        [Serializable]
        private class BarrageReportWrapper
        {
            public string app_id;
            public BarrageReportData data;
        }
        
        #endregion
    }
}
