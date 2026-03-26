using UnityEngine;
using UnityEngine.UI;
using BlockParty.Core.Presenters;
using BlockParty.Core.Views.Game;
using BlockParty.Core.Views.UI;
using BlockParty.Configuration;

namespace BlockParty.Tests
{
    /// <summary>
    /// Phase 4 测试脚本
    /// 测试多方块同屏 + 焦点切换 + 方块间碰撞
    ///
    /// 使用方法：
    /// 1. 将此脚本挂载到场景中的空GameObject上
    /// 2. 运行游戏
    /// 3. 按G键开始游戏
    ///
    /// 操控说明：
    ///   ←/A     - 左移（仅焦点方块）
    ///   →/D     - 右移（仅焦点方块）
    ///   ↓/S     - 软降
    ///   ↑/W     - 顺时针旋转
    ///   Z       - 逆时针旋转
    ///   Space   - 硬降
    ///   Tab     - 切换焦点方块（正向）
    ///   Shift+Tab / Q - 切换焦点方块（反向）
    ///   G       - 开始游戏
    ///   R       - 重新开始
    ///
    /// 验证要点：
    /// - 同屏最多5个方块同时下落
    /// - Tab切换焦点（正向），Q/Shift+Tab切换焦点（反向）
    /// - 焦点方块全彩，非焦点半透明
    /// - 方块之间有碰撞，不会穿过彼此
    /// - 非焦点方块只垂直下落
    /// - 右侧显示焦点队列
    /// </summary>
    public class Phase4Test : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private bool _autoStart = false;

        private GamePresenter _gamePresenter;
        private GridView _gridView;
        private GhostView _ghostView;
        private HUDView _hudView;
        private FocusQueueUI _focusQueueUI;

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

            _initialized = true;
            Debug.Log("[Phase4Test] Initialized. Press G to start, R to restart.");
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
            // 创建焦点队列UI在HUD Canvas下
            var canvasObj = _hudView.gameObject;

            var focusObj = new GameObject("FocusQueueUI");
            focusObj.transform.SetParent(canvasObj.transform, false);

            _focusQueueUI = focusObj.AddComponent<FocusQueueUI>();
            _focusQueueUI.Initialize(_gamePresenter.Focus);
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
            }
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
                _gamePresenter.Update(Time.deltaTime);
            }
        }

        private void StartGame()
        {
            if (_gamePresenter.IsPlaying) return;
            _gamePresenter.StartGame();
            Debug.Log("[Phase4Test] Game started!");
        }

        private void RestartGame()
        {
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
            GUILayout.BeginArea(new Rect(10, 10, 320, 500));

            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                normal = { textColor = Color.white }
            };
            var boxStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { textColor = Color.white }
            };

            GUILayout.Box("=== Phase 4: Focus System Test ===", boxStyle);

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

            // 焦点信息
            GUILayout.Space(5);
            GUI.color = Color.yellow;
            GUILayout.Label("--- Focus Queue ---", style);
            GUI.color = Color.white;

            var focusQueue = _gamePresenter.Focus.FocusQueue;
            for (int i = 0; i < focusQueue.Count; i++)
            {
                var block = focusQueue[i];
                bool isCurrent = block == _gamePresenter.FocusedBlock;
                string prefix = isCurrent ? ">> " : "   ";
                GUI.color = isCurrent ? Color.yellow : Color.gray;
                GUILayout.Label($"{prefix}[{i}] {block.ShapeId} at {block.Position} " +
                    $"(Grounded={block.IsGrounded})", style);
            }

            GUI.color = Color.white;
            var focused = _gamePresenter.FocusedBlock;
            if (focused != null)
            {
                GUILayout.Space(5);
                GUILayout.Label($"Focused: {focused.ShapeId} at {focused.Position}", style);
                GUILayout.Label($"  Rotation: {focused.Rotation}", style);
                GUILayout.Label($"  Grounded: {focused.IsGrounded}", style);
            }

            GUILayout.Space(10);
            GUI.color = Color.cyan;
            GUILayout.Label("Controls:", style);
            GUILayout.Label("  Arrows/WASD - Move/Rotate", style);
            GUILayout.Label("  Z - Rotate CCW", style);
            GUILayout.Label("  Space - Hard Drop", style);
            GUILayout.Label("  Tab - Switch Focus (Forward)", style);
            GUILayout.Label("  Shift+Tab / Q - Switch Focus (Backward)", style);
            GUILayout.Label("  G - Start, R - Restart", style);

            GUILayout.EndArea();
        }

        private void OnDestroy()
        {
            _gamePresenter?.Dispose();
        }
    }
}
