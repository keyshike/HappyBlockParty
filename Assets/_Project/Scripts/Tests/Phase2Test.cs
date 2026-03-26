using System.Collections.Generic;
using UnityEngine;
using BlockParty.Core.Models.Grid;
using BlockParty.Core.Models.Block;
using BlockParty.Core.Views.Game;
using BlockParty.Configuration;

namespace BlockParty.Tests
{
    /// <summary>
    /// Phase 2 测试脚本
    /// 测试网格系统和方块显示
    /// </summary>
    public class Phase2Test : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform _gridContainer;
        [SerializeField] private Transform _blocksContainer;

        [Header("Settings")]
        [SerializeField] private float _cellSize = 1f;

        // 核心组件
        private GridModel _gridModel;
        private GridView _gridView;
        private BlockFactory _blockFactory;
        private GhostView _ghostView;

        // 当前活跃方块
        private readonly List<BlockInstance> _activeBlocks = new();
        private readonly Dictionary<int, BlockView> _blockViews = new();

        // 当前焦点方块
        private BlockInstance _focusedBlock;

        // 配置
        private GameConfig _config;

        private void Start()
        {
            Debug.Log("===== Phase 2 Test Started =====");
            
            Initialize();
            
            Debug.Log("Press SPACE to spawn a new block");
            Debug.Log("Press R to rotate the focused block");
            Debug.Log("Press Arrow Keys to move the focused block");
            Debug.Log("Press L to lock the focused block");
            Debug.Log("Press C to clear full rows");
        }

        private void Initialize()
        {
            // 加载配置
            _config = ConfigLoader.LoadGameConfig();

            // 创建容器
            if (_gridContainer == null)
            {
                var gridObj = new GameObject("GridContainer");
                _gridContainer = gridObj.transform;
            }

            if (_blocksContainer == null)
            {
                var blocksObj = new GameObject("BlocksContainer");
                _blocksContainer = blocksObj.transform;
            }

            // 初始化网格模型
            _gridModel = new GridModel(_config.Grid);
            Debug.Log($"[Phase2Test] Grid created: {_config.Grid.Width}x{_config.Grid.Height}");

            // 初始化网格视图
            var gridViewObj = new GameObject("GridView");
            gridViewObj.transform.SetParent(_gridContainer);
            gridViewObj.transform.localPosition = Vector3.zero;
            _gridView = gridViewObj.AddComponent<GridView>();
            _gridView.Initialize(_gridModel, _config.Grid);

            // 初始化方块工厂
            _blockFactory = new BlockFactory(_config.Grid, _config.BlockGeneration);

            // 初始化幽灵视图
            var ghostObj = new GameObject("GhostView");
            ghostObj.transform.SetParent(_blocksContainer);
            _ghostView = ghostObj.AddComponent<GhostView>();
            _ghostView.Initialize(_cellSize);

            // 调整摄像机
            SetupCamera();

            Debug.Log("[Phase2Test] Initialization complete");
        }

        private void SetupCamera()
        {
            var camera = Camera.main;
            if (camera != null)
            {
                camera.orthographic = true;
                camera.orthographicSize = 12;
                camera.transform.position = new Vector3(
                    _config.Grid.Width * _cellSize * 0.5f - _cellSize * 0.5f,
                    15,
                    -10
                );
                camera.backgroundColor = new Color(0.05f, 0.05f, 0.1f);
            }
        }

        private void Update()
        {
            // 生成方块
            if (Input.GetKeyDown(KeyCode.Space))
            {
                SpawnBlock();
            }

            // 旋转
            if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
            {
                RotateBlock();
            }

            // 移动
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
            {
                MoveBlock(Vector2Int.left);
            }
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
            {
                MoveBlock(Vector2Int.right);
            }
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
            {
                MoveBlock(Vector2Int.down);
            }

            // 锁定
            if (Input.GetKeyDown(KeyCode.L))
            {
                LockBlock();
            }

            // 硬降
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                HardDrop();
            }

            // 清除满行
            if (Input.GetKeyDown(KeyCode.C))
            {
                ClearFullRows();
            }

            // Tab切换焦点
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                SwitchFocus();
            }

            // 更新幽灵方块
            UpdateGhost();
        }

        private void SpawnBlock()
        {
            // 在可视区域顶部生成
            var block = _blockFactory.CreateNext(20);
            _activeBlocks.Add(block);

            // 设置为焦点
            SetFocus(block);

            // 创建视图
            var viewObj = new GameObject($"Block_{block.Id}");
            viewObj.transform.SetParent(_blocksContainer);
            var view = viewObj.AddComponent<BlockView>();
            view.Initialize(block, _cellSize);
            _blockViews[block.Id] = view;

            Debug.Log($"[Phase2Test] Spawned: {block}");
            Debug.Log($"[Phase2Test] Next preview: {string.Join(", ", _blockFactory.PreviewShapes)}");
        }

        private void SetFocus(BlockInstance block)
        {
            // 移除旧焦点
            if (_focusedBlock != null)
            {
                _focusedBlock.IsFocused = false;
                if (_blockViews.TryGetValue(_focusedBlock.Id, out var oldView))
                {
                    oldView.SetFocused(false);
                }
            }

            // 设置新焦点
            _focusedBlock = block;
            if (block != null)
            {
                block.IsFocused = true;
                if (_blockViews.TryGetValue(block.Id, out var newView))
                {
                    newView.SetFocused(true);
                }
            }
        }

        private void SwitchFocus()
        {
            if (_activeBlocks.Count <= 1) return;

            int currentIndex = _activeBlocks.IndexOf(_focusedBlock);
            int nextIndex = (currentIndex + 1) % _activeBlocks.Count;
            SetFocus(_activeBlocks[nextIndex]);

            Debug.Log($"[Phase2Test] Switched focus to: {_focusedBlock}");
        }

        private void MoveBlock(Vector2Int direction)
        {
            if (_focusedBlock == null || _focusedBlock.IsLocked) return;

            var newCells = _focusedBlock.GetCellsAfterMove(direction);
            
            if (_gridModel.CanPlace(newCells))
            {
                _focusedBlock.Move(direction);
                
                if (_blockViews.TryGetValue(_focusedBlock.Id, out var view))
                {
                    view.UpdateVisual();
                }
                
                Debug.Log($"[Phase2Test] Moved to: {_focusedBlock.Position}");
            }
            else
            {
                Debug.Log("[Phase2Test] Move blocked by collision");
            }
        }

        private void RotateBlock()
        {
            if (_focusedBlock == null || _focusedBlock.IsLocked) return;

            int oldRotation = _focusedBlock.Rotation;
            int newRotation = (oldRotation + 1) % 4;
            
            // 尝试墙踢
            var offsets = _focusedBlock.GetWallKickOffsets();
            
            foreach (var offset in offsets)
            {
                var testCells = _focusedBlock.GetCellsAfterRotation(newRotation);
                for (int i = 0; i < testCells.Length; i++)
                {
                    testCells[i] += offset;
                }
                
                if (_gridModel.CanPlace(testCells))
                {
                    _focusedBlock.Rotation = newRotation;
                    _focusedBlock.Position += offset;
                    
                    if (_blockViews.TryGetValue(_focusedBlock.Id, out var view))
                    {
                        view.UpdateVisual();
                    }
                    
                    Debug.Log($"[Phase2Test] Rotated to: {newRotation} with offset {offset}");
                    return;
                }
            }
            
            Debug.Log("[Phase2Test] Rotation blocked");
        }

        private void LockBlock()
        {
            if (_focusedBlock == null || _focusedBlock.IsLocked) return;

            // 锁定到网格
            var cells = _focusedBlock.GetOccupiedCells();
            _gridModel.LockCells(cells, _focusedBlock.Color);
            _focusedBlock.IsLocked = true;

            // 销毁视图
            if (_blockViews.TryGetValue(_focusedBlock.Id, out var view))
            {
                Destroy(view.gameObject);
                _blockViews.Remove(_focusedBlock.Id);
            }

            // 从活跃列表移除
            _activeBlocks.Remove(_focusedBlock);

            // 刷新网格视图
            _gridView.RefreshVisibleCells();

            Debug.Log($"[Phase2Test] Block locked. MaxHeight: {_gridModel.MaxHeight}");

            // 自动检查满行
            var fullRows = _gridModel.GetFullRows();
            if (fullRows.Length > 0)
            {
                Debug.Log($"[Phase2Test] Full rows detected: {string.Join(", ", fullRows)}");
            }

            // 切换焦点
            if (_activeBlocks.Count > 0)
            {
                SetFocus(_activeBlocks[0]);
            }
            else
            {
                _focusedBlock = null;
            }
        }

        private void HardDrop()
        {
            if (_focusedBlock == null || _focusedBlock.IsLocked) return;

            // 找到最低可放置位置
            while (true)
            {
                var newCells = _focusedBlock.GetCellsAfterMove(Vector2Int.down);
                if (_gridModel.CanPlace(newCells))
                {
                    _focusedBlock.Move(Vector2Int.down);
                }
                else
                {
                    break;
                }
            }

            if (_blockViews.TryGetValue(_focusedBlock.Id, out var view))
            {
                view.UpdateVisual();
            }

            Debug.Log($"[Phase2Test] Hard dropped to: {_focusedBlock.Position}");
            
            // 立即锁定
            LockBlock();
        }

        private void ClearFullRows()
        {
            var fullRows = _gridModel.GetFullRows();
            if (fullRows.Length > 0)
            {
                _gridModel.ClearRows(fullRows);
                _gridView.RefreshVisibleCells();
                Debug.Log($"[Phase2Test] Cleared {fullRows.Length} rows: {string.Join(", ", fullRows)}");
            }
            else
            {
                Debug.Log("[Phase2Test] No full rows to clear");
            }
        }

        private void UpdateGhost()
        {
            if (_focusedBlock == null || _focusedBlock.IsLocked)
            {
                _ghostView.Hide();
                return;
            }

            // 计算幽灵位置（方块硬降后的位置）
            var ghostPos = _focusedBlock.Position;
            var tempBlock = _focusedBlock.Clone();
            
            while (true)
            {
                tempBlock.Position = ghostPos + Vector2Int.down;
                if (_gridModel.CanPlace(tempBlock.GetOccupiedCells()))
                {
                    ghostPos = tempBlock.Position;
                }
                else
                {
                    break;
                }
            }

            // 只有当幽灵位置与实际位置不同时才显示
            if (ghostPos != _focusedBlock.Position)
            {
                _ghostView.UpdateGhost(_focusedBlock, ghostPos);
            }
            else
            {
                _ghostView.Hide();
            }
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(10, 10, 300, 400));
            GUILayout.Label("=== Phase 2 Test ===", GUI.skin.box);
            GUILayout.Label($"Active Blocks: {_activeBlocks.Count}");
            GUILayout.Label($"Grid MaxHeight: {_gridModel?.MaxHeight ?? 0}");
            
            if (_focusedBlock != null)
            {
                GUILayout.Label($"Focused: {_focusedBlock.ShapeId} at {_focusedBlock.Position}");
            }

            GUILayout.Space(10);
            GUILayout.Label("Controls:", GUI.skin.box);
            GUILayout.Label("SPACE - Spawn block");
            GUILayout.Label("Arrow/WASD - Move");
            GUILayout.Label("R/Up/W - Rotate");
            GUILayout.Label("L - Lock block");
            GUILayout.Label("Enter - Hard drop");
            GUILayout.Label("C - Clear full rows");
            GUILayout.Label("Tab - Switch focus");
            
            GUILayout.EndArea();
        }
    }
}
