using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using ByteDance.LiveOpenSdk;
using ByteDance.LiveOpenSdk.Push;
using ByteDance.LiveOpenSdk.Report;
using ByteDance.LiveOpenSdk.Room;
using ByteDance.LiveOpenSdk.Runtime;
using ByteDance.LiveOpenSdk.Utilities;

namespace BlockParty.Infrastructure.LiveSDK
{
    /// <summary>
    /// 真实 ByteDance LiveOpenSdk 适配器
    /// 通过指令直推模式接收直播间互动消息（礼物、评论、点赞、选队）
    /// </summary>
    public class LiveOpenSdkAdapter : ILiveSDKAdapter
    {
        private ILiveOpenSdk _sdk;
        private IMessagePushService _pushService;
        private IMessageAckService _ackService;
        private IRoomInfoService _roomInfoService;

        private bool _isConnected;
        private bool _isInitialized;

        public bool IsConnected => _isConnected;

        /// <summary>在线人数（从 SDK 房间信息获取，暂返回默认值）</summary>
        public int OnlineViewerCount { get; private set; } = 100;

        public event Action<GiftData> OnGiftReceived;
        public event Action<CommentData> OnCommentReceived;
        public event Action<LikeData> OnLikeReceived;
        public event Action<TeamData> OnTeamReceived;
        public event Action<UserEnterData> OnUserEnter;
        public event Action<UserLeaveData> OnUserLeave;

        public void Initialize(string appId)
        {
            try
            {
                _sdk = LiveOpenSdk.Instance;

                // 将 SDK 的事件触发线程设置为 Unity 主线程
                _sdk.DefaultSynchronizationContext = SynchronizationContext.Current;

                _sdk.Initialize(appId);

                _roomInfoService = _sdk.GetRoomInfoService();
                _pushService = _sdk.GetMessagePushService();
                _ackService = _sdk.GetMessageAckService();

                _isInitialized = true;
                Debug.Log($"[LiveOpenSdkAdapter] SDK 初始化成功, appId: {appId}");
            }
            catch (Exception e)
            {
                _isInitialized = false;
                Debug.LogError($"[LiveOpenSdkAdapter] SDK 初始化失败: {e.Message}");
            }
        }

        public void Connect()
        {
            if (!_isInitialized)
            {
                Debug.LogError("[LiveOpenSdkAdapter] SDK 未初始化，无法连接");
                return;
            }

            // 启动异步连接流程
            ConnectAsync();
        }

        private async void ConnectAsync()
        {
            try
            {
                // 1. 等待直播间信息就绪
                Debug.Log("[LiveOpenSdkAdapter] 等待直播间信息...");
                await _roomInfoService.WaitForRoomInfoAsync();
                Debug.Log($"[LiveOpenSdkAdapter] 直播间信息已就绪, RoomId: {_roomInfoService.RoomInfo.RoomId}");

                // 2. 注册消息回调
                _pushService.OnMessage -= OnPushMessage;
                _pushService.OnMessage += OnPushMessage;

                _pushService.OnConnectionStateChanged -= OnConnectionStateChanged;
                _pushService.OnConnectionStateChanged += OnConnectionStateChanged;

                // 3. 开启需要的消息推送任务
                var msgTypes = new[]
                {
                    PushMessageTypes.LiveGift,
                    PushMessageTypes.LiveComment,
                    PushMessageTypes.LiveLike,
                    PushMessageTypes.LiveTeam
                };
                await Task.WhenAll(msgTypes.Select(StartPushSafe));

                _isConnected = true;
                Debug.Log("[LiveOpenSdkAdapter] 指令直推连接成功，开始接收互动消息");
            }
            catch (OperationCanceledException)
            {
                Debug.LogWarning("[LiveOpenSdkAdapter] 连接已取消（SDK 销毁或超过重试次数）");
            }
            catch (Exception e)
            {
                Debug.LogError($"[LiveOpenSdkAdapter] 连接失败: {e.Message}");
            }
        }

        private async Task StartPushSafe(string msgType)
        {
            try
            {
                await _pushService.StartPushTaskAsync(msgType);
                Debug.Log($"[LiveOpenSdkAdapter] 开启 {msgType} 推送任务成功");
            }
            catch (Exception e)
            {
                Debug.LogError($"[LiveOpenSdkAdapter] 开启 {msgType} 推送任务失败: {e.Message}");
            }
        }

        public void Disconnect()
        {
            if (!_isInitialized) return;

            try
            {
                // 取消消息订阅
                if (_pushService != null)
                {
                    _pushService.OnMessage -= OnPushMessage;
                    _pushService.OnConnectionStateChanged -= OnConnectionStateChanged;

                    // 停止推送任务（fire-and-forget）
                    StopPushSafe(PushMessageTypes.LiveGift);
                    StopPushSafe(PushMessageTypes.LiveComment);
                    StopPushSafe(PushMessageTypes.LiveLike);
                    StopPushSafe(PushMessageTypes.LiveTeam);
                }

                _isConnected = false;
                Debug.Log("[LiveOpenSdkAdapter] 已断开连接");
            }
            catch (Exception e)
            {
                Debug.LogError($"[LiveOpenSdkAdapter] 断开连接失败: {e.Message}");
            }
        }

        private async void StopPushSafe(string msgType)
        {
            try
            {
                await _pushService.StopPushTaskAsync(msgType);
            }
            catch (Exception)
            {
                // 静默忽略，断开时 stop 失败不影响主流程
            }
        }

        public void Update()
        {
            // 真实 SDK 通过回调推送事件，无需轮询
        }

        // ===== SDK 消息分发 =====

        private void OnPushMessage(IPushMessage message)
        {
            try
            {
                switch (message)
                {
                    case IGiftMessage gift:
                        OnGiftReceived?.Invoke(new GiftData
                        {
                            UserId = gift.Sender.OpenId,
                            UserName = gift.Sender.Nickname,
                            GiftId = gift.SecGiftId,
                            GiftName = "", // SDK 不直接提供礼物名，由 InteractionPresenter 根据价值判断等级
                            GiftValue = (int)gift.GiftValue, // 单位：分
                            Count = (int)gift.GiftCount
                        });
                        break;

                    case ICommentMessage comment:
                        OnCommentReceived?.Invoke(new CommentData
                        {
                            UserId = comment.Sender.OpenId,
                            UserName = comment.Sender.Nickname,
                            Content = comment.Content
                        });
                        break;

                    case ILikeMessage like:
                        OnLikeReceived?.Invoke(new LikeData
                        {
                            UserId = like.Sender.OpenId,
                            LikeCount = (int)like.LikeCount
                        });
                        break;

                    case ITeamMessage team:
                        // 小摇杆选队消息 → 独立事件，由 FactionTracker 直接处理阵营分配
                        OnTeamReceived?.Invoke(new TeamData
                        {
                            UserId = team.Sender.OpenId,
                            UserName = team.Sender.Nickname,
                            GroupId = team.GroupId
                        });
                        break;
                }

                // 完成指令渲染后发送履约上报
                _ackService?.ReportAck(message);
            }
            catch (Exception e)
            {
                Debug.LogError($"[LiveOpenSdkAdapter] 处理消息异常: {e.Message}");
            }
        }

        private void OnConnectionStateChanged(ConnectionState state)
        {
            _isConnected = state == ConnectionState.Connected;
            Debug.Log($"[LiveOpenSdkAdapter] 推送连接状态: {state}");
        }
    }
}
