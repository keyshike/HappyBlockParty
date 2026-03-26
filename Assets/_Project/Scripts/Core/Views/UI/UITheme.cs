using UnityEngine;

namespace BlockParty.Core.Views.UI
{
    /// <summary>
    /// UI 主题管理器
    /// 统一管理字体、配色、尺寸等视觉规范
    /// </summary>
    [CreateAssetMenu(fileName = "UITheme", menuName = "BlockParty/UI Theme")]
    public class UITheme : ScriptableObject
    {
        [Header("字体")]
        public Font RegularFont;
        public Font BoldFont;
        public Font TitleFont;

        [Header("阵营配色 - 霓虹赛博风")]
        public Color GuardianPrimary = new(0f, 0.83f, 1f, 1f);      // #00D4FF 青蓝
        public Color GuardianSecondary = new(0f, 0.4f, 1f, 1f);     // #0066FF 宝蓝
        public Color TroublemakerPrimary = new(1f, 0f, 0.4f, 1f);   // #FF0066 玫红
        public Color TroublemakerSecondary = new(1f, 0.2f, 0.4f, 1f); // #FF3366 珊瑚红

        [Header("UI 配色 - 霓虹赛博风")]
        public Color TextPrimary = Color.white;
        public Color TextSecondary = new(0.8f, 0.85f, 0.9f, 1f);
        public Color TextMuted = new(0.5f, 0.55f, 0.65f, 1f);
        public Color PanelBackground = new(0.04f, 0.04f, 0.1f, 0.92f);  // #0A0A1A 深紫黑
        public Color PanelBorder = new(0.2f, 0.25f, 0.35f, 0.8f);
        public Color HighlightColor = new(1f, 0.93f, 0f, 1f);          // #FFEE00 荧光黄
        public Color AccentGreen = new(0f, 1f, 0.53f, 1f);             // #00FF88 荧光绿

        [Header("方块配色 - 霓虹发光风格")]
        public Color BlockI = new(0f, 0.9f, 1f, 1f);      // 霓虹青
        public Color BlockO = new(1f, 0.93f, 0f, 1f);     // 霓虹黄
        public Color BlockT = new(0.7f, 0f, 1f, 1f);      // 霓虹紫
        public Color BlockS = new(0f, 1f, 0.5f, 1f);      // 霓虹绿
        public Color BlockZ = new(1f, 0f, 0.4f, 1f);      // 霓虹红
        public Color BlockJ = new(0f, 0.4f, 1f, 1f);      // 霓虹蓝
        public Color BlockL = new(1f, 0.5f, 0f, 1f);      // 霓虹橙
        public Color GarbageBlock = new(0.3f, 0.32f, 0.4f, 1f);  // 深灰

        [Header("字号规范")]
        public int FontSizeTitle = 28;
        public int FontSizeHeading = 20;
        public int FontSizeBody = 16;
        public int FontSizeSmall = 13;
        public int FontSizeTiny = 11;

        // === 单例访问 ===
        private static UITheme _instance;
        private static bool _searched;

        public static UITheme Instance
        {
            get
            {
                if (_instance == null && !_searched)
                {
                    _searched = true;
                    _instance = Resources.Load<UITheme>("UITheme");
                    if (_instance == null)
                    {
                        Debug.LogWarning("[UITheme] 未找到 UITheme 资源，使用运行时默认配置");
                        _instance = CreateInstance<UITheme>();
                        _instance.LoadFontsFromPath();
                    }
                }
                return _instance;
            }
        }

        /// <summary>
        /// 从项目路径加载字体（运行时回退方案）
        /// </summary>
        public void LoadFontsFromPath()
        {
            if (RegularFont == null)
                RegularFont = Resources.Load<Font>("Fonts/NotoSansSC-Regular");
            if (BoldFont == null)
                BoldFont = Resources.Load<Font>("Fonts/NotoSansSC-Bold");
            if (TitleFont == null)
                TitleFont = Resources.Load<Font>("Fonts/SmileySans-Oblique");

            // 如果 Resources 加载失败，使用系统字体回退
            if (RegularFont == null)
                RegularFont = GetFallbackFont();
            if (BoldFont == null)
                BoldFont = RegularFont;
            if (TitleFont == null)
                TitleFont = BoldFont;
        }

        private static Font GetFallbackFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (font == null) font = Font.CreateDynamicFontFromOSFont("Microsoft YaHei", 16);
            return font;
        }

        // === 便捷方法 ===

        /// <summary>获取阵营主色</summary>
        public Color GetFactionColor(string faction, bool secondary = false)
        {
            if (faction == "Guardian")
                return secondary ? GuardianSecondary : GuardianPrimary;
            else
                return secondary ? TroublemakerSecondary : TroublemakerPrimary;
        }

        /// <summary>获取方块颜色</summary>
        public Color GetBlockColor(string blockType)
        {
            return blockType switch
            {
                "I" => BlockI,
                "O" => BlockO,
                "T" => BlockT,
                "S" => BlockS,
                "Z" => BlockZ,
                "J" => BlockJ,
                "L" => BlockL,
                "Garbage" => GarbageBlock,
                _ => Color.white
            };
        }
    }
}
