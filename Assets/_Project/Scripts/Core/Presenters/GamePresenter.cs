using System.Collections.Generic;
using UnityEngine;
using BlockParty.Core.Models.Grid;
using BlockParty.Core.Models.Block;
using BlockParty.Core.Models.Score;
using BlockParty.Core.Systems.Input;
using BlockParty.Core.Systems.Collision;
using BlockParty.Core.Systems.Spawn;
using BlockParty.Core.Systems.Focus;
using BlockParty.Core.Views.Game;
using BlockParty.Configuration;
using BlockParty.Infrastructure.Events;

namespace BlockParty.Core.Presenters
{
    /// <summary>
    /// 游戏主控制器
    /// 协调所有子系统，管理游戏主循环
    /// </summary>
    public class GamePresenter
    {
        // 数据层
        private readonly GridModel _gridModel;
        private readonly ScoreModel _scoreModel;

        // 系统层
        private readonly InputManager _inputManager;
        private readonly CollisionDetector _collisionDetector;
        private readonly WallKickSystem _wallKickSystem;
        private readonly BlockSpawner _blockSpawner;
        private readonly FocusManager _focusManager;

        // 控制层
        private readonly BlockPresenter _blockPresenter;
        private readonly ClearPresenter _clearPresenter;
        private readonly ScorePresenter _scorePresenter;

        // 视图层
        private GridView _gridView;
        private readonly Dictionary<int, BlockView> _blockViews = new();
        private GhostView _ghostView;

        // 工厂
        private BlockFactory _blockFactory;

        // 配置
        private readonly GameConfig _config;
        private readonly EventDispatcher _events;

        // 游戏状态
        private bool _isPlaying;
        private int _currentViewY;

        // 难度递增
        private float _gameTime;
        private int _currentDifficultyStage;

        // 视图容器
        private Transform _blockContainer;

        /// <summary>游戏是否进行中</summary>
        public bool IsPlaying => _isPlaying;

        /// <summary>当前焦点方块</summary>
        public BlockInstance FocusedBlock => _focusManager.CurrentFocus;

        /// <summary>得分数据</summary>
        public ScorePresenter Score => _scorePresenter;

        /// <summary>活跃方块数</summary>
        public int ActiveBlockCount => _blockSpawner.ActiveBlockCount;

        /// <summary>网格模型</summary>
        public GridModel GridModel => _gridModel;

        /// <summary>焦点管理器</summary>
        public FocusManager Focus => _focusManager;

        /// <summary>方块生成器</summary>
        public BlockSpawner Spawner => _blockSpawner;

        /// <summary>方块控制器</summary>
        public BlockPresenter Block => _blockPresenter;

        /// <summary>方块工厂</summary>
        public BlockFactory Factory => _blockFactory;

        /// <summary>消除控制器</summary>
        public ClearPresenter Clear => _clearPresenter;

        /// <summary>当前视野偏移Y</summary>
        public int CurrentViewY => _currentViewY;

        /// <summary>启用/禁用玩家输入（AI托管时使用）</summary>
        public bool InputEnabled
        {
            get => _inputManager.Enabled;
            set => _inputManager.Enabled = value;
        }

        public GamePresenter(GameConfig config)
        {
            _config = config;
            _events = EventDispatcher.Instance;

            // 初始化数据层
            _gridModel = new GridModel(config.Grid);
            _scoreModel = new ScoreModel();

            // 初始化系统层
            _inputManager = new InputManager();
            _collisionDetector = new CollisionDetector(_gridModel);
            _wallKickSystem = new WallKickSystem(_gridModel, _collisionDetector);
            _focusManager = new FocusManager();
            _blockFactory = new BlockFactory(config.Grid, config.BlockGeneration);
            _blockSpawner = new BlockSpawner(_blockFactory, _collisionDetector, config);

            // 初始化控制层
            _blockPresenter = new BlockPresenter(_gridModel, _collisionDetector, _wallKickSystem, config);
            _clearPresenter = new ClearPresenter(_gridModel, _scoreModel, config.Score);
            _scorePresenter = new ScorePresenter(_scoreModel, config.Score);

            // 绑定事件
            BindEvents();
        }

        /// <summary>初始化视图</summary>
        public void InitializeViews(GridView gridView, GhostView ghostView, Transform blockContainer)
        {
            _gridView = gridView;
            _ghostView = ghostView;
            _blockContainer = blockContainer;

            _gridView.Initialize(_gridModel, _config.Grid);
            _ghostView.Initialize(_gridView.CellSize);
        }

        /// <summary>开始游戏</summary>
        public void StartGame()
        {
            _isPlaying = true;
            _currentViewY = 0;
            _gameTime = 0f;
            _currentDifficultyStage = 0;
            BlockInstance.ResetIdCounter();
            _scorePresenter.Initialize();
            _blockSpawner.Reset();
            _focusManager.Reset();

            // 设置初始方块生成位置（视野顶部，SpawnOffsetY 由 BlockFactory 内部处理）
            int initialSpawnY = _config.Grid.VisibleRows;
            _blockSpawner.UpdateViewTop(initialSpawnY);

            // 立即生成第一个方块
            var firstBlock = _blockSpawner.SpawnImmediate();
            if (firstBlock != null)
            {
                _focusManager.AddBlock(firstBlock);
            }

            _events.Publish(GameEventType.GameStarted);
            Debug.Log("[GamePresenter] Game started!");
        }

        /// <summary>每帧更新</summary>
        public void Update(float deltaTime)
        {
            if (!_isPlaying) return;

            // 同步活跃方块列表给碰撞检测器（用于多方块互碰）
            _collisionDetector.SetActiveBlocks(_blockSpawner.ActiveBlocks);

            // 难度递增检测
            _gameTime += deltaTime;
            UpdateDifficulty();

            // 更新输入
            _inputManager.Update();

            // 更新方块生成
            _blockSpawner.Update(deltaTime);

            // 更新所有活跃方块的下落
            var activeBlocks = _blockSpawner.ActiveBlocks;
            for (int i = activeBlocks.Count - 1; i >= 0; i--)
            {
                var block = activeBlocks[i];
                if (!block.IsLocked)
                {
                    _blockPresenter.UpdateBlock(block, deltaTime);
                }
            }

            // 更新视图
            UpdateViews();
        }

        /// <summary>绑定内部事件</summary>
        private void BindEvents()
        {
            _inputManager.OnInputAction += HandleInput;
            _blockSpawner.OnBlockSpawned += OnBlockSpawned;
            _blockSpawner.OnSpawnBlocked += OnSpawnBlocked;
            _blockPresenter.OnBlockLocked += OnBlockLocked;

            // 焦点变化时更新视图
            _focusManager.OnFocusChanged += OnFocusChanged;
        }

        /// <summary>处理输入</summary>
        private void HandleInput(InputAction action)
        {
            var focused = _focusManager.CurrentFocus;
            if (!_isPlaying || focused == null || focused.IsLocked) return;

            switch (action)
            {
                case InputAction.MoveLeft:
                    if (_blockPresenter.MoveLeft(focused))
                        UpdateBlockView(focused);
                    break;
                case InputAction.MoveRight:
                    if (_blockPresenter.MoveRight(focused))
                        UpdateBlockView(focused);
                    break;
                case InputAction.SoftDrop:
                    if (_blockPresenter.SoftDrop(focused))
                        UpdateBlockView(focused);
                    break;
                case InputAction.HardDrop:
                    _blockPresenter.HardDrop(focused);
                    break;
                case InputAction.RotateCW:
                    if (_blockPresenter.RotateCW(focused))
                        UpdateBlockView(focused);
                    break;
                case InputAction.RotateCCW:
                    if (_blockPresenter.RotateCCW(focused))
                        UpdateBlockView(focused);
                    break;
                case InputAction.SwitchFocus:
                    _focusManager.SwitchNext();
                    break;
                case InputAction.SwitchFocusPrev:
                    _focusManager.SwitchPrev();
                    break;
                case InputAction.Pause:
                    break;
            }
        }

        /// <summary>新方块生成回调</summary>
        private void OnBlockSpawned(BlockInstance block)
        {
            _focusManager.AddBlock(block);
            CreateBlockView(block);
        }

        /// <summary>焦点变化回调</summary>
        private void OnFocusChanged(BlockInstance oldFocus, BlockInstance newFocus)
        {
            // 更新旧焦点视图
            if (oldFocus != null && _blockViews.TryGetValue(oldFocus.Id, out var oldView))
            {
                oldView.SetFocused(false);
            }
            // 更新新焦点视图
            if (newFocus != null && _blockViews.TryGetValue(newFocus.Id, out var newView))
            {
                newView.SetFocused(true);
            }
        }

        /// <summary>方块锁定回调</summary>
        private void OnBlockLocked(BlockInstance block)
        {
            // 从系统中移除
            _blockSpawner.RemoveBlock(block);
            _focusManager.RemoveBlock(block);

            // 销毁方块视图
            DestroyBlockView(block.Id);

            // 刷新网格视图
            _gridView?.RefreshVisibleCells();

            // 消行处理（循环检测直到没有新的满行）
            int totalCleared = 0;
            int pass;
            do
            {
                pass = _clearPresenter.CheckAndClear();
                totalCleared += pass;
            } while (pass > 0);

            if (totalCleared > 0)
            {
                _gridView?.RefreshVisibleCells();
            }

            // 检查高度
            _scoreModel.CurrentHeight = _gridModel.MaxHeight;
            _clearPresenter.CheckMilestones(_gridModel.MaxHeight);

            _events.Publish(GameEventType.HeightUpdated, new HeightUpdatedEventData
            {
                CurrentHeight = _gridModel.MaxHeight,
                MaxHeight = _config.Grid.Height
            });

            // 检查溢出（F1）
            if (_gridModel.MaxHeight >= _config.Grid.VisibleRows + _config.Grid.BufferRows + _currentViewY)
            {
                GameOver("F1: Stack overflow");
                return;
            }

            // 重置生成计时器
            _blockSpawner.ResetSpawnTimer();
        }

        /// <summary>生成被阻塞回调（F2）</summary>
        private void OnSpawnBlocked()
        {
            GameOver("F2: Spawn blocked");
        }

        /// <summary>创建方块视图</summary>
        private void CreateBlockView(BlockInstance block)
        {
            if (_blockContainer == null) return;

            var viewObj = new GameObject($"BlockView_{block.Id}_{block.ShapeId}");
            viewObj.transform.SetParent(_blockContainer);
            viewObj.transform.localPosition = Vector3.zero;

            var blockView = viewObj.AddComponent<BlockView>();
            blockView.Initialize(block, _gridView?.CellSize ?? 1f);
            blockView.SetViewOffset(_currentViewY);

            _blockViews[block.Id] = blockView;
        }

        /// <summary>销毁方块视图</summary>
        private void DestroyBlockView(int blockId)
        {
            if (_blockViews.TryGetValue(blockId, out var view))
            {
                Object.Destroy(view.gameObject);
                _blockViews.Remove(blockId);
            }
        }

        /// <summary>更新指定方块视图</summary>
        private void UpdateBlockView(BlockInstance block)
        {
            if (_blockViews.TryGetValue(block.Id, out var view))
            {
                view.UpdateVisual();
            }
        }

        /// <summary>更新所有视图</summary>
        private void UpdateViews()
        {
            // 更新视野跟随（摄像机向上移动）
            UpdateViewFollow();

            foreach (var kvp in _blockViews)
            {
                kvp.Value.UpdateVisual();
                kvp.Value.SetViewOffset(_currentViewY);
            }

            // 更新幽灵方块偏移
            _ghostView?.SetViewOffset(_currentViewY);

            // 更新幽灵方块
            var focused = _focusManager.CurrentFocus;
            if (focused != null && !focused.IsLocked)
            {
                var ghostPos = _blockPresenter.GetGhostPosition(focused);
                _ghostView?.UpdateGhost(focused, ghostPos);
            }
            else
            {
                _ghostView?.Hide();
            }
        }

        /// <summary>更新视野跟随</summary>
        private void UpdateViewFollow()
        {
            // 计算目标视野位置：当堆叠高度超过可视区域一定比例时，视野向上移动
            int maxHeight = _gridModel.MaxHeight;
            int visibleRows = _config.Grid.VisibleRows;
            
            // 当堆叠高度超过可视区域的 60% 时开始跟随
            int followThreshold = (int)(visibleRows * 0.6f);
            int targetViewY = Mathf.Max(0, maxHeight - followThreshold);
            
            // 限制视野不超过网格顶部
            int maxViewY = _config.Grid.Height - visibleRows;
            targetViewY = Mathf.Min(targetViewY, maxViewY);

            if (targetViewY != _currentViewY)
            {
                _currentViewY = targetViewY;
                _gridView?.UpdateViewPosition(_currentViewY);
                
                // 同步更新方块生成位置（视野顶部，SpawnOffsetY 由 BlockFactory 内部处理）
                int spawnY = _currentViewY + visibleRows;
                _blockSpawner.UpdateViewTop(spawnY);
            }
        }

        /// <summary>更新难度阶段</summary>
        private void UpdateDifficulty()
        {
            var diff = _config.Difficulty;
            int newStage = diff.GetStage(_gameTime);
            if (newStage != _currentDifficultyStage)
            {
                _currentDifficultyStage = newStage;

                // 应用难度修正到基础参数
                float spawnMod = diff.GetSpawnModifier(newStage);
                float dropMod = diff.GetDropModifier(newStage);

                float baseSpawn = _config.BlockGeneration.TSpawnDefault;
                float baseDrop = _config.BlockGeneration.TDropDefault;

                _blockSpawner.SetSpawnInterval(baseSpawn * (1f + spawnMod));
                _blockPresenter.SetDropInterval(baseDrop * (1f + dropMod));

                _events.Publish(GameEventType.DifficultyStageChanged, new DifficultyStageChangedEventData
                {
                    Stage = newStage,
                    SpawnModifier = spawnMod,
                    DropModifier = dropMod
                });

                Debug.Log($"[GamePresenter] Difficulty stage {newStage}: spawn={spawnMod:+0%;-0%}, drop={dropMod:+0%;-0%}");
            }
        }

        /// <summary>游戏结束</summary>
        public void GameOver(string reason)
        {
            if (!_isPlaying) return;

            _isPlaying = false;
            _inputManager.Enabled = false;

            _events.Publish(GameEventType.GameOver, new GameOverEventData
            {
                FinalScore = _scoreModel.TotalScore,
                MaxHeight = _gridModel.MaxHeight,
                GameDuration = _scorePresenter.GetGameDuration(),
                TotalRowsCleared = _scoreModel.TotalRowsCleared,
                MaxCombo = _scoreModel.Combo.MaxCombo,
                FailureReason = reason
            });

            Debug.Log($"[GamePresenter] Game Over! Reason: {reason}, Score: {_scoreModel.TotalScore}");
        }

        /// <summary>清理资源</summary>
        public void Dispose()
        {
            _inputManager.OnInputAction -= HandleInput;
            _blockSpawner.OnBlockSpawned -= OnBlockSpawned;
            _blockSpawner.OnSpawnBlocked -= OnSpawnBlocked;
            _blockPresenter.OnBlockLocked -= OnBlockLocked;
            _focusManager.OnFocusChanged -= OnFocusChanged;

            foreach (var kvp in _blockViews)
            {
                if (kvp.Value != null)
                {
                    Object.Destroy(kvp.Value.gameObject);
                }
            }
            _blockViews.Clear();
        }
    }
}
