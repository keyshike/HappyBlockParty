using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using BlockParty.Infrastructure.Events;

namespace BlockParty.Core.Views.UI
{
    /// <summary>
    /// 右侧消息流 UI
    /// 显示礼物、评论、点赞等互动消息，自动上滚淡出
    /// </summary>
    public class InteractionFeedUI : MonoBehaviour
    {
        private RectTransform _container;
        private readonly LinkedList<FeedEntry> _entries = new();
        private EventDispatcher _events;

        private const int MaxEntries = 12;
        private const float EntryLifetime = 5f;
        private const float FadeStartRatio = 0.6f;
        private const float EntryHeight = 30f;
        private const float EntrySpacing = 2f;
        private const float PanelWidth = 220f;
        private const float IconSize = 24f;
        private const float RightMargin = 66f; // 为 FocusQueueUI 留出空间

        // 配色
        private static readonly Color GuardianColor = new(0.2f, 0.6f, 1f);
        private static readonly Color TroublemakerColor = new(1f, 0.3f, 0.3f);
        private static readonly Color LikeColor = new(1f, 0.75f, 0.2f);
        private static readonly Color CommentColor = new(0.7f, 0.9f, 0.7f);

        public void Initialize()
        {
            _events = EventDispatcher.Instance;
            
            // 确保自身 RectTransform 覆盖全屏
            var selfRect = GetComponent<RectTransform>();
            if (selfRect == null)
                selfRect = gameObject.AddComponent<RectTransform>();
            selfRect.anchorMin = Vector2.zero;
            selfRect.anchorMax = Vector2.one;
            selfRect.offsetMin = Vector2.zero;
            selfRect.offsetMax = Vector2.zero;
            
            CreateContainer();
            SubscribeEvents();
        }

        private void CreateContainer()
        {
            var containerObj = new GameObject("FeedList");
            containerObj.transform.SetParent(transform, false);

            _container = containerObj.AddComponent<RectTransform>();
            _container.anchorMin = new Vector2(1, 0.03f);
            _container.anchorMax = new Vector2(1, 0.43f);
            _container.pivot = new Vector2(1, 1);
            _container.anchoredPosition = new Vector2(-RightMargin, 0);
            _container.sizeDelta = new Vector2(PanelWidth, 0);
        }

        private void SubscribeEvents()
        {
            _events.Subscribe<GiftReceivedEventData>(GameEventType.GiftReceived, OnGiftReceived);
            _events.Subscribe<CommentReceivedEventData>(GameEventType.CommentReceived, OnCommentReceived);
            _events.Subscribe<LikeReceivedEventData>(GameEventType.LikeReceived, OnLikeReceived);
            _events.Subscribe<EffectActivatedEventData>(GameEventType.EffectActivated, OnEffectActivated);
        }

        private void UnsubscribeEvents()
        {
            _events.Unsubscribe<GiftReceivedEventData>(GameEventType.GiftReceived, OnGiftReceived);
            _events.Unsubscribe<CommentReceivedEventData>(GameEventType.CommentReceived, OnCommentReceived);
            _events.Unsubscribe<LikeReceivedEventData>(GameEventType.LikeReceived, OnLikeReceived);
            _events.Unsubscribe<EffectActivatedEventData>(GameEventType.EffectActivated, OnEffectActivated);
        }

        private void OnGiftReceived(GiftReceivedEventData data)
        {
            Color col = data.Faction == "Guardian" ? GuardianColor : TroublemakerColor;
            AddEntry($"{data.UserName} 送出 Lv{data.GiftLevel} {data.GiftName}", col, IconLoader.IconGift);
        }

        private void OnCommentReceived(CommentReceivedEventData data)
        {
            AddEntry($"{data.UserName}: {data.Content}", CommentColor, IconLoader.IconComment);
        }

        private void OnLikeReceived(LikeReceivedEventData data)
        {
            if (data.LikeCount >= 100)
            {
                AddEntry($"+{data.LikeCount} 赞 (累计 {data.TotalLikes})", LikeColor, IconLoader.IconLikeMsgSmall);
            }
        }

        private void OnEffectActivated(EffectActivatedEventData data)
        {
            Color col = data.Faction == "Guardian" ? GuardianColor : TroublemakerColor;
            Sprite icon = data.Faction == "Guardian" ? IconLoader.FactionGuardian : IconLoader.FactionTroublemaker;
            string prefix = data.Faction == "Guardian" ? "[守护]" : "[捣蛋]";
            AddEntry($"{prefix} {data.EffectName} 已激活!", col, icon);
        }

        private void AddEntry(string message, Color color, Sprite icon = null)
        {
            // Create entry root
            var entryObj = new GameObject("FeedEntry");
            entryObj.transform.SetParent(_container, false);

            var rect = entryObj.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(1, 1);
            rect.sizeDelta = new Vector2(0, EntryHeight);

            // Background
            var bg = entryObj.AddComponent<Image>();
            bg.color = new Color(0, 0, 0, 0.45f);

            // Icon (left side)
            Image iconImg = null;
            if (icon != null)
            {
                var iconObj = new GameObject("Icon");
                iconObj.transform.SetParent(entryObj.transform, false);
                var iconRect = iconObj.AddComponent<RectTransform>();
                iconRect.anchorMin = new Vector2(0, 0.5f);
                iconRect.anchorMax = new Vector2(0, 0.5f);
                iconRect.pivot = new Vector2(0, 0.5f);
                iconRect.anchoredPosition = new Vector2(4, 0);
                iconRect.sizeDelta = new Vector2(IconSize, IconSize);
                iconImg = iconObj.AddComponent<Image>();
                iconImg.sprite = icon;
                iconImg.preserveAspect = true;
            }

            // Text (right of icon)
            var textObj = new GameObject("Text");
            textObj.transform.SetParent(entryObj.transform, false);
            var textRect = textObj.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(icon != null ? IconSize + 8 : 6, 0);
            textRect.offsetMax = new Vector2(-4, 0);
            var text = textObj.AddComponent<Text>();
            text.font = FontLoader.Regular;
            text.fontSize = FontLoader.GetFontSize(FontUsage.Small);
            text.alignment = TextAnchor.MiddleLeft;
            text.color = color;
            text.text = message;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;

            var entry = new FeedEntry
            {
                Root = entryObj,
                Rect = rect,
                Background = bg,
                Icon = iconImg,
                Label = text,
                BaseColor = color,
                Timer = 0f
            };

            _entries.AddLast(entry);

            // Trim oldest
            while (_entries.Count > MaxEntries)
            {
                var oldest = _entries.First.Value;
                Destroy(oldest.Root);
                _entries.RemoveFirst();
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            var node = _entries.First;

            int index = 0;
            while (node != null)
            {
                var next = node.Next;
                var entry = node.Value;

                entry.Timer += dt;

                // Calculate alpha with fade-out
                float alpha = 1f;
                float fadeStart = EntryLifetime * FadeStartRatio;
                if (entry.Timer > fadeStart)
                {
                    alpha = 1f - Mathf.InverseLerp(fadeStart, EntryLifetime, entry.Timer);
                }

                if (entry.Timer >= EntryLifetime)
                {
                    Destroy(entry.Root);
                    _entries.Remove(node);
                }
                else
                {
                    // Position: stack from top downward
                    float y = -(EntryHeight + EntrySpacing) * index;
                    entry.Rect.anchoredPosition = new Vector2(0, y);

                    // Apply alpha
                    entry.Label.color = new Color(entry.BaseColor.r, entry.BaseColor.g, entry.BaseColor.b, alpha);
                    entry.Background.color = new Color(0, 0, 0, 0.45f * alpha);
                    if (entry.Icon != null)
                        entry.Icon.color = new Color(1, 1, 1, alpha);

                    index++;
                }

                node = next;
            }
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        private void OnDestroy()
        {
            foreach (var entry in _entries)
            {
                if (entry.Root != null)
                    Destroy(entry.Root);
            }
            _entries.Clear();
        }

        private class FeedEntry
        {
            public GameObject Root;
            public RectTransform Rect;
            public Image Background;
            public Image Icon;
            public Text Label;
            public Color BaseColor;
            public float Timer;
        }
    }
}
