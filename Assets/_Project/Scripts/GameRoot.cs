using UnityEngine;
using UnityEngine.UI;
using BlockParty.Core.Presenters;
using BlockParty.Core.Views;
using BlockParty.Core.Views.Game;
using BlockParty.Core.Views.UI;
using BlockParty.Core.Views.Effects;
using BlockParty.Core.Systems.Interaction;
using BlockParty.Core.Systems.Interaction.Effects;
using BlockParty.Core.Systems.Leaderboard;
using BlockParty.Infrastructure.LiveSDK;
using BlockParty.Infrastructure.Events;
using BlockParty.Infrastructure.Utils;
using BlockParty.Configuration;
using BlockParty.Core.AI;

namespace BlockParty
{
    /// <summary>
    /// 游戏入口根节点
    /// 负责初始化和协调所有游戏系统
    /// </summary>
    public class GameRoot : MonoSingleton<GameRoot>
    {
        [Header("Mode")]
        [SerializeField] private bool _useMockSDK = true;
        [SerializeField] private bool _autoStart = false;

        [Header("Debug")]
        [SerializeField] private bool _enableEventDebugLog = false;
        [SerializeField] private bool _enableDebugHUD = true;

        // === 配置 ===
        public GameConfig Config { get; private set; }
        public EventDispatcher Events => EventDispatcher.Instance;

        // === 核心系统 ===
        private GamePresenter _gamePresenter;
        private InteractionPresenter _interactionPresenter;
        private ILiveSDKAdapter _sdkAdapter;
        
        // === 玩家管理系统 ===
        private BlockParty.Core.Managers.PlayerManager _playerManager;
        private BlockParty.Core.Views.Player.PlayerAvatarPanel _leftAvatarPanel;
        private BlockParty.Core.Views.Player.PlayerAvatarPanel _rightAvatarPanel;
        private BlockParty.Core.Animations.ThrowAnimation _throwAnimation;

        // === 视图 ===
        private GridView _gridView;
        private GhostView _ghostView;
        private HUDView _hudView;

        // === 交互 UI ===
        private InteractionGuideUI _interactionGuideUI;
        private AISkillEnergyBarUI _aiSkillEnergyBarUI;

        // === 排行榜 UI ===
        private LeaderboardUI _leaderboardUI;
        private MVPRevealUI _mvpRevealUI;

        // === 视觉效果 ===
        private CyberpunkBackgroundSetup _background;
        private CameraShake _cameraShake;
        private GridBombView _gridBombView;

        // === 状态 ===
        private bool _initialized;

        // === AI 托管 ===
        private AIAutoPlayer _aiAutoPlayer;
        private AISkillManager _aiSkillManager;
        private bool _enableAI;

        #region Lifecycle

        protected override void OnSingletonInit()
        {
            Debug.Log("[GameRoot] Initializing Block Party...");

            // 确保位置在原点
            transform.position = Vector3.zero;

            // 加载配置
            Config = ConfigLoader.LoadGameConfig();
            Events.EnableDebugLog = _enableEventDebugLog;

            // 初始化所有系统
            InitializeGame();

            if (_autoStart)
            {
                StartGame();
            }

            Debug.Log("[GameRoot] Block Party initialized!");
        }

        private void Update()
        {
            if (!_initialized) return;

            // 键盘控制
            HandleInput();

            // 游戏更新
            if (_gamePresenter != null && _gamePresenter.IsPlaying)
            {
                _gamePresenter.Update(Time.deltaTime);

                // 同步在线人数到点赞累积器
                if (_interactionPresenter != null)
                {
                    _interactionPresenter.Likes.OnlineViewerCount = _sdkAdapter.OnlineViewerCount;
                    _interactionPresenter.Update(Time.deltaTime);
                }

                _aiAutoPlayer?.Update(Time.deltaTime);
                _playerManager?.Update(Time.deltaTime);
                _gridBombView?.SetViewOffset(_gamePresenter.CurrentViewY);
            }
        }

        protected override void OnDestroy()
        {
            Shutdown();
            base.OnDestroy();
        }

        #endregion

        #region Initialization

        private void InitializeGame()
        {
            if (_initialized) return;

            // 0. 预加载所有精灵资源
            SpriteAssetManager.PreloadAll();
            IconLoader.PreloadAll();

            // 1. 创建核心 Presenter
            _gamePresenter = new GamePresenter(Config);

            // 2. 创建视图
            CreateViews();
            _gamePresenter.InitializeViews(_gridView, _ghostView, _gridView.transform);

            // 3. 创建 HUD
            CreateHUD();
            
            // 4. 初始化玩家管理器
            _playerManager = new BlockParty.Core.Managers.PlayerManager();

            // 5. 创建交互系统
            CreateInteractionSystem();

            // 6. 创建交互 UI（仅保留互动指南）
            CreateInteractionGuide();
            
            // 7. 创建玩家头像面板
            CreatePlayerPanels();

            // 8. 创建排行榜 UI
            CreateLeaderboardUI();

            // 9. 订阅游戏结束事件
            SubscribeGameEvents();

            // 10. 创建 AI 托管控制器
            _aiAutoPlayer = new AIAutoPlayer(_gamePresenter);

            _initialized = true;
        }

        private void CreateViews()
        {
            var gridObj = new GameObject("GameGrid");
            gridObj.transform.SetParent(transform);
            gridObj.transform.localPosition = Vector3.zero;
            _gridView = gridObj.AddComponent<GridView>();

            var ghostObj = new GameObject("GhostBlock");
            ghostObj.transform.SetParent(gridObj.transform);
            ghostObj.transform.localPosition = Vector3.zero;
            _ghostView = ghostObj.AddComponent<GhostView>();

            SetupCamera();
        }

        private void CreateHUD()
        {
            var canvasObj = new GameObject("HUDCanvas");
            canvasObj.transform.SetParent(transform);

            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            _hudView = canvasObj.AddComponent<HUDView>();
        }

        private void CreatePlayerPanels()
        {
            if (_playerManager == null) return;
            
            var canvasObj = _hudView.gameObject;
            
            // 左侧面板
            var leftPanelObj = new GameObject("LeftPlayerPanel");
            leftPanelObj.transform.SetParent(canvasObj.transform, false);
            _leftAvatarPanel = leftPanelObj.AddComponent<BlockParty.Core.Views.Player.PlayerAvatarPanel>();
            _leftAvatarPanel.Initialize(_playerManager);
            _leftAvatarPanel.SetPanelPosition(50f); // 距离左边缘50像素
            
            // 右侧面板
            var rightPanelObj = new GameObject("RightPlayerPanel");
            rightPanelObj.transform.SetParent(canvasObj.transform, false);
            _rightAvatarPanel = rightPanelObj.AddComponent<BlockParty.Core.Views.Player.PlayerAvatarPanel>();
            _rightAvatarPanel.Initialize(_playerManager);
            _rightAvatarPanel.SetPanelPosition(50f); // 距离右边缘50像素
            
            // 初始化投掷动画
            var animContainer = new GameObject("ThrowAnimationContainer");
            animContainer.transform.SetParent(canvasObj.transform, false);
            _throwAnimation = new BlockParty.Core.Animations.ThrowAnimation(
                animContainer.transform,
                GetBlockPrefabPlaceholder() // 简化的方块预制体占位
            );
        }
        
        private GameObject GetBlockPrefabPlaceholder()
        {
            // TODO: 实际项目中应引用真实的方块预制体
            var obj = new GameObject("FlyingBlockPlaceholder");
            obj.AddComponent<SpriteRenderer>();
            return obj;
        }

        private void CreateInteractionSystem()
        {
            // 选择 SDK 适配器
            if (_useMockSDK)
            {
                _sdkAdapter = new MockLiveSDKAdapter();
                // Mock 模式下自动填充测试用礼物 ID
                foreach (var mapping in Config.Gift.GiftMappings)
                {
                    if (string.IsNullOrEmpty(mapping.GiftId))
                        mapping.GiftId = MockLiveSDKAdapter.GetMockGiftId(mapping.Level);
                }
                Debug.Log("[GameRoot] Using Mock SDK adapter");
            }
            else
            {
                _sdkAdapter = new LiveOpenSdkAdapter();
                Debug.Log("[GameRoot] Using Live SDK adapter");
            }

            var context = new InteractionContext
            {
                GridModel = _gamePresenter.GridModel,
                BlockSpawner = _gamePresenter.Spawner,
                BlockPresenter = _gamePresenter.Block,
                BlockFactory = _gamePresenter.Factory,
                ClearPresenter = _gamePresenter.Clear,
                EventDispatcher = Events,
                Config = Config,
                AIAutoPlayer = _aiAutoPlayer,
                PlayerManager = _playerManager
            };

            _interactionPresenter = new InteractionPresenter(_sdkAdapter, context, Config);

            // AI 技能管理器
            _aiSkillManager = new AISkillManager(Config.AISkill, _interactionPresenter.Effects, _gamePresenter.GridModel);
            _aiSkillManager.Initialize();

            // 网格炸弹视图
            CreateGridBombView();

            // AI 技能能量条 UI
            CreateEnergyBarUI();
            
            // 订阅用户进出场事件
            _sdkAdapter.OnUserEnter += OnUserEnter;
            _sdkAdapter.OnUserLeave += OnUserLeave;
        }

        private void CreateInteractionGuide()
        {
            var canvasObj = _hudView.gameObject;

            // 左侧互动指南
            var guideObj = new GameObject("InteractionGuideUI");
            guideObj.transform.SetParent(canvasObj.transform, false);
            _interactionGuideUI = guideObj.AddComponent<InteractionGuideUI>();
            _interactionGuideUI.Initialize(Config);
        }

        private void CreateEnergyBarUI()
        {
            if (_aiSkillManager == null) return;

            // 挂载到棋盘世界空间 transform，保证不随屏幕尺寸漂移
            var barObj = new GameObject("AISkillEnergyBarUI");
            barObj.transform.SetParent(_gridView.transform);
            barObj.transform.localPosition = new Vector3(-2f, 5f, 0f);
            _aiSkillEnergyBarUI = barObj.AddComponent<AISkillEnergyBarUI>();
            _aiSkillEnergyBarUI.Initialize(_aiSkillManager);
        }

        private void CreateGridBombView()
        {
            if (_aiSkillManager == null || _gridView == null) return;

            var bombViewObj = new GameObject("GridBombView");
            bombViewObj.transform.SetParent(_gridView.transform);
            bombViewObj.transform.localPosition = Vector3.zero;
            _gridBombView = bombViewObj.AddComponent<GridBombView>();
            _gridBombView.Initialize(_aiSkillManager, _gridView.CellSize);
        }

        private void CreateLeaderboardUI()
        {
            var canvasObj = _hudView.gameObject;

            // 完整排行榜面板（Tab键切换或游戏结束时显示）
            var boardObj = new GameObject("LeaderboardUI");
            boardObj.transform.SetParent(canvasObj.transform, false);
            _leaderboardUI = boardObj.AddComponent<LeaderboardUI>();
            _leaderboardUI.Initialize(_interactionPresenter.Leaderboard);

            // MVP揭晓动画
            var mvpObj = new GameObject("MVPRevealUI");
            mvpObj.transform.SetParent(canvasObj.transform, false);
            _mvpRevealUI = mvpObj.AddComponent<MVPRevealUI>();
            _mvpRevealUI.Initialize(_interactionPresenter.Leaderboard);
            _mvpRevealUI.OnRevealComplete += OnMVPRevealComplete;
        }

        private void SubscribeGameEvents()
        {
            Events.Subscribe<GameOverEventData>(GameEventType.GameOver, OnGameOver);
        }

        private void UnsubscribeGameEvents()
        {
            Events.Unsubscribe<GameOverEventData>(GameEventType.GameOver, OnGameOver);
        }
        
        // ===== 玩家进出场事件处理 =====
        
        private void OnUserEnter(UserEnterData data)
        {
            if (_playerManager != null)
            {
                _playerManager.AddPlayer(data.UserId, data.UserName, data.AvatarUrl);
            }
        }
        
        private void OnUserLeave(UserLeaveData data)
        {
            if (_playerManager != null)
            {
                _playerManager.RemovePlayer(data.UserId);
            }
        }

        private void OnGameOver(GameOverEventData data)
        {
            // 游戏结束时，播放 MVP 揭晓动画
            _mvpRevealUI?.PlayReveal();
        }

        private void OnMVPRevealComplete()
        {
            // MVP 动画结束后，显示完整排行榜
            _leaderboardUI?.Show();
        }

        private void SetupCamera()
        {
            var cam = Camera.main;
            if (cam == null) return;

            cam.orthographic = true;

            float gridWidth = Config.Grid.Width;
            float gridHeight = Config.Grid.VisibleRows;

            float orthoSizeByHeight = gridHeight * 0.55f;
            float orthoSizeByWidth = gridWidth * 0.55f / cam.aspect;

            cam.orthographicSize = Mathf.Max(orthoSizeByHeight, orthoSizeByWidth);
            cam.transform.position = new Vector3(
                (gridWidth - 1) * 0.5f,
                (gridHeight - 1) * 0.5f,
                -10f
            );

            // 深空星云背景
            var bgObj = new GameObject("CyberpunkBackground");
            bgObj.transform.SetParent(transform);
            _background = bgObj.AddComponent<CyberpunkBackgroundSetup>();
            _background.Initialize(cam);

            // 摄像机震动
            var shakeObj = new GameObject("CameraShake");
            shakeObj.transform.SetParent(transform);
            _cameraShake = shakeObj.AddComponent<CameraShake>();
            _cameraShake.Initialize(cam);
        }

        #endregion

        #region Game Control

        /// <summary>
        /// 开始游戏
        /// </summary>
        public void StartGame()
        {
            if (!_initialized) return;
            if (_gamePresenter.IsPlaying) return;

            _interactionPresenter.Initialize();
            _gamePresenter.StartGame();
            Debug.Log("[GameRoot] Game started!");
        }

        /// <summary>
        /// 重新开始游戏
        /// </summary>
        public void RestartGame()
        {
            // 重置 AI 状态
            _enableAI = false;
            _aiAutoPlayer?.SetEnabled(false);

            Shutdown();

            // 清除所有子对象
            foreach (Transform child in transform)
            {
                Destroy(child.gameObject);
            }

            _initialized = false;

            // 重新初始化
            Invoke(nameof(DelayedRestart), 0.1f);
        }

        private void DelayedRestart()
        {
            Config = ConfigLoader.LoadGameConfig();
            InitializeGame();
            StartGame();
        }

        /// <summary>
        /// 重新加载配置
        /// </summary>
        public void ReloadConfig()
        {
            Config = ConfigLoader.LoadGameConfig(forceReload: true);
            Events.Publish(GameEventType.ParametersUpdated);
            Debug.Log("[GameRoot] Config reloaded.");
        }

        /// <summary>
        /// 关闭所有系统
        /// </summary>
        private void Shutdown()
        {
            UnsubscribeGameEvents();
            if (_mvpRevealUI != null)
                _mvpRevealUI.OnRevealComplete -= OnMVPRevealComplete;
            if (_sdkAdapter != null)
            {
                _sdkAdapter.OnUserEnter -= OnUserEnter;
                _sdkAdapter.OnUserLeave -= OnUserLeave;
            }
            _playerManager?.Clear();
            _aiSkillManager?.Shutdown();
            _interactionPresenter?.Shutdown();
            _gamePresenter?.Dispose();
            Events?.ClearAll();
            SpriteAssetManager.ClearCache();
        }

        #endregion

        #region Input

        private void HandleInput()
        {
            if (Input.GetKeyDown(KeyCode.G))
            {
                StartGame();
            }
            if (Input.GetKeyDown(KeyCode.R))
            {
                RestartGame();
            }
            // F9 键切换 AI 托管
            if (Input.GetKeyDown(KeyCode.F9) && _gamePresenter != null && _gamePresenter.IsPlaying)
            {
                _enableAI = !_enableAI;
                _aiAutoPlayer?.SetEnabled(_enableAI);
            }
            // +/- 键调整方块生成速度
            if (_gamePresenter != null && _gamePresenter.IsPlaying)
            {
                if (Input.GetKeyDown(KeyCode.RightBracket) || Input.GetKeyDown(KeyCode.KeypadPlus))
                {
                    // ] 加速（减小间隔）
                    float cur = _gamePresenter.Spawner.CurrentSpawnInterval;
                    _gamePresenter.Spawner.SetSpawnInterval(cur * 0.5f);
                    Debug.Log($"[GameRoot] Spawn interval: {_gamePresenter.Spawner.CurrentSpawnInterval:F2}s");
                }
                if (Input.GetKeyDown(KeyCode.LeftBracket) || Input.GetKeyDown(KeyCode.KeypadMinus))
                {
                    // [ 减速（增大间隔）
                    float cur = _gamePresenter.Spawner.CurrentSpawnInterval;
                    _gamePresenter.Spawner.SetSpawnInterval(cur * 2f);
                    Debug.Log($"[GameRoot] Spawn interval: {_gamePresenter.Spawner.CurrentSpawnInterval:F2}s");
                }
            }
            // End 键快速结束游戏（调试用）
            if (Input.GetKeyDown(KeyCode.End) && _gamePresenter != null && _gamePresenter.IsPlaying)
            {
                _gamePresenter.GameOver("Debug: Manual End");
            }
            // F1 键切换排行榜显示（避免与 InputManager 的 Tab=焦点切换 冲突）
            if (Input.GetKeyDown(KeyCode.F1) && _gamePresenter != null && _gamePresenter.IsPlaying)
            {
                if (_leaderboardUI != null)
                {
                    if (_leaderboardUI.IsVisible)
                        _leaderboardUI.Hide();
                    else
                        _leaderboardUI.Show();
                }
            }
            // 点击任意处关闭排行榜（游戏结束后）
            if (Input.GetMouseButtonDown(0) && _leaderboardUI != null && _leaderboardUI.IsVisible && !_gamePresenter.IsPlaying)
            {
                _leaderboardUI.Hide();
            }
        }

        #endregion

        #region Debug HUD

        private void OnGUI()
        {
            if (!_enableDebugHUD || !_initialized) return;

            float hudWidth = 380;
            float hudHeight = 700;
            float fontSize = 13;

            GUILayout.BeginArea(new Rect(10, 10, hudWidth, hudHeight));

            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = (int)fontSize,
                normal = { textColor = Color.white }
            };
            var boxStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = (int)fontSize,
                normal = { textColor = Color.white }
            };

            GUILayout.Box("=== Block Party ===", boxStyle);

            if (!_gamePresenter.IsPlaying)
            {
                GUI.color = Color.yellow;
                GUILayout.Label("Press G to start, R to restart", style);
            }
            else
            {
                GUI.color = Color.green;
                GUILayout.Label("Playing | End - Quick GameOver", style);
                GUI.color = _enableAI ? Color.green : Color.gray;
                GUILayout.Label($"AI Autopilot: {(_enableAI ? "ON" : "OFF")}  (F9 to toggle)", style);
            }

            GUI.color = Color.white;
            GUILayout.Space(3);

            GUILayout.Label($"Score: {_gamePresenter.Score.GetTotalScore()}", style);
            GUILayout.Label($"Height: {_gamePresenter.GridModel.MaxHeight}", style);
            GUILayout.Label($"Active Blocks: {_gamePresenter.ActiveBlockCount}", style);

            GUILayout.Space(3);
            GUI.color = Color.cyan;
            GUILayout.Label("--- Parameters ---", style);
            GUI.color = Color.white;
            GUILayout.Label($"TSpawn: {_gamePresenter.Spawner.CurrentSpawnInterval:F2}s " +
                          $"(default: {Config.BlockGeneration.TSpawnDefault}s)", style);
            GUILayout.Label($"TDrop:  {_gamePresenter.Block.CurrentDropInterval:F2}s " +
                          $"(default: {Config.BlockGeneration.TDropDefault}s)", style);

            if (_interactionPresenter != null)
            {
                GUILayout.Space(3);
                GUI.color = Color.yellow;
                GUILayout.Label("--- Active Effects ---", style);
                GUI.color = Color.white;

                var effects = _interactionPresenter.Effects.ActiveEffects;
                if (effects.Count == 0)
                {
                    GUILayout.Label("  (none)", style);
                }
                else
                {
                    foreach (var active in effects)
                    {
                        GUI.color = new Color(0.3f, 0.9f, 0.6f);
                        GUILayout.Label(
                            $"  {active.Effect.EffectName} " +
                            $"{active.RemainingTime:F1}s/{active.TotalDuration:F0}s " +
                            $"(stack={active.StackIndex})", style);
                    }
                }

                GUILayout.Space(3);
                GUI.color = new Color(1f, 0.8f, 0.2f);
                GUILayout.Label("--- Likes ---", style);
                GUI.color = Color.white;
                var likes = _interactionPresenter.Likes;
                GUILayout.Label($"  Window: {likes.WindowTotal}  Viewers: {likes.OnlineViewerCount}", style);

                if (_aiSkillManager != null)
                {
                    GUILayout.Space(3);
                    GUI.color = new Color(0.6f, 0.8f, 1f);
                    GUILayout.Label("--- AI Skills ---", style);
                    GUI.color = Color.white;
                    GUILayout.Label($"  Lines: {_aiSkillManager.TotalLinesCleared}  Evolved: {_aiSkillManager.HasEvolved}  Ultimate: {_aiSkillManager.HasUltimate}", style);
                }
            }

            if (_useMockSDK)
            {
                GUILayout.Space(5);
                GUI.color = Color.cyan;
                GUILayout.Label("Controls:", style);
                GUILayout.Label("  Arrows/WASD - Move/Rotate", style);
                GUILayout.Label("  Space - Hard Drop", style);
                GUILayout.Label("  Tab/Q - Switch Focus", style);
                GUILayout.Label("  F1 - Toggle Leaderboard", style);
                GUILayout.Label("Interaction:", style);
                GUILayout.Label("  1-8 - Gift Lv1-8", style);
                GUILayout.Label("  C/Numpad0-6 - Comment (Shape)", style);
                GUILayout.Label("  L/Shift+L - Like (+100/+1000)", style);
                GUILayout.Label("  +/- - Online Viewers", style);
                GUILayout.Label("  L/Shift+L - Like (+100/+1000)", style);
                GUILayout.Label("  [ / ] - Spawn Speed", style);
                GUILayout.Label("  F9 - Toggle AI Autopilot", style);
            }

            GUILayout.EndArea();
        }

        #endregion

        #region Public Accessors

        public bool IsPlaying => _gamePresenter?.IsPlaying ?? false;
        public GamePresenter Game => _gamePresenter;
        public InteractionPresenter Interaction => _interactionPresenter;

        #endregion
    }
}
