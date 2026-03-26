using System.Collections.Generic;
using UnityEngine;
using BlockParty.Core.Systems.Interaction;

namespace BlockParty.Core.Views.Game
{
    /// <summary>
    /// 网格炸弹视觉组件
    /// 在棋盘上渲染炸弹指示器，使用红色闪烁+光圈呼吸+微震效果
    /// 挂载在 GridView 的子节点上，坐标系与 GridView 一致
    /// </summary>
    public class GridBombView : MonoBehaviour
    {
        [Header("Bomb Visual")]
        [SerializeField] private Color _bombFlashColor = new Color(1f, 0.1f, 0.05f, 1f);
        [SerializeField] private float _bombBlinkSpeedMin = 4f;
        [SerializeField] private float _bombBlinkSpeedMax = 14f;
        [SerializeField] private float _bombShakeIntensity = 0.06f;
        [SerializeField] private float _bombGlowScaleBoost = 0.6f;

        private AISkillManager _skillManager;
        private float _cellSize = 1f;
        private int _viewOffsetY;

        // 每个炸弹的渲染器：主体 + 光圈
        private readonly List<SpriteRenderer> _bombRenderers = new();
        private readonly List<SpriteRenderer> _bombGlowRenderers = new();
        private readonly List<Transform> _bombContainers = new();

        // 精灵
        private Sprite _bombSprite;
        private Sprite _glowSprite;

        private bool _initialized;

        public void Initialize(AISkillManager skillManager, float cellSize)
        {
            _skillManager = skillManager;
            _cellSize = cellSize;

            _bombSprite = CreateBombSprite();
            _glowSprite = CreateGlowSprite();

            _skillManager.OnGridBombsChanged += RefreshBombs;

            _initialized = true;
        }

        public void SetViewOffset(int offsetY)
        {
            _viewOffsetY = offsetY;
            UpdatePositions();
        }

        private void RefreshBombs()
        {
            var bombs = _skillManager.GridBombs;

            // 确保渲染器数量匹配
            while (_bombContainers.Count < bombs.Count)
            {
                CreateBombRenderer();
            }

            // 启用匹配的渲染器，禁用多余的
            for (int i = 0; i < _bombContainers.Count; i++)
            {
                bool active = i < bombs.Count;
                _bombContainers[i].gameObject.SetActive(active);
            }

            UpdatePositions();
        }

        private void CreateBombRenderer()
        {
            int idx = _bombContainers.Count;

            var container = new GameObject($"GridBomb_{idx}");
            container.transform.SetParent(transform);

            // 光圈层（下方）
            var glowObj = new GameObject("Glow");
            glowObj.transform.SetParent(container.transform);
            glowObj.transform.localPosition = Vector3.zero;
            glowObj.transform.localScale = Vector3.one * _cellSize * 1.5f;

            var glowRenderer = glowObj.AddComponent<SpriteRenderer>();
            glowRenderer.sprite = _glowSprite;
            glowRenderer.sortingOrder = 4;
            _bombGlowRenderers.Add(glowRenderer);

            // 主体层（炸弹图标）
            var bombObj = new GameObject("Icon");
            bombObj.transform.SetParent(container.transform);
            bombObj.transform.localPosition = Vector3.zero;
            bombObj.transform.localScale = Vector3.one * _cellSize * 0.7f;

            var bombRenderer = bombObj.AddComponent<SpriteRenderer>();
            bombRenderer.sprite = _bombSprite;
            bombRenderer.sortingOrder = 5;
            _bombRenderers.Add(bombRenderer);

            _bombContainers.Add(container.transform);
        }

        private void UpdatePositions()
        {
            if (_skillManager == null) return;
            var bombs = _skillManager.GridBombs;

            for (int i = 0; i < bombs.Count && i < _bombContainers.Count; i++)
            {
                var pos = bombs[i].Position;
                _bombContainers[i].localPosition = new Vector3(
                    pos.x * _cellSize,
                    (pos.y - _viewOffsetY) * _cellSize,
                    0
                );
            }
        }

        private void Update()
        {
            if (!_initialized || _skillManager == null) return;

            var bombs = _skillManager.GridBombs;

            for (int i = 0; i < bombs.Count && i < _bombContainers.Count; i++)
            {
                var bomb = bombs[i];
                float heightRatio = Mathf.Clamp01(bomb.Position.y / 40f);
                float blinkSpeed = Mathf.Lerp(_bombBlinkSpeedMax, _bombBlinkSpeedMin, heightRatio);

                // 正弦脉冲 0~1
                // 为每个炸弹加入位置偏移量使它们不同步闪烁
                float phaseOffset = (bomb.Position.x * 3.7f + bomb.Position.y * 7.3f);
                float pulse = (Mathf.Sin(Time.time * blinkSpeed + phaseOffset) + 1f) * 0.5f;

                // 主体颜色：白↔亮红
                Color iconColor = Color.Lerp(Color.white, _bombFlashColor, pulse * 0.8f);
                _bombRenderers[i].color = iconColor;

                // 光圈颜色+缩放
                Color glowColor = new Color(_bombFlashColor.r, _bombFlashColor.g, _bombFlashColor.b, 0.3f + pulse * 0.5f);
                _bombGlowRenderers[i].color = glowColor;
                float glowScale = _cellSize * (1.5f + _bombGlowScaleBoost * pulse);
                _bombGlowRenderers[i].transform.localScale = Vector3.one * glowScale;

                // 微震
                float shakeX = (Mathf.PerlinNoise(Time.time * 25f + phaseOffset, 0f) - 0.5f) * 2f * _bombShakeIntensity;
                float shakeY = (Mathf.PerlinNoise(0f, Time.time * 25f + phaseOffset) - 0.5f) * 2f * _bombShakeIntensity;

                var basePos = new Vector3(
                    bomb.Position.x * _cellSize,
                    (bomb.Position.y - _viewOffsetY) * _cellSize,
                    0
                );
                _bombContainers[i].localPosition = basePos + new Vector3(shakeX, shakeY, 0);
            }
        }

        /// <summary>
        /// 创建炸弹图标精灵（简单的圆形+十字 标识）
        /// </summary>
        private Sprite CreateBombSprite()
        {
            int size = 64;
            var texture = new Texture2D(size, size);
            texture.filterMode = FilterMode.Bilinear;
            var colors = new Color[size * size];

            float center = size / 2f;
            float radius = size * 0.4f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    if (dist <= radius)
                    {
                        // 圆形主体
                        float edge = 1f - Mathf.SmoothStep(radius - 3f, radius, dist);
                        colors[y * size + x] = new Color(1f, 1f, 1f, edge);
                    }
                    else
                    {
                        colors[y * size + x] = Color.clear;
                    }

                    // 十字标记
                    bool crossH = Mathf.Abs(dy) < 2f && dist < radius * 0.6f;
                    bool crossV = Mathf.Abs(dx) < 2f && dist < radius * 0.6f;
                    if (crossH || crossV)
                    {
                        colors[y * size + x] = new Color(1f, 0.3f, 0.1f, 1f);
                    }
                }
            }

            // 引线（顶部）
            for (int y = (int)(center + radius); y < size - 2; y++)
            {
                int lx = size / 2;
                if (lx >= 0 && lx < size && y >= 0 && y < size)
                    colors[y * size + lx] = new Color(1f, 0.8f, 0.2f, 1f);
            }

            texture.SetPixels(colors);
            texture.Apply();

            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        /// <summary>
        /// 创建发光精灵（模糊方形边缘）
        /// </summary>
        private Sprite CreateGlowSprite()
        {
            int size = 64;
            var texture = new Texture2D(size, size);
            texture.filterMode = FilterMode.Bilinear;
            var colors = new Color[size * size];

            float c = size / 2f;
            float maxDist = size / 2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distX = Mathf.Abs(x - c) / maxDist;
                    float distY = Mathf.Abs(y - c) / maxDist;
                    float dist = Mathf.Max(distX, distY);
                    float alpha = 1f - Mathf.SmoothStep(0.3f, 1f, dist);
                    colors[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            texture.SetPixels(colors);
            texture.Apply();

            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private void OnDestroy()
        {
            if (_skillManager != null)
            {
                _skillManager.OnGridBombsChanged -= RefreshBombs;
            }

            foreach (var container in _bombContainers)
            {
                if (container != null)
                    Destroy(container.gameObject);
            }
            _bombContainers.Clear();
            _bombRenderers.Clear();
            _bombGlowRenderers.Clear();
        }
    }
}
