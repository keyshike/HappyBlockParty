using System.Collections.Generic;
using UnityEngine;
using BlockParty.Core.Presenters;
using BlockParty.Core.Models.Block;

namespace BlockParty.Core.AI
{
    /// <summary>
    /// AI 自动操控器（El-Tetris）
    /// 
    /// 核心原则：AI 算出最佳位置后绝不更换目标
    /// 
    /// 执行流程：
    /// 1. PreDescending：快速下降到可操作位置（能旋转/横移的空间）
    /// 2. Thinking：在可操作位置计算最佳放置点
    /// 3. Rotating：旋转到目标旋转状态
    /// 4. Moving：横移到目标 X
    /// 5. Dropping：硬降
    /// 
    /// 被阻挡时的策略：
    /// - 逐格下降绕路，每下降一格后重试
    /// - 下降也被挡（到底了）→ 切换焦点到最低方块，先处理其他方块
    /// - 所有方块都切换过一轮还是卡死 → 当前方块硬降（兜底，防止死循环）
    /// - 绝不更换目标位置
    /// </summary>
    public class AIAutoPlayer
    {
        private enum AIState
        {
            Idle,
            PreDescending,
            Thinking,
            Rotating,
            Moving,
            Descending,
            Dropping
        }

        /// <summary>AI 思考延迟（秒），可由效果动态修改</summary>
        public float ThinkDelay = 0.05f;
        /// <summary>AI 移动步进间隔（秒），可由效果动态修改</summary>
        public float MoveStepInterval = 0.025f;
        /// <summary>AI 下降步进间隔（秒），可由效果动态修改</summary>
        public float DescendStepInterval = 0.016f;
        /// <summary>PreDescend 步进间隔（秒），比普通下降更快</summary>
        public float PreDescendStepInterval = 0.008f;

        private readonly GamePresenter _game;

        private bool _enabled;
        private AIState _state = AIState.Idle;
        private float _timer;

        private AIPlacement _currentPlacement;
        private int _targetBlockId = -1;
        private int _rotationsRemaining;
        private int _movesRemaining;
        private bool _descendForRotation;
        private readonly HashSet<int> _skippedBlockIds = new();

        public bool Enabled => _enabled;

        public AIAutoPlayer(GamePresenter game)
        {
            _game = game;
        }

        public void SetEnabled(bool enabled)
        {
            _enabled = enabled;
            _game.InputEnabled = !enabled;
            if (!enabled)
            {
                _state = AIState.Idle;
                _targetBlockId = -1;
                _skippedBlockIds.Clear();
            }
            else
            {
                var focused = _game.FocusedBlock;
                if (focused != null && !focused.IsLocked)
                {
                    StartPreDescend(focused);
                }
            }
            Debug.Log($"[AIAutoPlayer] AI {(enabled ? "ON" : "OFF")}");
        }

        public void Update(float deltaTime)
        {
            if (!_enabled || !_game.IsPlaying) return;

            switch (_state)
            {
                case AIState.Idle:
                    var focused = _game.FocusedBlock;
                    if (focused != null && !focused.IsLocked && focused.Id != _targetBlockId)
                    {
                        StartPreDescend(focused);
                    }
                    break;

                case AIState.PreDescending:
                    _timer -= deltaTime;
                    if (_timer <= 0f)
                    {
                        var block = GetTargetBlock();
                        if (block != null)
                            ExecutePreDescend(block);
                        else
                            ResetToIdle();
                    }
                    break;

                case AIState.Thinking:
                    _timer -= deltaTime;
                    if (_timer <= 0f)
                    {
                        var block = GetTargetBlock();
                        if (block != null)
                            MakeDecision(block);
                        else
                            ResetToIdle();
                    }
                    break;

                case AIState.Rotating:
                    _timer -= deltaTime;
                    if (_timer <= 0f)
                    {
                        var block = GetTargetBlock();
                        if (block != null)
                            ExecuteRotation(block);
                        else
                            ResetToIdle();
                    }
                    break;

                case AIState.Moving:
                    _timer -= deltaTime;
                    if (_timer <= 0f)
                    {
                        var block = GetTargetBlock();
                        if (block != null)
                            ExecuteMove(block);
                        else
                            ResetToIdle();
                    }
                    break;

                case AIState.Descending:
                    _timer -= deltaTime;
                    if (_timer <= 0f)
                    {
                        var block = GetTargetBlock();
                        if (block != null)
                            ExecuteDescend(block);
                        else
                            ResetToIdle();
                    }
                    break;

                case AIState.Dropping:
                    _timer -= deltaTime;
                    if (_timer <= 0f)
                    {
                        var block = GetTargetBlock();
                        if (block != null)
                        {
                            _game.Block.HardDrop(block);
                        }
                        ResetToIdle();
                    }
                    break;
            }
        }

        private BlockInstance GetTargetBlock()
        {
            var block = _game.FocusedBlock;
            if (block != null && block.Id == _targetBlockId && !block.IsLocked)
                return block;
            return null;
        }

        // ===== PreDescend 阶段：快速下降到可操作位置 =====

        private void StartPreDescend(BlockInstance block)
        {
            _targetBlockId = block.Id;

            // 如果当前位置已经可以操作（能旋转或能横移），直接进入 Thinking
            if (CanManeuver(block))
            {
                _state = AIState.Thinking;
                _timer = ThinkDelay;
                return;
            }

            _state = AIState.PreDescending;
            _timer = 0f;
        }

        /// <summary>
        /// 检查方块在当前位置是否可以进行操作（旋转或横移）
        /// </summary>
        private bool CanManeuver(BlockInstance block)
        {
            // 能左移或右移
            if (_game.Block.CanMoveLeft(block) || _game.Block.CanMoveRight(block))
                return true;

            // 能旋转（尝试不提交的检查）
            if (_game.Block.CanRotateCW(block))
                return true;

            return false;
        }

        private void ExecutePreDescend(BlockInstance block)
        {
            // 尝试下降一格
            if (!_game.Block.MoveDown(block))
            {
                // 无法下降（到底了或被活跃方块挡住）
                // 即使无法操作，也进入 Thinking 让 AI 尝试
                // 如果 AI 也无法执行，后续 Descending/SwitchFocus 兜底
                _state = AIState.Thinking;
                _timer = ThinkDelay;
                return;
            }

            // 下降成功，检查是否到达可操作位置
            if (CanManeuver(block))
            {
                // 可以操作了，进入 Thinking
                _state = AIState.Thinking;
                _timer = ThinkDelay;
            }
            else
            {
                // 继续下降
                _timer = PreDescendStepInterval;
            }
        }

        // ===== Thinking 阶段 =====

        private void ResetToIdle()
        {
            _state = AIState.Idle;
            _targetBlockId = -1;
        }

        private void MakeDecision(BlockInstance block)
        {
            _currentPlacement = GridEvaluator.FindBestPlacement(_game.GridModel, block);

            if (!_currentPlacement.IsValid)
            {
                _game.Block.HardDrop(block);
                ResetToIdle();
                return;
            }

            _rotationsRemaining = (_currentPlacement.TargetRotation - block.Rotation + 4) % 4;

            if (_rotationsRemaining > 0)
            {
                _state = AIState.Rotating;
                _timer = 0f;
            }
            else
            {
                EnterMovingPhase(block);
            }
        }

        // ===== 旋转阶段 =====

        private void ExecuteRotation(BlockInstance block)
        {
            if (_game.Block.RotateCW(block))
            {
                _rotationsRemaining--;
                _skippedBlockIds.Clear(); // 操作成功，清除所有跳过记录

                if (_rotationsRemaining > 0)
                {
                    _timer = MoveStepInterval;
                    return;
                }

                EnterMovingPhase(block);
            }
            else
            {
                _descendForRotation = true;
                _state = AIState.Descending;
                _timer = DescendStepInterval;
            }
        }

        private void EnterMovingPhase(BlockInstance block)
        {
            _movesRemaining = _currentPlacement.TargetX - block.Position.x;
            if (_movesRemaining != 0)
            {
                _state = AIState.Moving;
                _timer = MoveStepInterval;
            }
            else
            {
                _state = AIState.Dropping;
                _timer = 0f;
            }
        }

        // ===== 横移阶段 =====

        private void ExecuteMove(BlockInstance block)
        {
            bool moved = false;

            if (_movesRemaining > 0)
            {
                moved = _game.Block.MoveRight(block);
                if (moved) _movesRemaining--;
            }
            else if (_movesRemaining < 0)
            {
                moved = _game.Block.MoveLeft(block);
                if (moved) _movesRemaining++;
            }

            if (moved)
            {
                _skippedBlockIds.Clear();
                if (_movesRemaining != 0)
                {
                    _timer = MoveStepInterval;
                }
                else
                {
                    _state = AIState.Dropping;
                    _timer = 0f;
                }
            }
            else
            {
                _descendForRotation = false;
                _state = AIState.Descending;
                _timer = DescendStepInterval;
            }
        }

        // ===== 下降绕路阶段 =====

        private void ExecuteDescend(BlockInstance block)
        {
            if (!_game.Block.MoveDown(block))
            {
                // 下降也被挡（到底了），切换焦点到最低方块
                if (!TrySwitchFocus(block))
                {
                    // 所有方块都切换过了还是卡死，在当前位置硬降（兜底）
                    _game.Block.HardDrop(block);
                    _skippedBlockIds.Clear();
                    ResetToIdle();
                }
                return;
            }

            // 下降成功，尝试继续之前被挡的操作
            if (_descendForRotation)
            {
                if (_game.Block.RotateCW(block))
                {
                    _rotationsRemaining--;
                    _skippedBlockIds.Clear();

                    if (_rotationsRemaining > 0)
                    {
                        _state = AIState.Rotating;
                        _timer = MoveStepInterval;
                    }
                    else
                    {
                        EnterMovingPhase(block);
                    }
                    return;
                }
            }
            else
            {
                bool moved = false;
                if (_movesRemaining > 0)
                {
                    moved = _game.Block.MoveRight(block);
                    if (moved) _movesRemaining--;
                }
                else if (_movesRemaining < 0)
                {
                    moved = _game.Block.MoveLeft(block);
                    if (moved) _movesRemaining++;
                }

                if (moved)
                {
                    _skippedBlockIds.Clear();
                    if (_movesRemaining != 0)
                    {
                        _state = AIState.Moving;
                        _timer = MoveStepInterval;
                    }
                    else
                    {
                        _state = AIState.Dropping;
                        _timer = 0f;
                    }
                    return;
                }
            }

            // 还是被挡，继续下降
            _timer = DescendStepInterval;
        }

        // ===== 切换焦点（选最低方块，排除已跳过的）=====

        private bool TrySwitchFocus(BlockInstance stuckBlock)
        {
            var queue = _game.Focus.FocusQueue;
            if (queue.Count <= 1)
                return false;

            // 如果这个方块已经被跳过了，说明切换一圈了
            if (_skippedBlockIds.Contains(stuckBlock.Id))
                return false;

            _skippedBlockIds.Add(stuckBlock.Id);

            // 切换到最低的方块（排除已跳过的），而非简单轮转
            if (_game.Focus.SwitchToLowestExcluding(_skippedBlockIds))
            {
                ResetToIdle();
                return true;
            }

            return false;
        }
    }
}
