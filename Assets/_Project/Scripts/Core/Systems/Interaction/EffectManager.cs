using System;
using System.Collections.Generic;
using UnityEngine;
using BlockParty.Core.Systems.Interaction.Effects;
using BlockParty.Infrastructure.Events;

namespace BlockParty.Core.Systems.Interaction
{
    /// <summary>
    /// 活跃效果实例数据
    /// </summary>
    public class ActiveEffect
    {
        public IGameEffect Effect;
        public float RemainingTime;
        public float TotalDuration;
        public string TriggerUser;
        public int StackIndex;

        /// <summary>剩余时间比例 [0,1]</summary>
        public float Progress => TotalDuration > 0 ? Mathf.Clamp01(RemainingTime / TotalDuration) : 0f;
    }

    /// <summary>
    /// 效果生命周期管理器
    /// 管理活跃效果的计时、叠加衰减、IUpdatableEffect 帧更新
    /// </summary>
    public class EffectManager
    {
        private readonly List<ActiveEffect> _activeEffects = new();
        private readonly InteractionContext _context;
        private readonly EventDispatcher _events;
        private readonly float _stackDecayFactor;

        /// <summary>活跃效果只读列表</summary>
        public IReadOnlyList<ActiveEffect> ActiveEffects => _activeEffects;

        /// <summary>效果激活事件</summary>
        public event Action<ActiveEffect> OnEffectActivated;

        /// <summary>效果失效事件</summary>
        public event Action<ActiveEffect> OnEffectDeactivated;

        public EffectManager(InteractionContext context, float stackDecayFactor = 0.7f)
        {
            _context = context;
            _events = EventDispatcher.Instance;
            _stackDecayFactor = stackDecayFactor;
        }

        /// <summary>
        /// 添加并激活一个效果
        /// </summary>
        public void AddEffect(IGameEffect effect, string triggerUser)
        {
            int stackIndex = CountActiveByEffectId(effect.EffectId);
            float decayFactor = Mathf.Pow(_stackDecayFactor, stackIndex);

            try
            {
                effect.Activate(_context, decayFactor);
            }
            catch (Exception e)
            {
                Debug.LogError($"[EffectManager] Failed to activate {effect.EffectId}: {e.Message}");
                return;
            }

            if (effect.IsInstant)
            {
                Debug.Log($"[EffectManager] Instant effect executed: {effect.EffectName} by {triggerUser}");
                PublishActivatedEvent(effect, triggerUser);
                return;
            }

            var active = new ActiveEffect
            {
                Effect = effect,
                RemainingTime = effect.Duration,
                TotalDuration = effect.Duration,
                TriggerUser = triggerUser,
                StackIndex = stackIndex
            };

            _activeEffects.Add(active);

            Debug.Log($"[EffectManager] Effect activated: {effect.EffectName} " +
                      $"duration={effect.Duration}s decay={decayFactor:F2} stack={stackIndex} by {triggerUser}");

            PublishActivatedEvent(effect, triggerUser);
            OnEffectActivated?.Invoke(active);
        }

        /// <summary>
        /// 每帧更新：先调用 IUpdatableEffect.UpdateEffect，再检查到期
        /// </summary>
        public void Update(float deltaTime)
        {
            for (int i = _activeEffects.Count - 1; i >= 0; i--)
            {
                var active = _activeEffects[i];

                // 调用可更新效果的帧逻辑
                if (active.Effect is IUpdatableEffect updatable)
                {
                    try
                    {
                        updatable.UpdateEffect(_context, deltaTime);
                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"[EffectManager] UpdateEffect failed for {active.Effect.EffectId}: {e.Message}");
                    }
                }

                active.RemainingTime -= deltaTime;

                if (active.RemainingTime <= 0f)
                {
                    try
                    {
                        active.Effect.Deactivate(_context);
                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"[EffectManager] Failed to deactivate {active.Effect.EffectId}: {e.Message}");
                    }

                    _activeEffects.RemoveAt(i);

                    Debug.Log($"[EffectManager] Effect expired: {active.Effect.EffectName}");

                    PublishDeactivatedEvent(active.Effect);
                    OnEffectDeactivated?.Invoke(active);
                }
            }
        }

        /// <summary>
        /// 获取当前所有活跃的生成间隔调整总量（百分比）
        /// </summary>
        public float GetSpawnIntervalModifier()
        {
            float total = 0f;
            foreach (var active in _activeEffects)
            {
                if (active.Effect is IParameterEffect paramEffect)
                {
                    total += paramEffect.SpawnIntervalDelta;
                }
            }
            return total;
        }

        /// <summary>
        /// 获取当前所有活跃的下落速度调整总量（百分比）
        /// </summary>
        public float GetDropIntervalModifier()
        {
            float total = 0f;
            foreach (var active in _activeEffects)
            {
                if (active.Effect is IParameterEffect paramEffect)
                {
                    total += paramEffect.DropIntervalDelta;
                }
            }
            return total;
        }

        /// <summary>
        /// 统计指定 EffectId 的活跃效果数量
        /// </summary>
        public int CountActiveByEffectId(string effectId)
        {
            int count = 0;
            foreach (var active in _activeEffects)
            {
                if (active.Effect.EffectId == effectId)
                    count++;
            }
            return count;
        }

        /// <summary>
        /// 清除所有活跃效果
        /// </summary>
        public void ClearAll()
        {
            for (int i = _activeEffects.Count - 1; i >= 0; i--)
            {
                var active = _activeEffects[i];
                try
                {
                    active.Effect.Deactivate(_context);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[EffectManager] Failed to deactivate on clear: {e.Message}");
                }

                PublishDeactivatedEvent(active.Effect);
                OnEffectDeactivated?.Invoke(active);
            }
            _activeEffects.Clear();
        }

        /// <summary>
        /// 重置
        /// </summary>
        public void Reset()
        {
            ClearAll();
        }

        private void PublishActivatedEvent(IGameEffect effect, string triggerUser)
        {
            _events.Publish(GameEventType.EffectActivated, new EffectActivatedEventData
            {
                EffectId = effect.EffectId,
                EffectName = effect.EffectName,
                Faction = "",
                Duration = effect.Duration,
                TriggerUser = triggerUser
            });
        }

        private void PublishDeactivatedEvent(IGameEffect effect)
        {
            _events.Publish(GameEventType.EffectDeactivated, new EffectDeactivatedEventData
            {
                EffectId = effect.EffectId,
                EffectName = effect.EffectName
            });
        }
    }

    /// <summary>
    /// 参数调整类效果的辅助接口
    /// 持续性效果如果调整了 SpawnInterval/DropInterval，应实现此接口
    /// </summary>
    public interface IParameterEffect
    {
        /// <summary>当前效果对生成间隔的调整量（秒）</summary>
        float SpawnIntervalDelta { get; }
        /// <summary>当前效果对下落间隔的调整量（秒）</summary>
        float DropIntervalDelta { get; }
    }
}
