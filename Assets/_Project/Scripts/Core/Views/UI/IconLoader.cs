using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace BlockParty.Core.Views.UI
{
    /// <summary>
    /// 图标加载器
    /// 统一管理游戏图标的加载和缓存
    /// </summary>
    public static class IconLoader
    {
        private static readonly Dictionary<string, Sprite> _cache = new();
        private const string ICON_PATH = "Icons/";

        // === 效果图标 ===
        public static Sprite EffectSpawnSlow => Load("effect_spawn_slow");
        public static Sprite EffectSpawnFast => Load("effect_spawn_fast");
        public static Sprite EffectDropSlow => Load("effect_drop_slow");
        public static Sprite EffectDropFast => Load("effect_drop_fast");
        public static Sprite EffectBomb => Load("effect_bomb");
        public static Sprite EffectGarbage => Load("effect_garbage");
        public static Sprite EffectCompoundSlow => Load("effect_compound_slow");
        public static Sprite EffectCompoundFast => Load("effect_compound_fast");
        public static Sprite EffectColumn => Load("effect_column");
        public static Sprite EffectFog => Load("effect_fog");
        public static Sprite EffectGun => Load("effect_gun");
        public static Sprite EffectFreeze => Load("effect_freeze");
        public static Sprite EffectLike => Load("effect_like");

        // === 阵营图标 ===
        public static Sprite FactionGuardian => Load("faction_guardian");
        public static Sprite FactionTroublemaker => Load("faction_troublemaker");

        // === HUD 图标 ===
        public static Sprite IconScore => Load("icon_score");
        public static Sprite IconCombo => Load("icon_combo");
        public static Sprite IconRows => Load("icon_rows");
        public static Sprite IconHeight => Load("icon_height");

        // === 消息流图标 ===
        public static Sprite IconGift => Load("icon_gift");
        public static Sprite IconComment => Load("icon_comment");
        public static Sprite IconLikeMsgSmall => Load("icon_like");

        /// <summary>
        /// 根据效果 ID 和派系获取对应图标
        /// </summary>
        public static Sprite GetEffectIcon(string effectId, string faction = null)
        {
            bool isGuardian = faction == "Guardian";
            
            return effectId switch
            {
                "spawn_interval" => isGuardian ? EffectSpawnSlow : EffectSpawnFast,
                "drop_speed" => isGuardian ? EffectDropSlow : EffectDropFast,
                "bomb_clear" => EffectBomb,
                "garbage_spawn" => EffectGarbage,
                "compound" => isGuardian ? EffectCompoundSlow : EffectCompoundFast,
                "column_clear" => EffectColumn,
                "fog_overlay" => EffectFog,
                "gun_clear" => EffectGun,
                "freeze_clear" => EffectFreeze,
                "like_effect" => EffectLike,
                _ => GetDefaultEffectIcon(effectId, faction)
            };
        }

        /// <summary>
        /// 根据效果名称和派系获取图标（备用方案）
        /// </summary>
        private static Sprite GetDefaultEffectIcon(string effectId, string faction)
        {
            if (string.IsNullOrEmpty(effectId)) return null;

            // 根据派系返回默认图标
            if (faction == "Guardian")
                return FactionGuardian;
            if (faction == "Troublemaker")
                return FactionTroublemaker;

            return EffectLike;
        }

        /// <summary>
        /// 获取阵营图标
        /// </summary>
        public static Sprite GetFactionIcon(string faction)
        {
            return faction == "Guardian" ? FactionGuardian : FactionTroublemaker;
        }

        /// <summary>
        /// 加载图标并缓存
        /// </summary>
        private static Sprite Load(string iconName)
        {
            if (_cache.TryGetValue(iconName, out var cached))
            {
                return cached;
            }

            // 从 Resources 加载
            string path = ICON_PATH + iconName;
            var texture = Resources.Load<Texture2D>(path);

            if (texture == null)
            {
#if UNITY_EDITOR
                // Editor 模式下尝试从 Art/Icons 加载
                string editorPath = $"Assets/_Project/Art/Icons/{iconName}.png";
                texture = AssetDatabase.LoadAssetAtPath<Texture2D>(editorPath);
#endif
            }

            if (texture == null)
            {
                Debug.LogWarning($"[IconLoader] 图标未找到: {iconName}");
                return null;
            }

            // 创建 Sprite
            var sprite = Sprite.Create(
                texture,
                new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                100f
            );
            sprite.name = iconName;

            _cache[iconName] = sprite;
            return sprite;
        }

        /// <summary>
        /// 预加载所有图标
        /// </summary>
        public static void PreloadAll()
        {
            // 效果图标
            _ = EffectSpawnSlow;
            _ = EffectSpawnFast;
            _ = EffectDropSlow;
            _ = EffectDropFast;
            _ = EffectBomb;
            _ = EffectGarbage;
            _ = EffectCompoundSlow;
            _ = EffectCompoundFast;
            _ = EffectColumn;
            _ = EffectFog;
            _ = EffectGun;
            _ = EffectFreeze;
            _ = EffectLike;

            // 阵营图标
            _ = FactionGuardian;
            _ = FactionTroublemaker;

            // HUD 图标
            _ = IconScore;
            _ = IconCombo;
            _ = IconRows;
            _ = IconHeight;

            // 消息流图标
            _ = IconGift;
            _ = IconComment;
            _ = IconLikeMsgSmall;

            Debug.Log("[IconLoader] 所有图标预加载完成");
        }

        /// <summary>
        /// 清除缓存
        /// </summary>
        public static void ClearCache()
        {
            foreach (var sprite in _cache.Values)
            {
                if (sprite != null)
                    Object.Destroy(sprite);
            }
            _cache.Clear();
        }
    }
}
