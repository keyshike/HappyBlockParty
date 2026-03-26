using UnityEngine;
using UnityEngine.UI;
using BlockParty.Core.Presenters;
using BlockParty.Core.Views.Game;
using BlockParty.Core.Views.UI;
using BlockParty.Configuration;

namespace BlockParty.Tests
{
    /// <summary>
    /// Phase 3 测试脚本
    /// 测试完整的核心游戏循环：生成、下落、移动、旋转、锁定、消除、得分
    /// 
    /// 使用方法：
    /// 1. 将此脚本挂载到场景中的空GameObject上
    /// 2. 运行游戏
    /// 3. 按G键开始游戏
    /// 
    /// 操控说明：
    ///   ←/A     - 左移
    ///   →/D     - 右移
    ///   ↓/S     - 软降（加速下落）
    ///   ↑/W     - 顺时针旋转
    ///   Z       - 逆时针旋转
    ///   Space   - 硬降（直接落到底部）
    ///   Tab     - 切换焦点方块
    ///   G       - 开始游戏
    ///   R       - 重新开始
    /// </summary>
    public class Phase3Test : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private bool _autoStart = false;

        private GamePresenter _gamePresenter;
        private GridView _gridView;
        private GhostView _ghostView;
        private HUDView _hudView;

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

            // 加载配置
            _config = ConfigLoader.LoadGameConfig();

            // 创建游戏控制器
            _gamePresenter = new GamePresenter(_config);

            // 创建视图
            CreateViews();

            // 初始化视图
            _gamePresenter.InitializeViews(_gridView, _ghostView, _gridView.transform);

            // 创建HUD
            CreateHUD();

            _initialized = true;
            Debug.Log("[Phase3Test] Initialized. Press G to start game, R to restart.");
        }

        private void CreateViews()
        {
            // 创建网格视图
            var gridObj = new GameObject("GameGrid");
            gridObj.transform.SetParent(transform);
            gridObj.transform.localPosition = Vector3.zero;
            _gridView = gridObj.AddComponent<GridView>();

            // 创建幽灵视图
            var ghostObj = new GameObject("GhostBlock");
            ghostObj.transform.SetParent(gridObj.transform);
            ghostObj.transform.localPosition = Vector3.zero;
            _ghostView = ghostObj.AddComponent<GhostView>();

            // 调整摄像机
            SetupCamera();
        }

        private void CreateHUD()
        {
            // 创建HUD Canvas
            var canvasObj = new GameObject("HUDCanvas");
            canvasObj.transform.SetParent(transform);

            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();

            _hudView = canvasObj.AddComponent<HUDView>();
        }

        private void SetupCamera()
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = true;

                float gridWidth = _config.Grid.Width;
                float gridHeight = _config.Grid.VisibleRows;

                // 使网格居中
                cam.transform.position = new Vector3(
                    (gridWidth - 1) * 0.5f,
                    (gridHeight - 1) * 0.5f,
                    -10f
                );

                // 设置正交尺寸确保网格完整可见
                cam.orthographicSize = Mathf.Max(gridHeight * 0.55f, gridWidth * 0.55f / cam.aspect);
            }
        }

        private void Update()
        {
            if (!_initialized) return;

            // 快捷键
            if (Input.GetKeyDown(KeyCode.G))
            {
                StartGame();
            }
            if (Input.GetKeyDown(KeyCode.R))
            {
                RestartGame();
            }

            // 更新游戏
            if (_gamePresenter.IsPlaying)
            {
                _gamePresenter.Update(Time.deltaTime);
            }
        }

        private void StartGame()
        {
            if (_gamePresenter.IsPlaying) return;
            _gamePresenter.StartGame();
            Debug.Log("[Phase3Test] Game started!");
        }

        private void RestartGame()
        {
            _gamePresenter.Dispose();
            _initialized = false;

            // 清理场景
            foreach (Transform child in transform)
            {
                Destroy(child.gameObject);
            }

            // 重新初始化
            Invoke(nameof(Initialize), 0.1f);
            Invoke(nameof(StartGame), 0.2f);
        }

        private void OnGUI()
        {
            // 调试信息
            GUILayout.BeginArea(new Rect(10, 10, 300, 400));
            
            GUI.color = Color.white;
            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                normal = { textColor = Color.white }
            };
            var boxStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { textColor = Color.white }
            };

            GUILayout.Box("=== Phase 3: Core Gameplay Test ===", boxStyle);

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
            GUILayout.Space(5);

            GUILayout.Label($"Score: {_gamePresenter.Score.GetTotalScore()}", style);
            GUILayout.Label($"Combo: {_gamePresenter.Score.GetComboCount()}", style);
            GUILayout.Label($"Max Combo: {_gamePresenter.Score.GetMaxCombo()}", style);
            GUILayout.Label($"Rows Cleared: {_gamePresenter.Score.GetTotalRowsCleared()}", style);
            GUILayout.Label($"Height: {_gamePresenter.GridModel.MaxHeight}", style);
            GUILayout.Label($"Active Blocks: {_gamePresenter.ActiveBlockCount}", style);

            var focused = _gamePresenter.FocusedBlock;
            if (focused != null)
            {
                GUILayout.Space(5);
                GUILayout.Label($"Focused: {focused.ShapeId} at {focused.Position}", style);
                GUILayout.Label($"  Rotation: {focused.Rotation}", style);
                GUILayout.Label($"  Grounded: {focused.IsGrounded}", style);
                GUILayout.Label($"  Locked: {focused.IsLocked}", style);
            }

            GUILayout.Space(10);
            GUI.color = Color.cyan;
            GUILayout.Label("Controls:", style);
            GUILayout.Label("  Arrows/WASD - Move/Rotate", style);
            GUILayout.Label("  Z - Rotate CCW", style);
            GUILayout.Label("  Space - Hard Drop", style);
            GUILayout.Label("  Tab - Switch Focus", style);
            GUILayout.Label("  G - Start, R - Restart", style);

            GUILayout.EndArea();
        }

        private void OnDestroy()
        {
            _gamePresenter?.Dispose();
        }
    }
}
