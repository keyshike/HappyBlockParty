using UnityEngine;
using BlockParty.Core.Models.Grid;
using BlockParty.Configuration;

namespace BlockParty.Core.Views.Game
{
    /// <summary>
    /// 网格视图
    /// 负责渲染网格背景和已锁定的方块（带霓虹发光效果 + 耐久数字）
    /// </summary>
    public class GridView : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform _cellContainer;
        [SerializeField] private Transform _gridLinesContainer;

        [Header("Prefabs")]
        [SerializeField] private GameObject _cellPrefab;
        [SerializeField] private GameObject _gridLinePrefab;

        [Header("Settings")]
        [SerializeField] private float _cellSize = 1f;
        [SerializeField] private Color _gridLineColor = new Color(0.3f, 0.3f, 0.4f, 0.3f);
        [SerializeField] private Color _backgroundColor = new Color(0.05f, 0.05f, 0.1f, 0.8f);
        [SerializeField] private bool _showGridLines = true;

        [Header("Neon Glow")]
        [SerializeField] private float _glowAlpha = 0.4f;
        [SerializeField] private float _glowScale = 1.25f;

        // 网格数据引用
        private GridModel _gridModel;
        
        // 已渲染的单元格精灵
        private SpriteRenderer[,] _cellRenderers;
        private SpriteRenderer[,] _glowRenderers;
        private SpriteRenderer[,] _durabilityRenderers;
        
        // 精灵和材质
        private Sprite _cellSprite;
        private Sprite _glowSprite;
        private Material _neonMaterial;
        private Sprite[] _digitSprites; // index 0-9
        
        // 可视区域
        private int _visibleRows;
        private int _currentViewY;
        
        // 网格配置
        private int _gridWidth;
        private int _gridHeight;

        public void Initialize(GridModel gridModel, GridConfig config)
        {
            _gridModel = gridModel;
            _gridWidth = config.Width;
            _gridHeight = config.Height;
            _visibleRows = config.VisibleRows;
            _currentViewY = 0;

            if (_cellContainer == null)
            {
                var containerObj = new GameObject("Cells");
                containerObj.transform.SetParent(transform);
                containerObj.transform.localPosition = Vector3.zero;
                _cellContainer = containerObj.transform;
            }

            if (_gridLinesContainer == null)
            {
                var linesObj = new GameObject("GridLines");
                linesObj.transform.SetParent(transform);
                linesObj.transform.localPosition = Vector3.zero;
                _gridLinesContainer = linesObj.transform;
            }

            CreateSpritesAndMaterials();

            int rowCount = _visibleRows + 5;
            _cellRenderers = new SpriteRenderer[_gridWidth, rowCount];
            _glowRenderers = new SpriteRenderer[_gridWidth, rowCount];
            _durabilityRenderers = new SpriteRenderer[_gridWidth, rowCount];
            CreateCellRenderers();

            if (_showGridLines)
                CreateGridLines();

            CreateBackground();

            Debug.Log($"[GridView] Initialized: {_gridWidth}x{_visibleRows} visible cells");
        }

        private void CreateSpritesAndMaterials()
        {
            _cellSprite = CreateCellSprite();
            _glowSprite = CreateGlowSprite();
            
            var neonShader = Shader.Find("BlockParty/NeonBlock");
            if (neonShader != null)
                _neonMaterial = new Material(neonShader);

            // 生成数字精灵（0-9）
            _digitSprites = new Sprite[10];
            for (int d = 0; d <= 9; d++)
                _digitSprites[d] = DigitSpriteUtil.CreateDigitSprite(d);
        }

        private void CreateCellRenderers()
        {
            for (int x = 0; x < _gridWidth; x++)
            {
                for (int y = 0; y < _visibleRows + 5; y++)
                {
                    // 发光层
                    var glowObj = new GameObject($"Glow_{x}_{y}");
                    glowObj.transform.SetParent(_cellContainer);
                    glowObj.transform.localPosition = new Vector3(x * _cellSize, y * _cellSize, 0);
                    glowObj.transform.localScale = Vector3.one * _cellSize * _glowScale;
                    
                    var glowRenderer = glowObj.AddComponent<SpriteRenderer>();
                    glowRenderer.sprite = _glowSprite;
                    glowRenderer.color = Color.clear;
                    glowRenderer.sortingOrder = 0;
                    _glowRenderers[x, y] = glowRenderer;
                    
                    // 主体层
                    var cellObj = new GameObject($"Cell_{x}_{y}");
                    cellObj.transform.SetParent(_cellContainer);
                    cellObj.transform.localPosition = new Vector3(x * _cellSize, y * _cellSize, 0);
                    cellObj.transform.localScale = Vector3.one * _cellSize * 0.92f;

                    var renderer = cellObj.AddComponent<SpriteRenderer>();
                    renderer.sprite = _cellSprite;
                    renderer.color = Color.clear;
                    renderer.sortingOrder = 1;
                    if (_neonMaterial != null)
                        renderer.material = _neonMaterial;

                    _cellRenderers[x, y] = renderer;

                    // 耐久数字层（SpriteRenderer）
                    var durObj = new GameObject($"Dur_{x}_{y}");
                    durObj.transform.SetParent(_cellContainer);
                    durObj.transform.localPosition = new Vector3(x * _cellSize, y * _cellSize, 0);
                    durObj.transform.localScale = Vector3.one * _cellSize * 0.6f;

                    var durRenderer = durObj.AddComponent<SpriteRenderer>();
                    durRenderer.sprite = null;
                    durRenderer.color = Color.white;
                    durRenderer.sortingOrder = 3;
                    _durabilityRenderers[x, y] = durRenderer;
                }
            }
        }

        private void CreateGridLines()
        {
            for (int x = 0; x <= _gridWidth; x++)
            {
                var lineObj = new GameObject($"VLine_{x}");
                lineObj.transform.SetParent(_gridLinesContainer);
                var lr = lineObj.AddComponent<LineRenderer>();
                lr.positionCount = 2;
                lr.startWidth = 0.02f;
                lr.endWidth = 0.02f;
                lr.startColor = _gridLineColor;
                lr.endColor = _gridLineColor;
                lr.material = new Material(Shader.Find("Sprites/Default"));
                lr.sortingOrder = 0;
                lr.SetPosition(0, new Vector3(x * _cellSize - _cellSize * 0.5f, -_cellSize * 0.5f, 0));
                lr.SetPosition(1, new Vector3(x * _cellSize - _cellSize * 0.5f, _visibleRows * _cellSize - _cellSize * 0.5f, 0));
            }

            for (int y = 0; y <= _visibleRows; y++)
            {
                var lineObj = new GameObject($"HLine_{y}");
                lineObj.transform.SetParent(_gridLinesContainer);
                var lr = lineObj.AddComponent<LineRenderer>();
                lr.positionCount = 2;
                lr.startWidth = 0.02f;
                lr.endWidth = 0.02f;
                lr.startColor = _gridLineColor;
                lr.endColor = _gridLineColor;
                lr.material = new Material(Shader.Find("Sprites/Default"));
                lr.sortingOrder = 0;
                lr.SetPosition(0, new Vector3(-_cellSize * 0.5f, y * _cellSize - _cellSize * 0.5f, 0));
                lr.SetPosition(1, new Vector3(_gridWidth * _cellSize - _cellSize * 0.5f, y * _cellSize - _cellSize * 0.5f, 0));
            }
        }

        private void CreateBackground()
        {
            var bgObj = new GameObject("Background");
            bgObj.transform.SetParent(transform);
            bgObj.transform.localPosition = new Vector3(
                (_gridWidth - 1) * _cellSize * 0.5f,
                (_visibleRows - 1) * _cellSize * 0.5f,
                1f
            );

            var bgRenderer = bgObj.AddComponent<SpriteRenderer>();
            bgRenderer.sprite = CreateSimpleSprite();
            bgRenderer.color = _backgroundColor;
            bgRenderer.sortingOrder = -10;
            bgRenderer.transform.localScale = new Vector3(
                _gridWidth * _cellSize * 1.02f,
                _visibleRows * _cellSize * 1.02f,
                1f
            );
        }

        private Sprite CreateCellSprite()
        {
            int size = 64;
            var texture = new Texture2D(size, size);
            texture.filterMode = FilterMode.Bilinear;
            var colors = new Color[size * size];
            int border = 3;
            int innerBorder = 5;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Color c;
                    if (x < border || x >= size - border || y < border || y >= size - border)
                        c = new Color(1f, 1f, 1f, 0.9f);
                    else if (x < innerBorder || x >= size - innerBorder || y < innerBorder || y >= size - innerBorder)
                        c = new Color(1f, 1f, 1f, 0.5f);
                    else
                    {
                        float fy = (float)(y - innerBorder) / (size - 2 * innerBorder);
                        float brightness = 0.65f + 0.35f * fy;
                        c = new Color(brightness, brightness, brightness, 1f);
                    }
                    colors[y * size + x] = c;
                }
            }
            texture.SetPixels(colors);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private Sprite CreateGlowSprite()
        {
            int size = 64;
            var texture = new Texture2D(size, size);
            texture.filterMode = FilterMode.Bilinear;
            var colors = new Color[size * size];
            float center = size / 2f;
            float maxDist = size / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distX = Mathf.Abs(x - center) / maxDist;
                    float distY = Mathf.Abs(y - center) / maxDist;
                    float dist = Mathf.Max(distX, distY);
                    float alpha = 1f - Mathf.SmoothStep(0.35f, 1f, dist);
                    colors[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            texture.SetPixels(colors);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private Sprite CreateSimpleSprite()
        {
            var texture = new Texture2D(4, 4);
            var colors = new Color[16];
            for (int i = 0; i < 16; i++)
                colors[i] = Color.white;
            texture.SetPixels(colors);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
        }

        public void UpdateViewPosition(int viewY)
        {
            _currentViewY = viewY;
            RefreshVisibleCells();
        }

        public void RefreshVisibleCells()
        {
            if (_gridModel == null) return;

            for (int x = 0; x < _gridWidth; x++)
            {
                for (int localY = 0; localY < _visibleRows + 5; localY++)
                {
                    int worldY = _currentViewY + localY;
                    
                    if (worldY >= 0 && worldY < _gridHeight)
                    {
                        var state = _gridModel.GetCellState(x, worldY);
                        
                        if (state == CellState.Occupied)
                        {
                            int durability = _gridModel.GetCellDurability(x, worldY);
                            float dFactor = Mathf.Min(durability, 5);

                            Color cellColor = _gridModel.GetCellColor(x, worldY);
                            cellColor = Color.Lerp(cellColor, Color.white, (dFactor - 1) * 0.15f);
                            _cellRenderers[x, localY].color = cellColor;
                            
                            Color glowColor = _gridModel.GetCellColor(x, worldY);
                            glowColor.a = _glowAlpha * (1f + (dFactor - 1) * 0.35f);
                            _glowRenderers[x, localY].color = glowColor;

                            float scale = _cellSize * _glowScale * (1f + (dFactor - 1) * 0.08f);
                            _glowRenderers[x, localY].transform.localScale = Vector3.one * scale;

                            // 耐久数字：>1 时显示
                            if (durability > 1 && durability <= 9)
                            {
                                _durabilityRenderers[x, localY].sprite = _digitSprites[durability];
                                _durabilityRenderers[x, localY].color = Color.white;
                            }
                            else
                            {
                                _durabilityRenderers[x, localY].sprite = null;
                            }
                        }
                        else
                        {
                            _cellRenderers[x, localY].color = Color.clear;
                            _glowRenderers[x, localY].color = Color.clear;
                            _durabilityRenderers[x, localY].sprite = null;
                        }
                    }
                    else
                    {
                        _cellRenderers[x, localY].color = Color.clear;
                        _glowRenderers[x, localY].color = Color.clear;
                        _durabilityRenderers[x, localY].sprite = null;
                    }
                }
            }
        }

        public void RefreshCell(int x, int worldY)
        {
            int localY = worldY - _currentViewY;
            
            if (localY < 0 || localY >= _visibleRows + 5) return;
            if (x < 0 || x >= _gridWidth) return;

            var state = _gridModel.GetCellState(x, worldY);
            
            if (state == CellState.Occupied)
            {
                int durability = _gridModel.GetCellDurability(x, worldY);
                float dFactor = Mathf.Min(durability, 5);

                Color cellColor = _gridModel.GetCellColor(x, worldY);
                cellColor = Color.Lerp(cellColor, Color.white, (dFactor - 1) * 0.15f);
                _cellRenderers[x, localY].color = cellColor;
                
                Color glowColor = _gridModel.GetCellColor(x, worldY);
                glowColor.a = _glowAlpha * (1f + (dFactor - 1) * 0.35f);
                _glowRenderers[x, localY].color = glowColor;

                float scale = _cellSize * _glowScale * (1f + (dFactor - 1) * 0.08f);
                _glowRenderers[x, localY].transform.localScale = Vector3.one * scale;

                if (durability > 1 && durability <= 9)
                {
                    _durabilityRenderers[x, localY].sprite = _digitSprites[durability];
                    _durabilityRenderers[x, localY].color = Color.white;
                }
                else
                {
                    _durabilityRenderers[x, localY].sprite = null;
                }
            }
            else
            {
                _cellRenderers[x, localY].color = Color.clear;
                _glowRenderers[x, localY].color = Color.clear;
                _durabilityRenderers[x, localY].sprite = null;
            }
        }

        public void RefreshRow(int worldY)
        {
            for (int x = 0; x < _gridWidth; x++)
                RefreshCell(x, worldY);
        }

        public void PlayClearAnimation(int[] rows)
        {
            foreach (var row in rows)
                RefreshRow(row);
        }

        public Vector3 GridToWorldPosition(int gridX, int gridY)
        {
            int localY = gridY - _currentViewY;
            return transform.position + new Vector3(gridX * _cellSize, localY * _cellSize, 0);
        }

        public float CellSize => _cellSize;
    }
}
