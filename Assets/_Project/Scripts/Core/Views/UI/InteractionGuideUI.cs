using UnityEngine;
using UnityEngine.UI;
using BlockParty.Configuration;

namespace BlockParty.Core.Views.UI
{
    /// <summary>
    /// 互动指令说明面板
    /// 在左侧显示直播观众可用的互动方式及效果说明
    /// </summary>
    public class InteractionGuideUI : MonoBehaviour
    {
        private RectTransform _container;

        private static readonly Color TitleColor = new Color(0f, 0.83f, 1f, 1f);
        private static readonly Color GiftColor = new Color(1f, 0.85f, 0.3f);
        private static readonly Color CommentColor = new Color(0.5f, 1f, 0.5f);
        private static readonly Color LikeColor = new Color(1f, 0.5f, 0.6f);
        private static readonly Color TextColor = new Color(0.75f, 0.8f, 0.85f, 1f);
        private static readonly Color DimColor = new Color(0.5f, 0.55f, 0.6f, 1f);

        private GameConfig _config;

        public void Initialize(GameConfig config = null)
        {
            _config = config ?? GameConfig.GetDefault();
            CreateUI();
        }

        private void CreateUI()
        {
            // Self rect
            var selfRect = GetComponent<RectTransform>();
            if (selfRect == null)
                selfRect = gameObject.AddComponent<RectTransform>();

            selfRect.anchorMin = new Vector2(0, 0.10f);
            selfRect.anchorMax = new Vector2(0, 0.43f);
            selfRect.pivot = new Vector2(0, 1);
            selfRect.anchoredPosition = new Vector2(10, 0);
            selfRect.sizeDelta = new Vector2(240, 0);

            var gift = _config.Gift;
            var comment = _config.Comment;
            var like = _config.Like;

            float y = 0;

            // === 标题 ===
            y = AddTitle("--- 互动玩法 ---", y, TitleColor);
            y -= 6;

            // === 礼物 ===
            y = AddTitle("送礼物", y, GiftColor);
            y -= 4;

            foreach (var level in gift.Levels)
            {
                if (level.EffectType == GiftEffectType.DurableBlocks)
                {
                    y = AddLine($"Lv{level.Level}  生成{level.BlockCount}个方块 ({level.BlockDurability}消)", y, TextColor);
                }
                else
                {
                    y = AddLine($"Lv{level.Level}  垃圾行 {level.GarbageRowsPerSecond}/s ({level.GarbageDuration}s, {level.GarbageDurability}消)", y, TextColor);
                }
            }
            y -= 8;

            // === 评论 ===
            y = AddTitle("发评论", y, CommentColor);
            y = AddLine($"发方块形状名(I/L/J/S/Z/T/O)生成方块", y, TextColor);
            y = AddLine($"冷却 {comment.PerUserCooldown}s  全局 {comment.GlobalMaxTriggersPerSecond}/s", y, DimColor);
            y -= 8;

            // === 点赞 ===
            y = AddTitle("点赞", y, LikeColor);
            y = AddLine($"每{like.CheckInterval}s检查 赞/人>{like.ViewerRatioThreshold}触发", y, TextColor);
            y = AddLine($"概率: 普通方块{like.NormalBlockChance:P0} 耐久方块{like.DurableBlockChance:P0}", y, DimColor);
        }

        private float AddTitle(string text, float y, Color color)
        {
            var obj = new GameObject("Title");
            obj.transform.SetParent(transform, false);

            var rect = obj.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(0, y);
            rect.sizeDelta = new Vector2(0, 24);

            var t = obj.AddComponent<Text>();
            t.font = FontLoader.Bold;
            t.fontSize = 16;
            t.color = color;
            t.alignment = TextAnchor.MiddleLeft;
            t.text = text;

            return y - 24;
        }

        private float AddLine(string text, float y, Color color)
        {
            var obj = new GameObject("Line");
            obj.transform.SetParent(transform, false);

            var rect = obj.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(6, y);
            rect.sizeDelta = new Vector2(-6, 20);

            var t = obj.AddComponent<Text>();
            t.font = FontLoader.Regular;
            t.fontSize = 13;
            t.color = color;
            t.alignment = TextAnchor.MiddleLeft;
            t.text = text;

            return y - 20;
        }
    }
}
