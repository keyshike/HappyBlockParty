using System;
using UnityEngine;
using BlockParty.Configuration;
using BlockParty.Infrastructure.LiveSDK;
using BlockParty.Infrastructure.Events;
using BlockParty.Core.Systems.Interaction.Effects;
using BlockParty.Core.Systems.Leaderboard;

namespace BlockParty.Core.Systems.Interaction
{
    /// <summary>
    /// 交互系统主协调器
    /// 连接 SDK 适配器 → 效果管理器 → 游戏子系统
    /// 处理4类互动：评论、礼物、点赞、AI技能
    /// </summary>
    public class InteractionPresenter
    {
        private readonly ILiveSDKAdapter _sdkAdapter;
        private readonly EffectManager _effectManager;
        private readonly CommentHandler _commentHandler;
        private readonly LikeAccumulator _likeAccumulator;
        private readonly LeaderboardManager _leaderboardManager;
        private readonly InteractionContext _context;
        private readonly GameConfig _config;
        private readonly EventDispatcher _events;

        private bool _initialized;
        private float _commentCleanupTimer;

        /// <summary>效果管理器（只读访问）</summary>
        public EffectManager Effects => _effectManager;

        /// <summary>评论处理器（只读访问）</summary>
        public CommentHandler Comments => _commentHandler;

        /// <summary>点赞累积器（只读访问）</summary>
        public LikeAccumulator Likes => _likeAccumulator;

        /// <summary>排行榜管理器（只读访问）</summary>
        public LeaderboardManager Leaderboard => _leaderboardManager;

        /// <summary>SDK 适配器（只读访问）</summary>
        public ILiveSDKAdapter SDK => _sdkAdapter;

        public InteractionPresenter(
            ILiveSDKAdapter sdkAdapter,
            InteractionContext context,
            GameConfig config)
        {
            _sdkAdapter = sdkAdapter;
            _context = context;
            _config = config;
            _events = EventDispatcher.Instance;

            _effectManager = new EffectManager(context);
            _commentHandler = new CommentHandler(config.Comment, _effectManager);
            _likeAccumulator = new LikeAccumulator(config.Like, _effectManager);
            _leaderboardManager = new LeaderboardManager();
        }

        /// <summary>
        /// 初始化并连接 SDK
        /// </summary>
        public void Initialize()
        {
            if (_initialized) return;

            _sdkAdapter.OnGiftReceived += HandleGift;
            _sdkAdapter.OnCommentReceived += HandleComment;
            _sdkAdapter.OnLikeReceived += HandleLike;

            _sdkAdapter.Connect();

            _initialized = true;
            Debug.Log("[InteractionPresenter] Initialized.");
        }

        /// <summary>
        /// 每帧更新
        /// </summary>
        public void Update(float deltaTime)
        {
            if (!_initialized) return;

            _sdkAdapter.Update();
            _effectManager.Update(deltaTime);
            _likeAccumulator.Update(deltaTime);

            // 定期清理评论冷却记录
            _commentCleanupTimer += deltaTime;
            if (_commentCleanupTimer >= 30f)
            {
                _commentCleanupTimer = 0f;
                _commentHandler.CleanupCooldowns();
            }
        }

        /// <summary>
        /// 处理礼物事件
        /// </summary>
        private void HandleGift(GiftData data)
        {
            int level = _config.Gift.GetLevelByGiftId(data.GiftId);
            if (level == 0)
            {
                Debug.LogWarning($"[InteractionPresenter] Unknown gift ID: {data.GiftId}, ignored.");
                return;
            }

            var levelDef = _config.Gift.GetLevelDef(level);
            if (levelDef == null) return;

            IGameEffect effect = CreateGiftEffect(levelDef);
            if (effect != null)
            {
                _effectManager.AddEffect(effect, data.UserName);
            }

            _events.Publish(GameEventType.GiftReceived, new GiftReceivedEventData
            {
                UserId = data.UserId,
                UserName = data.UserName,
                GiftId = data.GiftId,
                GiftName = data.GiftName,
                GiftLevel = level,
                GiftValue = data.GiftValue,
                Count = data.Count,
                Faction = ""
            });

            Debug.Log($"[InteractionPresenter] Gift: {data.UserName} sent Lv{level} {data.GiftName}");
        }

        /// <summary>
        /// 处理评论事件 → CommentHandler
        /// </summary>
        private void HandleComment(CommentData data)
        {
            _commentHandler.HandleComment(data.UserId, data.Content);

            _events.Publish(GameEventType.CommentReceived, new CommentReceivedEventData
            {
                UserId = data.UserId,
                UserName = data.UserName,
                Content = data.Content
            });
        }

        /// <summary>
        /// 处理点赞事件 → LikeAccumulator
        /// </summary>
        private void HandleLike(LikeData data)
        {
            _likeAccumulator.AddLikes(data.UserId, data.LikeCount);
        }

        /// <summary>
        /// 根据礼物等级配置创建效果
        /// </summary>
        private IGameEffect CreateGiftEffect(GiftLevelDef def)
        {
            return def.EffectType switch
            {
                GiftEffectType.DurableBlocks =>
                    new BatchBlockSpawnEffect(def.BlockCount, def.BlockDurability),

                GiftEffectType.TimedGarbageRows =>
                    new TimedGarbageRowEffect(
                        def.GarbageDurability,
                        def.GarbageRowsPerSecond,
                        def.GarbageDuration,
                        def.HolesPerRow),

                _ => null
            };
        }

        /// <summary>
        /// 关闭交互系统
        /// </summary>
        public void Shutdown()
        {
            if (!_initialized) return;

            _sdkAdapter.OnGiftReceived -= HandleGift;
            _sdkAdapter.OnCommentReceived -= HandleComment;
            _sdkAdapter.OnLikeReceived -= HandleLike;
            _sdkAdapter.Disconnect();

            _effectManager.ClearAll();
            _commentHandler.Reset();
            _likeAccumulator.Reset();
            _leaderboardManager.Shutdown();

            _initialized = false;
            Debug.Log("[InteractionPresenter] Shutdown.");
        }

        /// <summary>
        /// 重置（不断开 SDK 连接）
        /// </summary>
        public void Reset()
        {
            _effectManager.ClearAll();
            _commentHandler.Reset();
            _likeAccumulator.Reset();
            _leaderboardManager.Reset();
        }
    }
}
