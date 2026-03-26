using System;
using System.Collections.Generic;
using UnityEngine;
using BlockParty.Core.Models.Block;
using BlockParty.Infrastructure.Events;

namespace BlockParty.Core.Systems.Focus
{
    /// <summary>
    /// 焦点管理器
    /// 管理多方块场景下的焦点切换逻辑
    /// 规则：
    /// - 同一时刻只有一个焦点方块可被玩家操控
    /// - 焦点方块锁定后自动切换到队列中下一个
    /// - Tab键手动切换焦点
    /// - 新生成的方块加入队列尾部
    /// </summary>
    public class FocusManager
    {
        // 焦点队列（有序列表，队首为当前焦点）
        private readonly List<BlockInstance> _focusQueue = new();

        private readonly EventDispatcher _events;

        /// <summary>
        /// 当前焦点方块
        /// </summary>
        public BlockInstance CurrentFocus { get; private set; }

        /// <summary>
        /// 焦点队列只读列表
        /// </summary>
        public IReadOnlyList<BlockInstance> FocusQueue => _focusQueue;

        /// <summary>
        /// 焦点切换事件
        /// </summary>
        public event Action<BlockInstance, BlockInstance> OnFocusChanged;

        public FocusManager()
        {
            _events = EventDispatcher.Instance;
        }

        /// <summary>
        /// 将方块加入焦点队列
        /// </summary>
        public void AddBlock(BlockInstance block)
        {
            if (block == null || _focusQueue.Contains(block)) return;

            _focusQueue.Add(block);

            // 如果没有焦点，自动设为焦点
            if (CurrentFocus == null)
            {
                SetFocus(block, false);
            }
        }

        /// <summary>
        /// 从焦点队列移除方块（方块锁定时调用）
        /// </summary>
        public void RemoveBlock(BlockInstance block)
        {
            if (block == null) return;

            _focusQueue.Remove(block);

            // 如果移除的是焦点方块，切换到下一个
            if (CurrentFocus == block)
            {
                CurrentFocus = null;
                block.IsFocused = false;
                AutoSelectNext();
            }
        }

        /// <summary>
        /// 手动切换到下一个焦点（Tab键）
        /// </summary>
        public void SwitchNext()
        {
            if (_focusQueue.Count <= 1) return;

            int currentIndex = CurrentFocus != null ? _focusQueue.IndexOf(CurrentFocus) : -1;
            int nextIndex = (currentIndex + 1) % _focusQueue.Count;

            SetFocus(_focusQueue[nextIndex], true);
        }

        /// <summary>
        /// 手动切换到上一个焦点（Q键 / Shift+Tab）
        /// </summary>
        public void SwitchPrev()
        {
            if (_focusQueue.Count <= 1) return;

            int currentIndex = CurrentFocus != null ? _focusQueue.IndexOf(CurrentFocus) : 0;
            int prevIndex = (currentIndex - 1 + _focusQueue.Count) % _focusQueue.Count;

            SetFocus(_focusQueue[prevIndex], true);
        }

        /// <summary>
        /// 切换到Y坐标最低的方块（排除指定ID集合），供AI使用
        /// </summary>
        /// <returns>是否成功切换</returns>
        public bool SwitchToLowestExcluding(HashSet<int> excludeIds)
        {
            BlockInstance lowest = null;
            int lowestY = int.MaxValue;

            for (int i = 0; i < _focusQueue.Count; i++)
            {
                var b = _focusQueue[i];
                if (excludeIds != null && excludeIds.Contains(b.Id)) continue;
                if (b == CurrentFocus) continue;

                int y = b.GetLowestY();
                if (y < lowestY || (y == lowestY && b.Id < lowest.Id))
                {
                    lowest = b;
                    lowestY = y;
                }
            }

            if (lowest != null)
            {
                SetFocus(lowest, false);
                return true;
            }
            return false;
        }

        /// <summary>
        /// 自动选择下一个焦点（选Y坐标最低的方块，最接近地面的优先）
        /// </summary>
        private void AutoSelectNext()
        {
            if (_focusQueue.Count == 0) return;

            BlockInstance lowest = _focusQueue[0];
            int lowestY = lowest.GetLowestY();

            for (int i = 1; i < _focusQueue.Count; i++)
            {
                int y = _focusQueue[i].GetLowestY();
                if (y < lowestY || (y == lowestY && _focusQueue[i].Id < lowest.Id))
                {
                    lowest = _focusQueue[i];
                    lowestY = y;
                }
            }

            SetFocus(lowest, false);
        }

        /// <summary>
        /// 设置焦点方块
        /// </summary>
        private void SetFocus(BlockInstance block, bool isManual)
        {
            var oldFocus = CurrentFocus;

            // 取消旧焦点
            if (oldFocus != null)
            {
                oldFocus.IsFocused = false;
            }

            // 设置新焦点
            CurrentFocus = block;
            if (CurrentFocus != null)
            {
                CurrentFocus.IsFocused = true;
            }

            // 触发事件
            OnFocusChanged?.Invoke(oldFocus, CurrentFocus);

            _events.Publish(GameEventType.FocusSwitched, new FocusSwitchedEventData
            {
                OldFocusBlockId = oldFocus?.Id ?? -1,
                NewFocusBlockId = CurrentFocus?.Id ?? -1,
                IsManualSwitch = isManual
            });
        }

        /// <summary>
        /// 获取方块在队列中的位置
        /// </summary>
        public int GetQueueIndex(BlockInstance block)
        {
            return _focusQueue.IndexOf(block);
        }

        /// <summary>
        /// 重置
        /// </summary>
        public void Reset()
        {
            _focusQueue.Clear();
            CurrentFocus = null;
        }
    }
}
