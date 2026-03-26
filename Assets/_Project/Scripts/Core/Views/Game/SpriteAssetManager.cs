using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace BlockParty.Core.Views.Game
{
    /// <summary>
    /// 精灵资源管理器
    /// 统一管理所有游戏精灵的加载、缓存与程序化生成回退
    /// 外部美术资源放入 Resources/Sprites/ 目录，无资源时自动回退到程序化生成
    /// </summary>
    public static class SpriteAssetManager
    {
        // ── 缓存 ──
        private static readonly Dictionary<string, Sprite> _cache = new();
        private static readonly Dictionary<int, Sprite> _digitCache = new();
        private static readonly HashSet<string> _skinnedBlocks = new();
        private static readonly List<Texture2D> _proceduralTextures = new();
        private static Texture2D _particleTexture;
        private static bool _preloaded;

        // ── 资源路径约定 ──
        private const string BLOCK_PATH = "Sprites/Blocks/block_";   // + shapeId
        private const string EFFECT_PATH = "Sprites/Effects/";
        private const string DIGIT_PATH = "Sprites/Digits/digit_";   // + digit
        private const string UI_PATH = "Sprites/UI/";

        // 所有方块形状 ID
        private static readonly string[] AllShapeIds = { "I", "O", "T", "S", "Z", "J", "L", "Garbage" };

        // ===================================================================
        //  方块单元格精灵（按形状类型区分）
        // ===================================================================

        /// <summary>
        /// 获取指定形状的方块单元格精灵
        /// 有外部资源时返回预着色精灵（renderer.color 应设为 White）
        /// 无外部资源时返回白色模板精灵（renderer.color 应设为方块颜色）
        /// </summary>
        public static Sprite GetBlockCellSprite(string shapeId)
        {
            string key = "block_cell_" + shapeId;
            if (_cache.TryGetValue(key, out var cached)) return cached;

            // 尝试从 Resources 加载外部美术资源
            var sprite = LoadSpriteFromResources(BLOCK_PATH + shapeId);
            if (sprite != null)
            {
                _skinnedBlocks.Add(shapeId);
                _cache[key] = sprite;
                return sprite;
            }

            // 回退：程序化生成白色模板
            sprite = GenerateBlockCellSprite();
            _cache[key] = sprite;
            return sprite;
        }

        /// <summary>
        /// 指定形状是否已加载外部皮肤（预着色精灵）
        /// true  -> renderer.color 应设为 White
        /// false -> renderer.color 应设为方块对应颜色
        /// </summary>
        public static bool IsBlockSkinned(string shapeId)
        {
            // 确保该 shapeId 的精灵已被加载
            if (!_cache.ContainsKey("block_cell_" + shapeId))
                GetBlockCellSprite(shapeId);
            return _skinnedBlocks.Contains(shapeId);
        }

        // ===================================================================
        //  发光精灵
        // ===================================================================

        /// <summary>
        /// 方块/网格通用发光精灵（box 形状，SmoothStep 0.4->1.0）
        /// </summary>
        public static Sprite GetBlockGlowSprite()
        {
            return GetOrCreate("block_glow", () =>
                LoadSpriteFromResources(EFFECT_PATH + "glow_block") ?? GenerateBoxGlowSprite(0.4f));
        }

        /// <summary>
        /// 炸弹发光精灵（更柔和的衰减，SmoothStep 0.3->1.0）
        /// </summary>
        public static Sprite GetBombGlowSprite()
        {
            return GetOrCreate("bomb_glow", () =>
                LoadSpriteFromResources(EFFECT_PATH + "glow_bomb") ?? GenerateBoxGlowSprite(0.3f));
        }

        // ===================================================================
        //  特殊精灵
        // ===================================================================

        /// <summary>
        /// 幽灵方块精灵（虚线边框预落点指示）
        /// </summary>
        public static Sprite GetGhostSprite()
        {
            return GetOrCreate("ghost", () =>
                LoadSpriteFromResources(EFFECT_PATH + "ghost") ?? GenerateGhostSprite());
        }

        /// <summary>
        /// 炸弹图标精灵
        /// </summary>
        public static Sprite GetBombSprite()
        {
            return GetOrCreate("bomb_icon", () =>
                LoadSpriteFromResources(EFFECT_PATH + "bomb") ?? GenerateBombSprite());
        }

        /// <summary>
        /// 纯白色小方块精灵（用于网格背景等）
        /// </summary>
        public static Sprite GetSimpleSprite()
        {
            return GetOrCreate("simple_quad", () =>
                LoadSpriteFromResources(UI_PATH + "simple_quad") ?? GenerateSimpleSprite());
        }

        // ===================================================================
        //  数字精灵
        // ===================================================================

        /// <summary>
        /// 获取数字精灵（0-9），用于耐久度显示
        /// </summary>
        public static Sprite GetDigitSprite(int digit)
        {
            if (digit < 0 || digit > 9) digit = 0;
            if (_digitCache.TryGetValue(digit, out var cached)) return cached;

            // 尝试外部资源
            var sprite = LoadSpriteFromResources(DIGIT_PATH + digit);
            if (sprite == null)
            {
                // 回退到程序化 5x7 像素字体
                sprite = DigitSpriteUtil.CreateDigitSprite(digit);
            }
            _digitCache[digit] = sprite;
            return sprite;
        }

        // ===================================================================
        //  粒子纹理
        // ===================================================================

        /// <summary>
        /// 获取粒子纹理（圆形渐变），用于 ParticleSystem 材质
        /// </summary>
        public static Texture2D GetParticleTexture()
        {
            if (_particleTexture != null) return _particleTexture;

            // 尝试外部资源
            var tex = LoadTexture(EFFECT_PATH + "particle");
            if (tex != null)
            {
                _particleTexture = tex;
                return _particleTexture;
            }

            // 回退：程序化生成
            _particleTexture = GenerateParticleTexture();
            _proceduralTextures.Add(_particleTexture);
            return _particleTexture;
        }

        // ===================================================================
        //  生命周期
        // ===================================================================

        /// <summary>
        /// 预加载所有精灵（游戏启动时调用一次）
        /// </summary>
        public static void PreloadAll()
        {
            if (_preloaded) return;

            // 方块精灵（8种形状）
            foreach (var shapeId in AllShapeIds)
                GetBlockCellSprite(shapeId);

            // 效果精灵
            _ = GetBlockGlowSprite();
            _ = GetBombGlowSprite();
            _ = GetGhostSprite();
            _ = GetBombSprite();
            _ = GetSimpleSprite();

            // 数字精灵（0-9）
            for (int d = 0; d <= 9; d++)
                GetDigitSprite(d);

            // 粒子纹理
            _ = GetParticleTexture();

            _preloaded = true;

            int skinCount = _skinnedBlocks.Count;
            Debug.Log($"[SpriteAssetManager] 预加载完成 — 缓存 {_cache.Count} 精灵, " +
                      $"{skinCount}/{AllShapeIds.Length} 方块使用外部皮肤");
        }

        /// <summary>
        /// 清除所有缓存（场景卸载时调用）
        /// </summary>
        public static void ClearCache()
        {
            // 销毁所有通过 Sprite.Create 创建的精灵
            foreach (var sprite in _cache.Values)
            {
                if (sprite != null)
                    Object.Destroy(sprite);
            }
            _cache.Clear();

            foreach (var sprite in _digitCache.Values)
            {
                if (sprite != null)
                    Object.Destroy(sprite);
            }
            _digitCache.Clear();

            // 销毁程序化生成的纹理（Resources.Load 的由 Unity 管理）
            foreach (var tex in _proceduralTextures)
            {
                if (tex != null)
                    Object.Destroy(tex);
            }
            _proceduralTextures.Clear();

            _particleTexture = null;
            _skinnedBlocks.Clear();
            _preloaded = false;
        }

        // ===================================================================
        //  内部辅助：资源加载
        // ===================================================================

        private static Sprite GetOrCreate(string key, System.Func<Sprite> factory)
        {
            if (_cache.TryGetValue(key, out var cached)) return cached;
            var sprite = factory();
            _cache[key] = sprite;
            return sprite;
        }

        /// <summary>
        /// 从 Resources 加载纹理并创建 Sprite；加载失败返回 null
        /// </summary>
        private static Sprite LoadSpriteFromResources(string path)
        {
            var texture = LoadTexture(path);
            if (texture == null) return null;

            // PPU 使用纹理最大边长，保持 1 sprite = 1 world-unit 的映射
            float ppu = Mathf.Max(texture.width, texture.height);
            var sprite = Sprite.Create(
                texture,
                new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                ppu
            );
            sprite.name = path;
            return sprite;
        }

        /// <summary>
        /// 尝试从 Resources 加载纹理
        /// </summary>
        private static Texture2D LoadTexture(string path)
        {
            var texture = Resources.Load<Texture2D>(path);

#if UNITY_EDITOR
            if (texture == null)
            {
                string editorPath = $"Assets/_Project/Art/{path}.png";
                texture = AssetDatabase.LoadAssetAtPath<Texture2D>(editorPath);
            }
#endif

            return texture;
        }

        // ===================================================================
        //  内部辅助：程序化精灵生成（回退用）
        // ===================================================================

        /// <summary>
        /// 方块单元格精灵（64x64 白色模板，带边框和底部→顶部渐变）
        /// 原始来源：BlockView.CreateCellSprite
        /// </summary>
        private static Sprite GenerateBlockCellSprite()
        {
            int size = 64;
            var texture = new Texture2D(size, size) { filterMode = FilterMode.Bilinear };
            var colors = new Color[size * size];

            int border = 3;
            int innerBorder = 6;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Color c;
                    if (x < border || x >= size - border || y < border || y >= size - border)
                    {
                        c = new Color(1f, 1f, 1f, 0.8f);
                    }
                    else if (x < innerBorder || x >= size - innerBorder ||
                             y < innerBorder || y >= size - innerBorder)
                    {
                        c = new Color(1f, 1f, 1f, 0.4f);
                    }
                    else
                    {
                        float fy = (float)(y - innerBorder) / (size - 2 * innerBorder);
                        float brightness = 0.7f + 0.3f * fy;
                        c = new Color(brightness, brightness, brightness, 1f);
                    }
                    colors[y * size + x] = c;
                }
            }

            texture.SetPixels(colors);
            texture.Apply();
            _proceduralTextures.Add(texture);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        /// <summary>
        /// 方形发光精灵（64x64，box 形状 SmoothStep 衰减）
        /// 原始来源：BlockView.CreateGlowSprite / GridBombView.CreateGlowSprite
        /// </summary>
        private static Sprite GenerateBoxGlowSprite(float smoothStepStart)
        {
            int size = 64;
            var texture = new Texture2D(size, size) { filterMode = FilterMode.Bilinear };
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
                    float alpha = 1f - Mathf.SmoothStep(smoothStepStart, 1f, dist);
                    colors[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            texture.SetPixels(colors);
            texture.Apply();
            _proceduralTextures.Add(texture);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        /// <summary>
        /// 幽灵方块精灵（32x32 虚线边框）
        /// 原始来源：GhostView.CreateGhostSprite
        /// </summary>
        private static Sprite GenerateGhostSprite()
        {
            int size = 32;
            var texture = new Texture2D(size, size);
            var colors = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isBorder = x < 2 || x >= 30 || y < 2 || y >= 30;
                    bool isDash = ((x + y) / 4) % 2 == 0;
                    colors[y * size + x] = (isBorder && isDash) ? Color.white : Color.clear;
                }
            }

            texture.SetPixels(colors);
            texture.Apply();
            _proceduralTextures.Add(texture);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        /// <summary>
        /// 炸弹图标精灵（64x64 圆形+十字+引线）
        /// 原始来源：GridBombView.CreateBombSprite
        /// </summary>
        private static Sprite GenerateBombSprite()
        {
            int size = 64;
            var texture = new Texture2D(size, size) { filterMode = FilterMode.Bilinear };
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
            _proceduralTextures.Add(texture);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        /// <summary>
        /// 纯白色小方块精灵（4x4）
        /// 原始来源：GridView.CreateSimpleSprite
        /// </summary>
        private static Sprite GenerateSimpleSprite()
        {
            var texture = new Texture2D(4, 4);
            var colors = new Color[16];
            for (int i = 0; i < 16; i++)
                colors[i] = Color.white;
            texture.SetPixels(colors);
            texture.Apply();
            _proceduralTextures.Add(texture);
            return Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
        }

        /// <summary>
        /// 圆形粒子纹理（32x32，二次 alpha 衰减）
        /// 原始来源：ParticleEffectManager.CreateParticleMaterial
        /// </summary>
        private static Texture2D GenerateParticleTexture()
        {
            int size = 32;
            var texture = new Texture2D(size, size);
            var colors = new Color[size * size];
            float center = size / 2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) / center;
                    float alpha = Mathf.Clamp01(1f - dist);
                    alpha *= alpha; // 更柔和的边缘
                    colors[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            texture.SetPixels(colors);
            texture.Apply();
            return texture;
        }
    }
}
