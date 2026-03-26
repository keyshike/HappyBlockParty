using System;
using UnityEngine;

namespace BlockParty.Infrastructure.LiveSDK
{
    /// <summary>
    /// 模拟 SDK 适配器（Editor 测试用）
    /// 通过键盘快捷键模拟直播间事件
    ///
    /// 键盘映射：
    ///   1-8           礼物 LV1-8
    ///   Numpad 0-6    评论方块 I/L/J/S/Z/T/O
    ///   C             随机形状评论
    ///   L             +100 点赞
    ///   Shift+L       +1000 点赞
    /// </summary>
    public class MockLiveSDKAdapter : ILiveSDKAdapter
    {
        private bool _isConnected;
        private int _mockUserCounter;
        private int _shapeIndex;

        // 各等级对应的 Mock 礼物 ID
        private static readonly string[] LevelGiftIds =
        {
            "mock_gift_lv1", "mock_gift_lv2", "mock_gift_lv3", "mock_gift_lv4",
            "mock_gift_lv5", "mock_gift_lv6", "mock_gift_lv7", "mock_gift_lv8"
        };
        private static readonly string[] LevelGiftNames =
        {
            "小星星", "玫瑰花", "加速火箭", "守护炸弹",
            "超级礼花", "传奇宝箱", "至尊王冠", "终极大招"
        };
        private static readonly int[] LevelPriceMap = { 10, 90, 490, 990, 5200, 9990, 100000, 500000 };

        // 评论方块形状
        private static readonly string[] ShapeIds = { "I", "L", "J", "S", "Z", "T", "O" };

        public bool IsConnected => _isConnected;

        /// <summary>模拟在线人数（默认100，可通过键盘 +/- 调节）</summary>
        public int OnlineViewerCount { get; set; } = 100;

        public event Action<GiftData> OnGiftReceived;
        public event Action<CommentData> OnCommentReceived;
        public event Action<LikeData> OnLikeReceived;
        public event Action<TeamData> OnTeamReceived;
        public event Action<UserEnterData> OnUserEnter;
        public event Action<UserLeaveData> OnUserLeave;

        public void Initialize(string appId)
        {
            Debug.Log("[MockSDK] Initialized (Mock mode).");
        }

        public void Connect()
        {
            _isConnected = true;
            Debug.Log("[MockSDK] Connected (Mock mode). Keyboard: 1-8=Gift, Numpad/C=Comment, L=Like");
        }

        public void Disconnect()
        {
            _isConnected = false;
            Debug.Log("[MockSDK] Disconnected.");
        }

        public void Update()
        {
            if (!_isConnected) return;

            bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

            // 数字键 1-8：礼物 LV1-8
            for (int i = 0; i < 8; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                {
                    SimulateGift(i + 1);
                }
            }

            // Numpad 0-6：指定形状评论
            for (int i = 0; i < 7; i++)
            {
                if (Input.GetKeyDown(KeyCode.Keypad0 + i))
                {
                    SimulateComment(ShapeIds[i]);
                }
            }
            
            // U：模拟用户进入
            if (Input.GetKeyDown(KeyCode.U))
            {
                SimulateUserEnter();
            }
            
            // I：模拟用户离开
            if (Input.GetKeyDown(KeyCode.I))
            {
                SimulateUserLeave();
            }

            // C：随机形状评论（循环）
            if (Input.GetKeyDown(KeyCode.C))
            {
                SimulateComment(ShapeIds[_shapeIndex % ShapeIds.Length]);
                _shapeIndex++;
            }

            // L：点赞
            if (Input.GetKeyDown(KeyCode.L))
            {
                SimulateLike(shift ? 1000 : 100);
            }

            // +/-：调节模拟在线人数
            if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus))
            {
                OnlineViewerCount = Mathf.Min(OnlineViewerCount + 50, 100000);
                Debug.Log($"[MockSDK] Online viewers: {OnlineViewerCount}");
            }
            if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus))
            {
                OnlineViewerCount = Mathf.Max(OnlineViewerCount - 50, 1);
                Debug.Log($"[MockSDK] Online viewers: {OnlineViewerCount}");
            }
        }

        private void SimulateGift(int level)
        {
            _mockUserCounter++;
            string userName = $"MockUser_{_mockUserCounter}";

            var data = new GiftData
            {
                UserId = $"mock_{_mockUserCounter}",
                UserName = userName,
                GiftId = LevelGiftIds[level - 1],
                GiftName = LevelGiftNames[level - 1],
                GiftValue = LevelPriceMap[level - 1],
                Count = 1
            };

            Debug.Log($"[MockSDK] Gift: {userName} sent Lv{level} {data.GiftName} id={data.GiftId}");
            OnGiftReceived?.Invoke(data);
        }

        private void SimulateComment(string shapeId)
        {
            _mockUserCounter++;
            string userName = $"MockUser_{_mockUserCounter}";

            var data = new CommentData
            {
                UserId = $"mock_{_mockUserCounter}",
                UserName = userName,
                Content = shapeId
            };

            Debug.Log($"[MockSDK] Comment: {userName} said \"{shapeId}\"");
            OnCommentReceived?.Invoke(data);
        }

        private void SimulateLike(int count)
        {
            _mockUserCounter++;
            var data = new LikeData
            {
                UserId = $"mock_{_mockUserCounter}",
                LikeCount = count
            };

            Debug.Log($"[MockSDK] Like: +{count} likes");
            OnLikeReceived?.Invoke(data);
        }

        /// <summary>手动触发礼物事件（供测试脚本直接调用）</summary>
        public void InjectGift(GiftData data) => OnGiftReceived?.Invoke(data);
        /// <summary>手动触发评论事件</summary>
        public void InjectComment(CommentData data) => OnCommentReceived?.Invoke(data);
        /// <summary>手动触发点赞事件</summary>
        public void InjectLike(LikeData data) => OnLikeReceived?.Invoke(data);
        /// <summary>手动触发选队事件</summary>
        public void InjectTeam(TeamData data) => OnTeamReceived?.Invoke(data);
        /// <summary>手动触发用户进入事件</summary>
        public void InjectUserEnter(UserEnterData data) => OnUserEnter?.Invoke(data);
        /// <summary>手动触发用户离开事件</summary>
        public void InjectUserLeave(UserLeaveData data) => OnUserLeave?.Invoke(data);

        /// <summary>获取指定等级的 Mock 礼物 ID（供 GameConfig 初始化映射）</summary>
        public static string GetMockGiftId(int level)
        {
            if (level >= 1 && level <= LevelGiftIds.Length)
                return LevelGiftIds[level - 1];
            return "";
        }
        
        // ===== 用户进出场模拟 =====
        
        private void SimulateUserEnter()
        {
            _mockUserCounter++;
            string userName = $"MockUser_{_mockUserCounter}";
            
            var data = new UserEnterData
            {
                UserId = $"mock_{_mockUserCounter}",
                UserName = userName,
                AvatarUrl = $"https://example.com/avatar/{_mockUserCounter}.png"
            };
            
            Debug.Log($"[MockSDK] User entered: {userName}");
            OnUserEnter?.Invoke(data);
        }
        
        private void SimulateUserLeave()
        {
            if (_mockUserCounter <= 0) return;
            
            string userName = $"MockUser_{_mockUserCounter}";
            var data = new UserLeaveData
            {
                UserId = $"mock_{_mockUserCounter}",
                UserName = userName
            };
            
            Debug.Log($"[MockSDK] User left: {userName}");
            OnUserLeave?.Invoke(data);
            _mockUserCounter = Mathf.Max(0, _mockUserCounter - 1);
        }
    }
}
