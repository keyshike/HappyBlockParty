using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlockParty.Infrastructure.StateMachine
{
    /// <summary>
    /// 有限状态机
    /// </summary>
    public class StateMachine
    {
        private readonly Dictionary<Type, IState> _states = new();
        private IState _currentState;
        private IState _previousState;

        /// <summary>
        /// 当前状态
        /// </summary>
        public IState CurrentState => _currentState;

        /// <summary>
        /// 上一个状态
        /// </summary>
        public IState PreviousState => _previousState;

        /// <summary>
        /// 当前状态名称
        /// </summary>
        public string CurrentStateName => _currentState?.StateName ?? "None";

        /// <summary>
        /// 是否启用调试日志
        /// </summary>
        public bool EnableDebugLog { get; set; } = false;

        /// <summary>
        /// 状态变化事件
        /// </summary>
        public event Action<IState, IState> OnStateChanged;

        /// <summary>
        /// 注册状态
        /// </summary>
        public void RegisterState<T>(T state) where T : IState
        {
            var type = typeof(T);
            if (_states.ContainsKey(type))
            {
                Debug.LogWarning($"[StateMachine] State {type.Name} already registered, replacing...");
            }
            _states[type] = state;

            if (EnableDebugLog)
            {
                Debug.Log($"[StateMachine] Registered state: {type.Name}");
            }
        }

        /// <summary>
        /// 切换到指定状态
        /// </summary>
        public void ChangeState<T>() where T : IState
        {
            var type = typeof(T);
            if (!_states.TryGetValue(type, out var newState))
            {
                Debug.LogError($"[StateMachine] State {type.Name} not registered!");
                return;
            }

            ChangeStateInternal(newState);
        }

        /// <summary>
        /// 通过状态实例切换状态
        /// </summary>
        public void ChangeState(IState newState)
        {
            if (newState == null)
            {
                Debug.LogError("[StateMachine] Cannot change to null state!");
                return;
            }

            ChangeStateInternal(newState);
        }

        private void ChangeStateInternal(IState newState)
        {
            if (_currentState == newState)
            {
                if (EnableDebugLog)
                {
                    Debug.Log($"[StateMachine] Already in state: {newState.StateName}");
                }
                return;
            }

            _previousState = _currentState;
            
            // 退出当前状态
            if (_currentState != null)
            {
                if (EnableDebugLog)
                {
                    Debug.Log($"[StateMachine] Exiting state: {_currentState.StateName}");
                }
                _currentState.Exit();
            }

            // 进入新状态
            _currentState = newState;
            if (EnableDebugLog)
            {
                Debug.Log($"[StateMachine] Entering state: {_currentState.StateName}");
            }
            _currentState.Enter();

            // 触发状态变化事件
            OnStateChanged?.Invoke(_previousState, _currentState);
        }

        /// <summary>
        /// 返回上一个状态
        /// </summary>
        public void ReturnToPreviousState()
        {
            if (_previousState != null)
            {
                ChangeState(_previousState);
            }
            else
            {
                Debug.LogWarning("[StateMachine] No previous state to return to!");
            }
        }

        /// <summary>
        /// 每帧更新（需在MonoBehaviour的Update中调用）
        /// </summary>
        public void Update()
        {
            _currentState?.Update();
        }

        /// <summary>
        /// 固定时间步长更新（需在MonoBehaviour的FixedUpdate中调用）
        /// </summary>
        public void FixedUpdate()
        {
            _currentState?.FixedUpdate();
        }

        /// <summary>
        /// 检查是否处于指定状态
        /// </summary>
        public bool IsInState<T>() where T : IState
        {
            return _currentState is T;
        }

        /// <summary>
        /// 获取已注册的状态
        /// </summary>
        public T GetState<T>() where T : IState
        {
            var type = typeof(T);
            if (_states.TryGetValue(type, out var state))
            {
                return (T)state;
            }
            return default;
        }

        /// <summary>
        /// 清除所有状态
        /// </summary>
        public void Clear()
        {
            _currentState?.Exit();
            _currentState = null;
            _previousState = null;
            _states.Clear();
        }
    }
}
