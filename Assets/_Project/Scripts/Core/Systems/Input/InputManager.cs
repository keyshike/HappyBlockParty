using System;
using UnityEngine;

namespace BlockParty.Core.Systems.Input
{
    /// <summary>
    /// 输入动作枚举
    /// </summary>
    public enum InputAction
    {
        MoveLeft,
        MoveRight,
        SoftDrop,
        HardDrop,
        RotateCW,
        RotateCCW,
        SwitchFocus,
        SwitchFocusPrev,
        Pause
    }

    /// <summary>
    /// 输入管理器
    /// 处理键盘输入，支持DAS(延迟自动移动)和ARR(自动重复率)
    /// </summary>
    public class InputManager
    {
        // DAS: Delayed Auto Shift（长按后开始连续移动前的延迟）
        private const float DAS_DELAY = 0.17f;
        // ARR: Auto Repeat Rate（连续移动的间隔）
        private const float ARR_INTERVAL = 0.05f;

        // 各方向DAS计时器
        private float _dasLeftTimer;
        private float _dasRightTimer;
        private float _dasDownTimer;

        // 是否启用输入
        private bool _enabled = true;

        // 左右操控反转（用于互动效果）
        private bool _reverseControls;

        /// <summary>
        /// 输入事件回调
        /// </summary>
        public event Action<InputAction> OnInputAction;

        /// <summary>
        /// 启用/禁用输入
        /// </summary>
        public bool Enabled
        {
            get => _enabled;
            set => _enabled = value;
        }

        /// <summary>
        /// 反转左右控制
        /// </summary>
        public bool ReverseControls
        {
            get => _reverseControls;
            set => _reverseControls = value;
        }

        /// <summary>
        /// 每帧更新输入检测
        /// </summary>
        public void Update()
        {
            if (!_enabled) return;

            CheckSinglePress();
            CheckHeldInput();
        }

        /// <summary>
        /// 检测单次按键
        /// </summary>
        private void CheckSinglePress()
        {
            // 旋转 - 只响应按下瞬间
            if (UnityEngine.Input.GetKeyDown(KeyCode.UpArrow) || UnityEngine.Input.GetKeyDown(KeyCode.W))
            {
                OnInputAction?.Invoke(InputAction.RotateCW);
            }
            if (UnityEngine.Input.GetKeyDown(KeyCode.Z))
            {
                OnInputAction?.Invoke(InputAction.RotateCCW);
            }

            // 硬降 - 按下瞬间
            if (UnityEngine.Input.GetKeyDown(KeyCode.Space))
            {
                OnInputAction?.Invoke(InputAction.HardDrop);
            }

            // 焦点切换：Tab正向，Q/Shift+Tab反向
            if (UnityEngine.Input.GetKeyDown(KeyCode.Tab))
            {
                if (UnityEngine.Input.GetKey(KeyCode.LeftShift) || UnityEngine.Input.GetKey(KeyCode.RightShift))
                    OnInputAction?.Invoke(InputAction.SwitchFocusPrev);
                else
                    OnInputAction?.Invoke(InputAction.SwitchFocus);
            }
            if (UnityEngine.Input.GetKeyDown(KeyCode.Q))
            {
                OnInputAction?.Invoke(InputAction.SwitchFocusPrev);
            }

            // 暂停
            if (UnityEngine.Input.GetKeyDown(KeyCode.Escape))
            {
                OnInputAction?.Invoke(InputAction.Pause);
            }
        }

        /// <summary>
        /// 检测持续按住的输入（DAS/ARR逻辑）
        /// </summary>
        private void CheckHeldInput()
        {
            float dt = Time.deltaTime;

            // 左移
            bool leftKey = UnityEngine.Input.GetKey(KeyCode.LeftArrow) || UnityEngine.Input.GetKey(KeyCode.A);
            bool leftDown = UnityEngine.Input.GetKeyDown(KeyCode.LeftArrow) || UnityEngine.Input.GetKeyDown(KeyCode.A);

            if (leftDown)
            {
                FireMove(true);
                _dasLeftTimer = 0f;
            }
            else if (leftKey)
            {
                _dasLeftTimer += dt;
                if (_dasLeftTimer >= DAS_DELAY)
                {
                    float arrTime = _dasLeftTimer - DAS_DELAY;
                    // ARR连续触发
                    if (arrTime >= ARR_INTERVAL)
                    {
                        FireMove(true);
                        _dasLeftTimer = DAS_DELAY; // 重置ARR计时
                    }
                }
            }
            else
            {
                _dasLeftTimer = 0f;
            }

            // 右移
            bool rightKey = UnityEngine.Input.GetKey(KeyCode.RightArrow) || UnityEngine.Input.GetKey(KeyCode.D);
            bool rightDown = UnityEngine.Input.GetKeyDown(KeyCode.RightArrow) || UnityEngine.Input.GetKeyDown(KeyCode.D);

            if (rightDown)
            {
                FireMove(false);
                _dasRightTimer = 0f;
            }
            else if (rightKey)
            {
                _dasRightTimer += dt;
                if (_dasRightTimer >= DAS_DELAY)
                {
                    float arrTime = _dasRightTimer - DAS_DELAY;
                    if (arrTime >= ARR_INTERVAL)
                    {
                        FireMove(false);
                        _dasRightTimer = DAS_DELAY;
                    }
                }
            }
            else
            {
                _dasRightTimer = 0f;
            }

            // 软降（持续按住下方向键）
            bool downKey = UnityEngine.Input.GetKey(KeyCode.DownArrow) || UnityEngine.Input.GetKey(KeyCode.S);
            bool downDown = UnityEngine.Input.GetKeyDown(KeyCode.DownArrow) || UnityEngine.Input.GetKeyDown(KeyCode.S);

            if (downDown)
            {
                OnInputAction?.Invoke(InputAction.SoftDrop);
                _dasDownTimer = 0f;
            }
            else if (downKey)
            {
                _dasDownTimer += dt;
                if (_dasDownTimer >= ARR_INTERVAL)
                {
                    OnInputAction?.Invoke(InputAction.SoftDrop);
                    _dasDownTimer = 0f;
                }
            }
            else
            {
                _dasDownTimer = 0f;
            }
        }

        /// <summary>
        /// 触发移动事件（考虑反转控制）
        /// </summary>
        private void FireMove(bool isLeft)
        {
            if (_reverseControls) isLeft = !isLeft;
            OnInputAction?.Invoke(isLeft ? InputAction.MoveLeft : InputAction.MoveRight);
        }

        /// <summary>
        /// 重置所有计时器
        /// </summary>
        public void Reset()
        {
            _dasLeftTimer = 0f;
            _dasRightTimer = 0f;
            _dasDownTimer = 0f;
        }
    }
}
