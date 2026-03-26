using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace BlockParty.Core.Views.UI
{
    /// <summary>
    /// 字体加载器
    /// 提供统一的字体加载入口，支持 Editor 和 Runtime
    /// </summary>
    public static class FontLoader
    {
        private static Font _regularFont;
        private static Font _boldFont;
        private static Font _titleFont;
        private static bool _loaded;

        /// <summary>思源黑体 Regular - 正文、小号文字</summary>
        public static Font Regular => GetFont(ref _regularFont, "NotoSansSC-Regular");

        /// <summary>思源黑体 Bold - 强调、标签</summary>
        public static Font Bold => GetFont(ref _boldFont, "NotoSansSC-Bold");

        /// <summary>得意黑 - 标题、大号文字</summary>
        public static Font Title => GetFont(ref _titleFont, "SmileySans-Oblique");

        private static Font GetFont(ref Font cached, string fontName)
        {
            if (cached != null) return cached;

            // 1. 尝试从 Resources 加载
            cached = Resources.Load<Font>($"Fonts/{fontName}");
            if (cached != null) return cached;

#if UNITY_EDITOR
            // 2. Editor 模式下直接从 Assets 路径加载
            string[] guids = AssetDatabase.FindAssets($"{fontName} t:Font");
            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                cached = AssetDatabase.LoadAssetAtPath<Font>(path);
                if (cached != null) return cached;
            }
#endif

            // 3. 回退到系统字体
            cached = GetFallbackFont();
            return cached;
        }

        private static Font GetFallbackFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (font == null) font = Font.CreateDynamicFontFromOSFont("Microsoft YaHei", 16);
            if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 16);
            return font;
        }

        /// <summary>
        /// 根据用途获取合适的字体
        /// </summary>
        public static Font GetFont(FontUsage usage)
        {
            return usage switch
            {
                FontUsage.Title => Title,
                FontUsage.Heading => Bold,
                FontUsage.Body => Regular,
                FontUsage.Small => Regular,
                _ => Regular
            };
        }

        /// <summary>
        /// 根据用途获取推荐字号
        /// </summary>
        public static int GetFontSize(FontUsage usage)
        {
            return usage switch
            {
                FontUsage.Title => 28,
                FontUsage.Heading => 20,
                FontUsage.Body => 16,
                FontUsage.Small => 13,
                _ => 14
            };
        }
    }

    public enum FontUsage
    {
        Title,    // 标题 - 得意黑 28px
        Heading,  // 小标题 - 思源Bold 20px
        Body,     // 正文 - 思源Regular 16px
        Small     // 小字 - 思源Regular 13px
    }
}
