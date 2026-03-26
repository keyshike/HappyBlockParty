using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlockParty.Infrastructure.Events
{
    /// <summary>
    /// 事件分发器 - 全局事件总线
    /// 采用发布-订阅模式，实现模块间解耦通信
    /// </summary>
    public class EventDispatcher
    {
        private static EventDispatcher _instance;
        public static EventDispatcher Instance => _instance ??= new EventDispatcher();

        // 事件监听器字典：事件类型 -> 监听器列表
        private readonly Dictionary<GameEventType, List<Delegate>> _listeners = new();
        
        // 一次性监听器（触发后自动移除）
        private readonly Dictionary<GameEventType, List<Delegate>> _onceListeners = new();

        // 是否启用调试日志
        public bool EnableDebugLog { get; set; } = false;

        private EventDispatcher() { }

        #region 订阅方法

        /// <summary>
        /// 订阅事件（无数据）
        /// </summary>
        public void Subscribe(GameEventType eventType, Action listener)
        {
            AddListener(_listeners, eventType, listener);
        }

        /// <summary>
        /// 订阅事件（带数据）
        /// </summary>
        public void Subscribe<T>(GameEventType eventType, Action<T> listener) where T : GameEventData
        {
            AddListener(_listeners, eventType, listener);
        }

        /// <summary>
        /// 订阅一次性事件（触发后自动取消订阅）
        /// </summary>
        public void SubscribeOnce(GameEventType eventType, Action listener)
        {
            AddListener(_onceListeners, eventType, listener);
        }

        /// <summary>
        /// 订阅一次性事件（带数据）
        /// </summary>
        public void SubscribeOnce<T>(GameEventType eventType, Action<T> listener) where T : GameEventData
        {
            AddListener(_onceListeners, eventType, listener);
        }

        #endregion

        #region 取消订阅方法

        /// <summary>
        /// 取消订阅事件
        /// </summary>
        public void Unsubscribe(GameEventType eventType, Action listener)
        {
            RemoveListener(_listeners, eventType, listener);
        }

        /// <summary>
        /// 取消订阅事件（带数据）
        /// </summary>
        public void Unsubscribe<T>(GameEventType eventType, Action<T> listener) where T : GameEventData
        {
            RemoveListener(_listeners, eventType, listener);
        }

        /// <summary>
        /// 取消某事件的所有订阅
        /// </summary>
        public void UnsubscribeAll(GameEventType eventType)
        {
            if (_listeners.ContainsKey(eventType))
            {
                _listeners[eventType].Clear();
            }
            if (_onceListeners.ContainsKey(eventType))
            {
                _onceListeners[eventType].Clear();
            }
        }

        /// <summary>
        /// 清除所有订阅
        /// </summary>
        public void ClearAll()
        {
            _listeners.Clear();
            _onceListeners.Clear();
            
            if (EnableDebugLog)
            {
                Debug.Log("[EventDispatcher] All listeners cleared");
            }
        }

        #endregion

        #region 发布方法

        /// <summary>
        /// 发布事件（无数据）
        /// </summary>
        public void Publish(GameEventType eventType)
        {
            if (EnableDebugLog)
            {
                Debug.Log($"[EventDispatcher] Publishing: {eventType}");
            }

            InvokeListeners(_listeners, eventType, null);
            InvokeAndClearOnceListeners(eventType, null);
        }

        /// <summary>
        /// 发布事件（带数据）
        /// </summary>
        public void Publish<T>(GameEventType eventType, T eventData) where T : GameEventData
        {
            if (EnableDebugLog)
            {
                Debug.Log($"[EventDispatcher] Publishing: {eventType} with data: {typeof(T).Name}");
            }

            InvokeListeners(_listeners, eventType, eventData);
            InvokeAndClearOnceListeners(eventType, eventData);
        }

        #endregion

        #region 私有辅助方法

        private void AddListener(Dictionary<GameEventType, List<Delegate>> dict, GameEventType eventType, Delegate listener)
        {
            if (!dict.ContainsKey(eventType))
            {
                dict[eventType] = new List<Delegate>();
            }

            if (!dict[eventType].Contains(listener))
            {
                dict[eventType].Add(listener);
                
                if (EnableDebugLog)
                {
                    Debug.Log($"[EventDispatcher] Added listener for: {eventType}");
                }
            }
        }

        private void RemoveListener(Dictionary<GameEventType, List<Delegate>> dict, GameEventType eventType, Delegate listener)
        {
            if (dict.ContainsKey(eventType))
            {
                dict[eventType].Remove(listener);
                
                if (EnableDebugLog)
                {
                    Debug.Log($"[EventDispatcher] Removed listener for: {eventType}");
                }
            }
        }

        private void InvokeListeners(Dictionary<GameEventType, List<Delegate>> dict, GameEventType eventType, object eventData)
        {
            if (!dict.ContainsKey(eventType)) return;

            // 复制列表防止在遍历时修改
            var listeners = new List<Delegate>(dict[eventType]);
            
            foreach (var listener in listeners)
            {
                try
                {
                    if (eventData == null)
                    {
                        (listener as Action)?.Invoke();
                    }
                    else
                    {
                        listener.DynamicInvoke(eventData);
                    }
                }
                catch (Exception e)
                {
                    Debug.LogError($"[EventDispatcher] Error invoking listener for {eventType}: {e.Message}\n{e.StackTrace}");
                }
            }
        }

        private void InvokeAndClearOnceListeners(GameEventType eventType, object eventData)
        {
            if (!_onceListeners.ContainsKey(eventType)) return;

            var listeners = new List<Delegate>(_onceListeners[eventType]);
            _onceListeners[eventType].Clear();

            foreach (var listener in listeners)
            {
                try
                {
                    if (eventData == null)
                    {
                        (listener as Action)?.Invoke();
                    }
                    else
                    {
                        listener.DynamicInvoke(eventData);
                    }
                }
                catch (Exception e)
                {
                    Debug.LogError($"[EventDispatcher] Error invoking once-listener for {eventType}: {e.Message}\n{e.StackTrace}");
                }
            }
        }

        #endregion

        #region 调试方法

        /// <summary>
        /// 获取某事件类型的监听器数量
        /// </summary>
        public int GetListenerCount(GameEventType eventType)
        {
            int count = 0;
            if (_listeners.ContainsKey(eventType))
            {
                count += _listeners[eventType].Count;
            }
            if (_onceListeners.ContainsKey(eventType))
            {
                count += _onceListeners[eventType].Count;
            }
            return count;
        }

        /// <summary>
        /// 打印所有事件监听器状态
        /// </summary>
        public void DebugPrintAllListeners()
        {
            Debug.Log("===== EventDispatcher Listeners =====");
            foreach (var kvp in _listeners)
            {
                Debug.Log($"{kvp.Key}: {kvp.Value.Count} listeners");
            }
            Debug.Log("===== Once Listeners =====");
            foreach (var kvp in _onceListeners)
            {
                Debug.Log($"{kvp.Key}: {kvp.Value.Count} once-listeners");
            }
        }

        #endregion
    }
}
