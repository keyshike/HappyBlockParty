using UnityEngine;
using UnityEngine.UI;
using BlockParty.Core.Presenters;
using BlockParty.Core.Views;
using BlockParty.Core.Views.Game;
using BlockParty.Core.Views.UI;
using BlockParty.Core.Views.Effects;
using BlockParty.Core.Systems.Interaction;
using BlockParty.Core.Systems.Interaction.Effects;
using BlockParty.Infrastructure.LiveSDK;
using BlockParty.Configuration;

namespace BlockParty.Tests
{
    /// <summary>
    /// Phase 5 测试脚本
    /// 测试交互系统：礼物效果、评论方块、点赞、AI技能
    ///
    /// 使用方法：
    /// 1. 将此脚本挂载到场景中的空GameObject上
    /// 2. 运行游戏
    /// 3. 按G键开始游戏
    ///
    /// 交互模拟（MockLiveSDKAdapter）：
    ///   1-8           - 礼物 Lv1-8
    ///   Numpad 0-6    - 指定形状评论
    ///   C             - 随机形状评论
    ///   L             - +100 点赞
    ///   Shift+L       - +1000 点赞
    ///   +/-           - 调整在线人数
    ///   G             - 开始游戏
    ///   R             - 重新开始
    /// </summary>
    public class Phase5Test : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private bool _autoStart = false;

        private GamePresenter _gamePresenter;
        private InteractionPresenter _interactionPresenter;
        private MockLiveSDKAdapter _mockSdk;

        private GridView _gridView;
        private GhostView _ghostView;
        private HUDView _hudView;
        private FocusQueueUI _focusQueueUI;

        // Phase5 交互 UI
        private EffectIndicatorUI _effectIndicatorUI;
        private InteractionFeedUI _interactionFeedUI;
        private FactionBarUI _factionBarUI;

        // 背景
        private CyberpunkBackgroundSetup _background;

        // 粒子特效
        private ParticleEffectManager _particleEffects;

        // 摄像机震动
        private CameraShake _cameraShake;

        private GameConfig _config;
        private bool _initialized;

        private void Start()
        {
            Initialize();
            if (_autoStart)
            {
                StartGame();
            }
        }

        private void Initialize()
        {
            if (_initialized) return;

            _config = ConfigLoader.LoadGameConfig();
            _gamePresenter = new GamePresenter(_config);

            CreateViews();
            _gamePresenter.InitializeViews(_gridView, _ghostView, _gridView.transform);

            CreateHUD();
            CreateFocusQueueUI();

            // 创建交互系统
            _mockSdk = new MockLiveSDKAdapter();
            var context = new InteractionContext
            {
                GridModel = _gamePresenter.GridModel,
                BlockSpawner = _gamePresenter.Spawner,
                BlockPresenter = _gamePresenter.Block,
                BlockFactory = _gamePresenter.Factory,
                ClearPresenter = _gamePresenter.Clear,
                EventDispatcher = Infrastructure.Events.EventDispatcher.Instance,
                Config = _config
            };

            _interactionPresenter = new InteractionPresenter(_mockSdk, context, _config);

            // 创建交互 UI
            CreateInteractionUI();

            // 创建粒子特效
            CreateParticleEffects();

            _initialized = true;
            Debug.Log("[Phase5Test] Initialized. Press G to start, R to restart.");
        }

        private void CreateParticleEffects()
        {
            var effectObj = new GameObject("ParticleEffects");
            effectObj.transform.SetParent(transform);
            effectObj.transform.localPosition = Vector3.zero;
            _particleEffects = effectObj.AddComponent<ParticleEffectManager>();
            _particleEffects.Initialize(_gridView.CellSize, _config.Grid.Width);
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

            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();

            _hudView = canvasObj.AddComponent<HUDView>();
        }

        private void CreateFocusQueueUI()
        {
            var canvasObj = _hudView.gameObject;

            var focusObj = new GameObject("FocusQueueUI");
            focusObj.transform.SetParent(canvasObj.transform, false);

            _focusQueueUI = focusObj.AddComponent<FocusQueueUI>();
            _focusQueueUI.Initialize(_gamePresenter.Focus);
        }

        private void CreateInteractionUI()
        {
            var canvasObj = _hudView.gameObject;

            // 左侧效果指示器
            var effectObj = new GameObject("EffectIndicatorUI");
            effectObj.transform.SetParent(canvasObj.transform, false);
            _effectIndicatorUI = effectObj.AddComponent<EffectIndicatorUI>();
            _effectIndicatorUI.Initialize(_interactionPresenter.Effects);

            // 右侧消息流
            var feedObj = new GameObject("InteractionFeedUI");
            feedObj.transform.SetParent(canvasObj.transform, false);
            _interactionFeedUI = feedObj.AddComponent<InteractionFeedUI>();
            _interactionFeedUI.Initialize();

            // 顶部排行条
            var factionObj = new GameObject("FactionBarUI");
            factionObj.transform.SetParent(canvasObj.transform, false);
            _factionBarUI = factionObj.AddComponent<FactionBarUI>();
            _factionBarUI.Initialize(_interactionPresenter.Leaderboard);
        }

        private void SetupCamera()
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = true;

                float gridWidth = _config.Grid.Width;
                float gridHeight = _config.Grid.VisibleRows;

                cam.transform.position = new Vector3(
                    (gridWidth - 1) * 0.5f,
                    (gridHeight - 1) * 0.5f,
                    -10f
                );

                cam.orthographicSize = Mathf.Max(gridHeight * 0.55f, gridWidth * 0.55f / cam.aspect);

                // 设置赛博朋克背景
                SetupBackground(cam);
            }
        }

        private void SetupBackground(Camera cam)
        {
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

        private void Update()
        {
            if (!_initialized) return;

            if (Input.GetKeyDown(KeyCode.G))
            {
                StartGame();
            }
            if (Input.GetKeyDown(KeyCode.R))
            {
                RestartGame();
            }

            if (_gamePresenter.IsPlaying)
            {
                // 同步在线人数
                _interactionPresenter.Likes.OnlineViewerCount = _mockSdk.OnlineViewerCount;
                _gamePresenter.Update(Time.deltaTime);
                _interactionPresenter.Update(Time.deltaTime);
            }
        }

        private void StartGame()
        {
            if (_gamePresenter.IsPlaying) return;
            _interactionPresenter.Initialize();
            _gamePresenter.StartGame();
            Debug.Log("[Phase5Test] Game started!");
        }

        private void RestartGame()
        {
            _interactionPresenter.Shutdown();
            _gamePresenter.Dispose();
            _initialized = false;

            foreach (Transform child in transform)
            {
                Destroy(child.gameObject);
            }

            Invoke(nameof(Initialize), 0.1f);
            Invoke(nameof(StartGame), 0.2f);
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(10, 10, 380, 700));

            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                normal = { textColor = Color.white }
            };
            var boxStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { textColor = Color.white }
            };

            GUILayout.Box("=== Phase 5: Interaction System Test ===", boxStyle);

            if (!_gamePresenter.IsPlaying)
            {
                GUI.color = Color.yellow;
                GUILayout.Label("Press G to start, R to restart", style);
            }
            else
            {
                GUI.color = Color.green;
                GUILayout.Label("Game Running", style);
            }

            GUI.color = Color.white;
            GUILayout.Space(3);

            // 基础信息
            GUILayout.Label($"Score: {_gamePresenter.Score.GetTotalScore()}", style);
            GUILayout.Label($"Height: {_gamePresenter.GridModel.MaxHeight}", style);
            GUILayout.Label($"Active Blocks: {_gamePresenter.ActiveBlockCount}", style);

            // 参数状态
            GUILayout.Space(3);
            GUI.color = Color.cyan;
            GUILayout.Label("--- Parameters ---", style);
            GUI.color = Color.white;
            GUILayout.Label($"TSpawn: {_gamePresenter.Spawner.CurrentSpawnInterval:F2}s " +
                          $"(default: {_config.BlockGeneration.TSpawnDefault}s)", style);
            GUILayout.Label($"TDrop:  {_gamePresenter.Block.CurrentDropInterval:F2}s " +
                          $"(default: {_config.BlockGeneration.TDropDefault}s)", style);

            // 效果列表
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
                        GUI.color = new Color(0.4f, 0.75f, 1f);
                        GUILayout.Label(
                            $"  {active.Effect.EffectName} " +
                            $"{active.RemainingTime:F1}s/{active.TotalDuration:F0}s " +
                            $"(stack={active.StackIndex})", style);
                    }
                }

                // 点赞
                GUILayout.Space(3);
                GUI.color = new Color(1f, 0.8f, 0.2f);
                GUILayout.Label("--- Likes ---", style);
                GUI.color = Color.white;
                var likes = _interactionPresenter.Likes;
                GUILayout.Label($"  Window: {likes.WindowTotal}  Viewers: {likes.OnlineViewerCount}", style);
            }

            // 操控说明
            GUILayout.Space(5);
            GUI.color = Color.cyan;
            GUILayout.Label("Controls:", style);
            GUILayout.Label("  Arrows/WASD - Move/Rotate", style);
            GUILayout.Label("  Space - Hard Drop", style);
            GUILayout.Label("  Tab / Q - Switch Focus", style);
            GUILayout.Label("Interaction:", style);
            GUILayout.Label("  1-8 - Gift Lv1-8", style);
            GUILayout.Label("  C/Numpad0-6 - Comment (Shape)", style);
            GUILayout.Label("  L/Shift+L - Like (+100/+1000)", style);
            GUILayout.Label("  +/- - Online Viewers", style);

            GUILayout.EndArea();
        }

        private void OnDestroy()
        {
            _interactionPresenter?.Shutdown();
            _gamePresenter?.Dispose();
        }
    }
}
