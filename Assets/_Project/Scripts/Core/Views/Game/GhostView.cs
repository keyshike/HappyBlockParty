using UnityEngine;
using BlockParty.Core.Models.Block;

namespace BlockParty.Core.Views.Game
{
    /// <summary>
    /// 幽灵方块视图
    /// 显示方块的预落点
    /// </summary>
    public class GhostView : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private float _cellSize = 1f;
        [SerializeField] private Color _ghostColor = new Color(1f, 1f, 1f, 0.3f);
        [SerializeField] private int _sortingOrder = 5;

        private SpriteRenderer[] _cellRenderers;
        private Sprite _cellSprite;
        private int _viewOffsetY;

        /// <summary>
        /// 初始化幽灵视图
        /// </summary>
        public void Initialize(float cellSize)
        {
            _cellSize = cellSize;
            _cellSprite = SpriteAssetManager.GetGhostSprite();
            
            // 创建4个单元格渲染器
            _cellRenderers = new SpriteRenderer[4];
            for (int i = 0; i < 4; i++)
            {
                var cellObj = new GameObject($"GhostCell_{i}");
                cellObj.transform.SetParent(transform);
                cellObj.transform.localScale = Vector3.one * _cellSize * 0.9f;

                var renderer = cellObj.AddComponent<SpriteRenderer>();
                renderer.sprite = _cellSprite;
                renderer.color = _ghostColor;
                renderer.sortingOrder = _sortingOrder;
                
                _cellRenderers[i] = renderer;
            }

            Hide();
        }

        /// <summary>
        /// 更新幽灵方块位置
        /// </summary>
        public void UpdateGhost(BlockInstance block, Vector2Int ghostPosition)
        {
            if (block == null)
            {
                Hide();
                return;
            }

            gameObject.SetActive(true);
            
            // 获取幽灵位置的单元格
            var localCells = Configuration.BlockConfig.GetCells(block.ShapeId, block.Rotation);
            var color = block.Color;
            color.a = _ghostColor.a;

            // 更新每个单元格
            for (int i = 0; i < _cellRenderers.Length && i < localCells.Length; i++)
            {
                var worldPos = ghostPosition + localCells[i];
                _cellRenderers[i].transform.localPosition = new Vector3(
                    worldPos.x * _cellSize,
                    (worldPos.y - _viewOffsetY) * _cellSize,
                    0
                );
                _cellRenderers[i].color = color;
                _cellRenderers[i].enabled = true;
            }

            // 隐藏多余的
            for (int i = localCells.Length; i < _cellRenderers.Length; i++)
            {
                _cellRenderers[i].enabled = false;
            }
        }

        /// <summary>
        /// 设置可视区域偏移
        /// </summary>
        public void SetViewOffset(int offsetY)
        {
            _viewOffsetY = offsetY;
        }

        /// <summary>
        /// 隐藏幽灵方块
        /// </summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
