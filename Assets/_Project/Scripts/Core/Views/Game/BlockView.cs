using System.Collections.Generic;
using UnityEngine;
using BlockParty.Core.Models.Block;
using BlockParty.Configuration;

namespace BlockParty.Core.Views.Game
{
    /// <summary>
    /// 方块视图
    /// 负责渲染单个下落中的方块（带霓虹发光效果）
    /// </summary>
    public class BlockView : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private float _cellSize = 1f;
        [SerializeField] private int _sortingOrder = 10;
        
        [Header("Focus Visual")]
        [SerializeField] private Color _focusGlowColor = new Color(1f, 0.9f, 0.5f, 1f);
        [SerializeField] private float _nonFocusAlpha = 0.6f;

        [Header("Neon Glow")]
        [SerializeField] private float _glowIntensity = 1.0f;
        [SerializeField] private float _glowSize = 0.15f;
        [SerializeField] private float _focusGlowBoost = 0.5f;

        // 方块实例引用
        private BlockInstance _blockInstance;
        
        // 单元格渲染器
        private readonly List<SpriteRenderer> _cellRenderers = new();
        private readonly List<SpriteRenderer> _glowRenderers = new();
        private readonly List<SpriteRenderer> _durabilityRenderers = new();
        
        // 基础精灵和材质
        private Sprite _cellSprite;
        private Sprite _glowSprite;
        private Material _neonMaterial;
        private Material _glowMaterial;
        
        // 是否使用外部皮肤（预着色，不需要 tint）
        private bool _isSkinned;
        
        // 是否已初始化
        private bool _isInitialized;

        // 可视区域偏移
        private int _viewOffsetY;

        /// <summary>
        /// 关联的方块实例ID
        /// </summary>
        public int BlockId => _blockInstance?.Id ?? -1;

        /// <summary>
        /// 初始化方块视图
        /// </summary>
        public void Initialize(BlockInstance block, float cellSize)
        {
            _blockInstance = block;
            _cellSize = cellSize;
            
            CreateMaterials();
            _cellSprite = SpriteAssetManager.GetBlockCellSprite(block.ShapeId);
            _glowSprite = SpriteAssetManager.GetBlockGlowSprite();
            _isSkinned = SpriteAssetManager.IsBlockSkinned(block.ShapeId);
            
            // 创建4个单元格渲染器
            CreateCellRenderers();
            
            // 更新视觉
            UpdateVisual();
            
            _isInitialized = true;
            
            Debug.Log($"[BlockView] Initialized for {block}");
        }

        /// <summary>
        /// 创建材质
        /// </summary>
        private void CreateMaterials()
        {
            var neonShader = Shader.Find("BlockParty/NeonBlock");
            if (neonShader != null)
            {
                _neonMaterial = new Material(neonShader);
                _neonMaterial.SetFloat("_GlowIntensity", _glowIntensity);
                _neonMaterial.SetFloat("_GlowSize", _glowSize);
            }
            
            // 简单的发光层材质
            var defaultShader = Shader.Find("Sprites/Default");
            if (defaultShader != null)
            {
                _glowMaterial = new Material(defaultShader);
            }
        }

        /// <summary>
        /// 创建单元格渲染器
        /// </summary>
        private void CreateCellRenderers()
        {
            // 清除旧的
            foreach (var renderer in _cellRenderers)
            {
                if (renderer != null)
                    Destroy(renderer.gameObject);
            }
            _cellRenderers.Clear();
            
            foreach (var renderer in _glowRenderers)
            {
                if (renderer != null)
                    Destroy(renderer.gameObject);
            }
            _glowRenderers.Clear();

            foreach (var renderer in _durabilityRenderers)
            {
                if (renderer != null)
                    Destroy(renderer.gameObject);
            }
            _durabilityRenderers.Clear();

            // 方块通常有4个单元格
            for (int i = 0; i < 4; i++)
            {
                // 发光层（在下方）
                var glowObj = new GameObject($"Glow_{i}");
                glowObj.transform.SetParent(transform);
                glowObj.transform.localScale = Vector3.one * _cellSize * 1.3f;
                
                var glowRenderer = glowObj.AddComponent<SpriteRenderer>();
                glowRenderer.sprite = _glowSprite;
                glowRenderer.sortingOrder = _sortingOrder - 1;
                if (_glowMaterial != null)
                    glowRenderer.material = _glowMaterial;
                _glowRenderers.Add(glowRenderer);
                
                // 主体层
                var cellObj = new GameObject($"Cell_{i}");
                cellObj.transform.SetParent(transform);
                cellObj.transform.localScale = Vector3.one * _cellSize * 0.9f;

                var renderer = cellObj.AddComponent<SpriteRenderer>();
                renderer.sprite = _cellSprite;
                renderer.sortingOrder = _sortingOrder;
                if (_neonMaterial != null)
                    renderer.material = _neonMaterial;
                
                _cellRenderers.Add(renderer);

                // 耐久数字层
                var durObj = new GameObject($"Dur_{i}");
                durObj.transform.SetParent(transform);
                durObj.transform.localScale = Vector3.one * _cellSize * 0.6f;

                var durRenderer = durObj.AddComponent<SpriteRenderer>();
                durRenderer.sprite = null;
                durRenderer.color = Color.white;
                durRenderer.sortingOrder = _sortingOrder + 1;
                _durabilityRenderers.Add(durRenderer);
            }
        }

        /// <summary>
        /// 更新视觉显示
        /// </summary>
        public void UpdateVisual()
        {
            if (_blockInstance == null) return;

            var cells = _blockInstance.GetOccupiedCells();
            var color = _isSkinned ? Color.white : _blockInstance.Color;
            
            // 发光颜色（更亮）
            Color glowColor = _blockInstance.Color;
            glowColor.a = _blockInstance.IsFocused ? 0.6f : 0.35f;
            
            // 根据焦点状态调整颜色
            if (!_blockInstance.IsFocused)
            {
                color.a = _nonFocusAlpha;
            }

            // 更新每个单元格的位置和颜色
            for (int i = 0; i < _cellRenderers.Count && i < cells.Length; i++)
            {
                var localPos = new Vector3(
                    (cells[i].x - _blockInstance.Position.x) * _cellSize,
                    (cells[i].y - _blockInstance.Position.y) * _cellSize,
                    0
                );
                
                // 主体
                _cellRenderers[i].transform.localPosition = localPos;
                _cellRenderers[i].color = color;
                _cellRenderers[i].enabled = true;
                
                // 发光
                _glowRenderers[i].transform.localPosition = localPos;
                _glowRenderers[i].color = glowColor;
                _glowRenderers[i].enabled = true;

                // 耐久数字
                _durabilityRenderers[i].transform.localPosition = localPos;
                int dur = _blockInstance.Durability;
                if (dur > 1 && dur <= 9)
                {
                    _durabilityRenderers[i].sprite = SpriteAssetManager.GetDigitSprite(dur);
                    _durabilityRenderers[i].enabled = true;
                }
                else
                {
                    _durabilityRenderers[i].sprite = null;
                    _durabilityRenderers[i].enabled = false;
                }
            }

            // 隐藏多余的渲染器
            for (int i = cells.Length; i < _cellRenderers.Count; i++)
            {
                _cellRenderers[i].enabled = false;
                _glowRenderers[i].enabled = false;
                _durabilityRenderers[i].enabled = false;
            }

            // 更新整体位置
            UpdatePosition();
        }

        /// <summary>
        /// 更新位置
        /// </summary>
        public void UpdatePosition()
        {
            if (_blockInstance == null) return;
            
            transform.localPosition = new Vector3(
                _blockInstance.Position.x * _cellSize,
                (_blockInstance.Position.y - _viewOffsetY) * _cellSize,
                0
            );
        }

        /// <summary>
        /// 设置可视区域偏移
        /// </summary>
        public void SetViewOffset(int offsetY)
        {
            _viewOffsetY = offsetY;
            UpdatePosition();
        }

        /// <summary>
        /// 设置焦点状态
        /// </summary>
        public void SetFocused(bool isFocused)
        {
            if (_blockInstance == null) return;
            
            _blockInstance.IsFocused = isFocused;
            
            // 更新颜色
            var color = _isSkinned ? Color.white : _blockInstance.Color;
            Color glowColor = _blockInstance.Color;
            
            if (!isFocused)
            {
                color.a = _nonFocusAlpha;
                glowColor.a = 0.35f;
            }
            else
            {
                glowColor.a = 0.6f;
            }

            for (int i = 0; i < _cellRenderers.Count; i++)
            {
                _cellRenderers[i].color = color;
                _glowRenderers[i].color = glowColor;
            }
        }

        /// <summary>
        /// 播放移动动画
        /// </summary>
        public void PlayMoveAnimation(Vector2Int from, Vector2Int to)
        {
            UpdatePosition();
        }

        /// <summary>
        /// 播放旋转动画
        /// </summary>
        public void PlayRotateAnimation(int fromRotation, int toRotation)
        {
            UpdateVisual();
        }

        /// <summary>
        /// 播放锁定动画
        /// </summary>
        public void PlayLockAnimation()
        {
            Debug.Log($"[BlockView] Block {BlockId} locked");
        }

        /// <summary>
        /// 播放硬降动画
        /// </summary>
        public void PlayHardDropAnimation(Vector2Int from, Vector2Int to)
        {
            UpdatePosition();
        }

        /// <summary>
        /// 检查是否在可视区域内
        /// </summary>
        public bool IsInVisibleArea(int viewY, int visibleRows)
        {
            if (_blockInstance == null) return false;
            
            int blockMinY = _blockInstance.GetLowestY();
            int blockMaxY = _blockInstance.GetHighestY();
            
            return blockMaxY >= viewY && blockMinY < viewY + visibleRows;
        }

        private void OnDestroy()
        {
            foreach (var renderer in _cellRenderers)
            {
                if (renderer != null)
                    Destroy(renderer.gameObject);
            }
            _cellRenderers.Clear();
            
            foreach (var renderer in _glowRenderers)
            {
                if (renderer != null)
                    Destroy(renderer.gameObject);
            }
            _glowRenderers.Clear();

            foreach (var renderer in _durabilityRenderers)
            {
                if (renderer != null)
                    Destroy(renderer.gameObject);
            }
            _durabilityRenderers.Clear();
            
            if (_neonMaterial != null)
                Destroy(_neonMaterial);
            if (_glowMaterial != null)
                Destroy(_glowMaterial);
        }
    }
}
