using System.Collections.Generic;
using UnityEngine;
using BlockParty.Configuration;
using BlockParty.Core.Systems.Interaction.Effects;

namespace BlockParty.Core.Systems.Interaction
{
    /// <summary>
    /// 评论互动处理器
    /// 观众发送评论(I/L/J/S/Z/T/O) → 生成对应形状的1消方块
    /// 支持per-user冷却和全局频率限制
    /// </summary>
    public class CommentHandler
    {
        private readonly CommentConfig _config;
        private readonly EffectManager _effectManager;

        // per-user 冷却记录（userId → 上次触发时间）
        private readonly Dictionary<string, float> _userCooldowns = new();

        // 全局频率限制
        private float _globalWindowStart;
        private int _globalTriggerCount;

        public CommentHandler(CommentConfig config, EffectManager effectManager)
        {
            _config = config;
            _effectManager = effectManager;
            _globalWindowStart = Time.time;
            _globalTriggerCount = 0;
        }

        /// <summary>
        /// 处理评论消息
        /// </summary>
        /// <param name="userId">用户ID</param>
        /// <param name="comment">评论内容</param>
        /// <returns>是否成功触发效果</returns>
        public bool HandleComment(string userId, string comment)
        {
            // 1. 匹配形状
            string shapeId = _config.GetShapeIdByComment(comment);
            if (shapeId == null) return false;

            float now = Time.time;

            // 2. per-user 冷却检查
            if (_userCooldowns.TryGetValue(userId, out float lastTime))
            {
                if (now - lastTime < _config.PerUserCooldown)
                    return false;
            }

            // 3. 全局频率限制检查
            if (now - _globalWindowStart >= 1f)
            {
                // 新的1秒窗口
                _globalWindowStart = now;
                _globalTriggerCount = 0;
            }
            if (_globalTriggerCount >= _config.GlobalMaxTriggersPerSecond)
                return false;

            // 4. 通过所有检查，触发效果
            _userCooldowns[userId] = now;
            _globalTriggerCount++;

            var effect = new DurableBlockSpawnEffect(_config.BlockDurability);
            _effectManager.AddEffect(effect, userId);

            return true;
        }

        /// <summary>
        /// 清理过期的冷却记录（定期调用防止内存泄漏）
        /// </summary>
        public void CleanupCooldowns()
        {
            float now = Time.time;
            var expired = new List<string>();

            foreach (var kvp in _userCooldowns)
            {
                if (now - kvp.Value > _config.PerUserCooldown * 2f)
                    expired.Add(kvp.Key);
            }

            foreach (var key in expired)
                _userCooldowns.Remove(key);
        }

        public void Reset()
        {
            _userCooldowns.Clear();
            _globalTriggerCount = 0;
            _globalWindowStart = Time.time;
        }
    }
}
