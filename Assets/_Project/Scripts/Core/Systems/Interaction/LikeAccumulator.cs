using System.Collections.Generic;
using UnityEngine;
using BlockParty.Configuration;
using BlockParty.Core.Systems.Interaction.Effects;
using BlockParty.Infrastructure.Events;

namespace BlockParty.Core.Systems.Interaction
{
    /// <summary>
    /// 点赞累积器（滚动窗口 + 周期判定）
    /// 每 CheckInterval 秒检查一次：
    ///   滚动窗口内点赞数 / 在线人数 > 阈值 → 概率触发效果
    /// </summary>
    public class LikeAccumulator
    {
        private readonly LikeConfig _config;
        private readonly EffectManager _effectManager;
        private readonly EventDispatcher _events;

        // 滚动窗口：记录 (时间, 点赞数) 对
        private readonly Queue<(float time, int count)> _window = new();
        private int _windowTotal;

        // 周期检查计时器
        private float _checkTimer;

        // 在线人数（由外部设置）
        private int _onlineViewerCount = 1;

        /// <summary>当前滚动窗口内的点赞总数</summary>
        public int WindowTotal => _windowTotal;

        /// <summary>在线观众数</summary>
        public int OnlineViewerCount
        {
            get => _onlineViewerCount;
            set => _onlineViewerCount = Mathf.Max(1, value);
        }

        public LikeAccumulator(LikeConfig config, EffectManager effectManager)
        {
            _config = config;
            _effectManager = effectManager;
            _events = EventDispatcher.Instance;
            _checkTimer = 0f;
            _windowTotal = 0;
        }

        /// <summary>
        /// 累加点赞数（SDK 事件回调时调用）
        /// </summary>
        public void AddLikes(string userId, int count)
        {
            float now = Time.time;
            _window.Enqueue((now, count));
            _windowTotal += count;

            _events.Publish(GameEventType.LikeReceived, new LikeReceivedEventData
            {
                UserId = userId,
                LikeCount = count
            });
        }

        /// <summary>
        /// 每帧更新：清理过期窗口 + 周期判定
        /// </summary>
        public void Update(float deltaTime)
        {
            float now = Time.time;

            // 清理过期的窗口数据
            while (_window.Count > 0 && now - _window.Peek().time > _config.RollingWindowDuration)
            {
                var expired = _window.Dequeue();
                _windowTotal -= expired.count;
            }
            _windowTotal = Mathf.Max(0, _windowTotal);

            // 周期判定
            _checkTimer += deltaTime;
            if (_checkTimer >= _config.CheckInterval)
            {
                _checkTimer -= _config.CheckInterval;
                CheckAndTrigger();
            }
        }

        /// <summary>
        /// 判定触发条件并概率触发效果
        /// </summary>
        private void CheckAndTrigger()
        {
            float ratio = (float)_windowTotal / _onlineViewerCount;
            if (ratio <= _config.ViewerRatioThreshold) return;

            float roll = Random.value;

            if (roll < _config.DurableBlockChance)
            {
                // 触发耐久方块
                var effect = new DurableBlockSpawnEffect(_config.DurableBlockDurability);
                _effectManager.AddEffect(effect, "Like");
                Debug.Log($"[LikeAccumulator] Triggered durable block (ratio={ratio:F2})");
            }
            else if (roll < _config.DurableBlockChance + _config.NormalBlockChance)
            {
                // 触发普通方块
                var effect = new DurableBlockSpawnEffect(1);
                _effectManager.AddEffect(effect, "Like");
                Debug.Log($"[LikeAccumulator] Triggered normal block (ratio={ratio:F2})");
            }
            // else: 条件满足但概率未命中，不触发
        }

        public void Reset()
        {
            _window.Clear();
            _windowTotal = 0;
            _checkTimer = 0f;
        }
    }
}
