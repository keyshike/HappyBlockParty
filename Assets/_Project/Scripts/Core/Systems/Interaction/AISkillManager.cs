using System;
using System.Collections.Generic;
using UnityEngine;
using BlockParty.Configuration;
using BlockParty.Core.Models.Grid;
using BlockParty.Core.Systems.Interaction.Effects;
using BlockParty.Infrastructure.Events;

namespace BlockParty.Core.Systems.Interaction
{
    /// <summary>
    /// 网格炸弹数据
    /// </summary>
    public struct GridBomb
    {
        public Vector2Int Position;
        public int Radius;

        public GridBomb(Vector2Int position, int radius)
        {
            Position = position;
            Radius = radius;
        }
    }

    /// <summary>
    /// AI 自动技能管理器
    /// 监听消行/连消事件，基于三类能量触发炸弹/进化/终极技能
    /// 
    /// 炸弹放置在棋盘高点4行中随机占据的格子上，
    /// 当对应行被消除坍塌时引爆炸弹。
    /// 
    /// 三类能量：
    /// 1. 累计消行：每5行→2x2炸弹，每20行→AI进化10s，每50行→AI终极20s
    /// 2. 连消：3连消+触发2x2炸弹（每多1连消多1个炸弹）
    /// 3. 一次性消除：一次消3行→2x2炸弹，一次消4行→3x3炸弹
    /// </summary>
    public class AISkillManager
    {
        private readonly AISkillConfig _config;
        private readonly EffectManager _effectManager;
        private readonly GridModel _gridModel;
        private readonly EventDispatcher _events;

        // === 网格炸弹列表 ===
        private readonly List<GridBomb> _gridBombs = new();

        // === 累计消行能量 ===
        private int _totalLinesCleared;
        private int _linesSinceLastBomb;
        private int _nextEvolutionTarget;
        private int _nextUltimateTarget;

        // === 连消能量 ===
        private int _currentCombo;

        // === 一次性消除能量 ===
        private int _lastClearCount;

        // === 公开属性（供 UI 读取） ===
        public int TotalLinesCleared => _totalLinesCleared;
        public int LinesSinceLastBomb => _linesSinceLastBomb;
        public int BombTriggerLines => _config.BombTriggerLines;
        public int NextEvolutionTarget => _nextEvolutionTarget;
        public int NextUltimateTarget => _nextUltimateTarget;
        public int CurrentCombo => _currentCombo;
        public int ComboThreshold => _config.ComboTriggerThreshold;
        public int LastClearCount => _lastClearCount;

        // === 进化/终极进度属性（供 UI 能量条使用） ===
        public int EvolutionTriggerLines => _config.EvolutionTriggerLines;
        public int UltimateTriggerLines => _config.UltimateTriggerLines;
        public int LinesSinceLastEvolution => _totalLinesCleared - (_nextEvolutionTarget - _config.EvolutionTriggerLines);
        public int LinesSinceLastUltimate => _totalLinesCleared - (_nextUltimateTarget - _config.UltimateTriggerLines);

        // === 网格炸弹只读列表（供 GridBombView 读取） ===
        public IReadOnlyList<GridBomb> GridBombs => _gridBombs;

        // === 技能触发事件（供 UI 监听） ===
        
        /// <summary>累计消行触发炸弹(radius)</summary>
        public event Action<int> OnCumulativeBomb;
        /// <summary>AI进化触发(duration)</summary>
        public event Action<float> OnEvolutionTriggered;
        /// <summary>AI终极触发(duration)</summary>
        public event Action<float> OnUltimateTriggered;
        /// <summary>连消触发炸弹(comboCount, bombCount)</summary>
        public event Action<int, int> OnComboBomb;
        /// <summary>一次性消除触发炸弹(linesCleared, radius)</summary>
        public event Action<int, int> OnInstantClearBomb;
        /// <summary>能量变化（任何数值更新时触发，供UI刷新）</summary>
        public event Action OnEnergyChanged;
        /// <summary>网格炸弹列表变化（新增/移除/位移，供 GridBombView 刷新）</summary>
        public event Action OnGridBombsChanged;

        public AISkillManager(AISkillConfig config, EffectManager effectManager, GridModel gridModel)
        {
            _config = config;
            _effectManager = effectManager;
            _gridModel = gridModel;
            _events = EventDispatcher.Instance;
            _nextEvolutionTarget = config.EvolutionTriggerLines;
            _nextUltimateTarget = config.UltimateTriggerLines;
        }

        /// <summary>
        /// 在棋盘高点4行中随机选择一个被占据的格子放置炸弹。
        /// 如果高点4行内没有占据格子，则扩展搜索范围到所有已占据格子
        /// </summary>
        private void PlaceBombOnGrid(int radius)
        {
            int maxHeight = _gridModel.MaxHeight;
            if (maxHeight <= 0)
            {
                Debug.Log($"[AISkillManager] Grid empty, bomb (radius={radius}) discarded");
                return;
            }

            // 搜索高点4行中的占据格子
            var candidates = new List<Vector2Int>();
            int topRow = maxHeight - 1;
            int bottomRow = Mathf.Max(0, maxHeight - 4);

            for (int y = bottomRow; y <= topRow; y++)
            {
                for (int x = 0; x < _gridModel.Width; x++)
                {
                    if (_gridModel.IsCellOccupied(x, y))
                    {
                        candidates.Add(new Vector2Int(x, y));
                    }
                }
            }

            if (candidates.Count == 0)
            {
                // 扩展到所有占据格子
                for (int y = 0; y < maxHeight; y++)
                {
                    for (int x = 0; x < _gridModel.Width; x++)
                    {
                        if (_gridModel.IsCellOccupied(x, y))
                        {
                            candidates.Add(new Vector2Int(x, y));
                        }
                    }
                }
            }

            if (candidates.Count == 0)
            {
                Debug.Log($"[AISkillManager] No occupied cells, bomb (radius={radius}) discarded");
                return;
            }

            var pos = candidates[UnityEngine.Random.Range(0, candidates.Count)];
            _gridBombs.Add(new GridBomb(pos, radius));
            Debug.Log($"[AISkillManager] Bomb (radius={radius}) placed at ({pos.x},{pos.y}), total bombs: {_gridBombs.Count}");
            OnGridBombsChanged?.Invoke();
        }

        public void Initialize()
        {
            _events.Subscribe<RowsClearedEventData>(GameEventType.RowsCleared, OnRowsCleared);
            _events.Subscribe<ComboUpdatedEventData>(GameEventType.ComboUpdated, OnComboUpdated);
            _events.Subscribe(GameEventType.ComboBroken, OnComboBroken);
        }

        /// <summary>
        /// 消行事件回调 - 先引爆坍塌行上的炸弹，再处理能量触发
        /// </summary>
        private void OnRowsCleared(RowsClearedEventData data)
        {
            // ===== 0. 引爆被坍塌行命中的炸弹 + 下移存活炸弹 =====
            if (data.CollapsedRows != null && data.CollapsedRows.Length > 0)
            {
                ProcessBombsOnCollapse(data.CollapsedRows);
            }

            int cleared = data.RowCount;
            _totalLinesCleared += cleared;
            _linesSinceLastBomb += cleared;
            _lastClearCount = cleared;

            // ===== 1. 累计消行能量 =====
            
            // 1a. 每N行触发炸弹（放置到网格上）
            while (_linesSinceLastBomb >= _config.BombTriggerLines)
            {
                _linesSinceLastBomb -= _config.BombTriggerLines;
                PlaceBombOnGrid(_config.BombRadius);
                Debug.Log($"[AISkillManager] Cumulative bomb! Total: {_totalLinesCleared}, radius: {_config.BombRadius}");
                OnCumulativeBomb?.Invoke(_config.BombRadius);
            }

            // 1b. AI进化：每N行触发（可重复）
            if (_totalLinesCleared >= _nextEvolutionTarget)
            {
                var boost = new AISpeedBoostEffect(
                    _config.EvolutionSpeedBoost, _config.EvolutionSpawnReduction, _config.EvolutionDuration);
                _effectManager.AddEffect(boost, "AI");
                Debug.Log($"[AISkillManager] Evolution at {_totalLinesCleared} lines! Duration: {_config.EvolutionDuration}s");
                OnEvolutionTriggered?.Invoke(_config.EvolutionDuration);
                _nextEvolutionTarget += _config.EvolutionTriggerLines;
            }

            // 1c. AI终极：每N行触发（可重复）
            if (_totalLinesCleared >= _nextUltimateTarget)
            {
                var ultimate = new AISpeedBoostEffect(
                    _config.UltimateSpeedBoost, _config.UltimateSpawnReduction, _config.UltimateDuration);
                _effectManager.AddEffect(ultimate, "AI");
                Debug.Log($"[AISkillManager] Ultimate at {_totalLinesCleared} lines! Duration: {_config.UltimateDuration}s");
                OnUltimateTriggered?.Invoke(_config.UltimateDuration);
                _nextUltimateTarget += _config.UltimateTriggerLines;
            }

            // ===== 3. 一次性消除能量（放置到网格上） =====
            if (cleared >= 4)
            {
                PlaceBombOnGrid(_config.InstantClear4Radius);
                Debug.Log($"[AISkillManager] Instant 4-line clear! 3x3 bomb");
                OnInstantClearBomb?.Invoke(cleared, _config.InstantClear4Radius);
            }
            else if (cleared >= 3)
            {
                PlaceBombOnGrid(_config.InstantClear3Radius);
                Debug.Log($"[AISkillManager] Instant 3-line clear! 2x2 bomb");
                OnInstantClearBomb?.Invoke(cleared, _config.InstantClear3Radius);
            }

            OnEnergyChanged?.Invoke();
        }

        /// <summary>
        /// 处理坍塌行对炸弹的影响：引爆命中行上的炸弹，存活炸弹下移
        /// </summary>
        private void ProcessBombsOnCollapse(int[] collapsedRows)
        {
            // 将坍塌行放入 HashSet 以快速查找
            var collapsedSet = new HashSet<int>(collapsedRows);

            // 分离：命中的炸弹引爆，未命中的炸弹下移
            var surviving = new List<GridBomb>();
            bool changed = false;

            for (int i = 0; i < _gridBombs.Count; i++)
            {
                var bomb = _gridBombs[i];

                if (collapsedSet.Contains(bomb.Position.y))
                {
                    // 炸弹所在行被坍塌 → 引爆
                    int cleared = _gridModel.ClearArea(bomb.Position.x, bomb.Position.y, bomb.Radius);
                    Debug.Log($"[AISkillManager] Grid bomb detonated at ({bomb.Position.x},{bomb.Position.y}) radius={bomb.Radius}, cleared {cleared} cells");
                    changed = true;
                }
                else
                {
                    // 计算该炸弹下方有多少行被坍塌，炸弹需要下移相应行数
                    int shiftDown = 0;
                    foreach (int row in collapsedRows)
                    {
                        if (row < bomb.Position.y)
                            shiftDown++;
                    }

                    var newPos = new Vector2Int(bomb.Position.x, bomb.Position.y - shiftDown);
                    surviving.Add(new GridBomb(newPos, bomb.Radius));
                    if (shiftDown > 0) changed = true;
                }
            }

            if (changed)
            {
                _gridBombs.Clear();
                _gridBombs.AddRange(surviving);
                OnGridBombsChanged?.Invoke();
            }
        }

        /// <summary>
        /// 连消更新回调 - 处理连消能量
        /// </summary>
        private void OnComboUpdated(ComboUpdatedEventData data)
        {
            _currentCombo = data.ComboCount;

            // ===== 2. 连消能量（放置到网格上） =====
            if (_currentCombo >= _config.ComboTriggerThreshold)
            {
                // 从第3连消开始，每多1连消多1个炸弹
                int bombCount = _currentCombo - _config.ComboTriggerThreshold + 1;
                for (int i = 0; i < bombCount; i++)
                {
                    PlaceBombOnGrid(_config.ComboBombRadius);
                }
                Debug.Log($"[AISkillManager] Combo {_currentCombo}! Bombs x{bombCount}");
                OnComboBomb?.Invoke(_currentCombo, bombCount);
            }

            OnEnergyChanged?.Invoke();
        }

        /// <summary>
        /// 连消中断回调
        /// </summary>
        private void OnComboBroken()
        {
            _currentCombo = 0;
            OnEnergyChanged?.Invoke();
        }

        public bool HasEvolved => _totalLinesCleared >= _config.EvolutionTriggerLines;
        public bool HasUltimate => _totalLinesCleared >= _config.UltimateTriggerLines;

        public void Shutdown()
        {
            _events.Unsubscribe<RowsClearedEventData>(GameEventType.RowsCleared, OnRowsCleared);
            _events.Unsubscribe<ComboUpdatedEventData>(GameEventType.ComboUpdated, OnComboUpdated);
            _events.Unsubscribe(GameEventType.ComboBroken, OnComboBroken);
            _gridBombs.Clear();
        }

        public void Reset()
        {
            _totalLinesCleared = 0;
            _linesSinceLastBomb = 0;
            _currentCombo = 0;
            _lastClearCount = 0;
            _nextEvolutionTarget = _config.EvolutionTriggerLines;
            _nextUltimateTarget = _config.UltimateTriggerLines;
            _gridBombs.Clear();
            OnEnergyChanged?.Invoke();
            OnGridBombsChanged?.Invoke();
        }
    }
}
