using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using BlockParty.Infrastructure.Events;

namespace BlockParty.Core.Views.UI
{
    /// <summary>
    /// 送礼横幅 UI
    /// 在阵营条下方居中弹出礼物横幅，高等级礼物更醒目
    /// 支持队列排队、滑入/淡出动画
    /// </summary>
    public class GiftBannerUI : MonoBehaviour
    {
        private RectTransform _container;
        private EventDispatcher _events;

        private readonly Queue<BannerRequest> _pendingQueue = new();
        private BannerSlot _currentBanner;
        private float _cooldownTimer;

        private const float BannerDurationBase = 3f;
        private const float BannerDurationHigh = 4.5f;
        private const float FadeInTime = 0.25f;
        private const float FadeOutTime = 0.5f;
        private const float CooldownBetween = 0.3f;
        private const float BannerHeight = 42f;
        private const float BannerHeightHigh = 56f;

        private static readonly Color GuardianColor = new(0.15f, 0.4f, 0.85f, 0.92f);
        private static readonly Color TroublemakerColor = new(0.85f, 0.18f, 0.18f, 0.92f);
        private static readonly Color GuardianBgColor = new(0.08f, 0.15f, 0.35f, 0.88f);
        private static readonly Color TroublemakerBgColor = new(0.35f, 0.08f, 0.08f, 0.88f);

        public void Initialize()
        {
            _events = EventDispatcher.Instance;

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
            var obj = new GameObject("BannerContainer");
            obj.transform.SetParent(transform, false);
            _container = obj.AddComponent<RectTransform>();
            // 阵营条下方居中
            _container.anchorMin = new Vector2(0.15f, 0.86f);
            _container.anchorMax = new Vector2(0.85f, 0.92f);
            _container.offsetMin = Vector2.zero;
            _container.offsetMax = Vector2.zero;
        }

        private void SubscribeEvents()
        {
            _events.Subscribe<GiftReceivedEventData>(GameEventType.GiftReceived, OnGiftReceived);
        }

        private void UnsubscribeEvents()
        {
            _events.Unsubscribe<GiftReceivedEventData>(GameEventType.GiftReceived, OnGiftReceived);
        }

        private void OnGiftReceived(GiftReceivedEventData data)
        {
            _pendingQueue.Enqueue(new BannerRequest
            {
                UserName = data.UserName,
                GiftName = data.GiftName,
                GiftLevel = data.GiftLevel,
                Faction = data.Faction
            });
        }

        private void Update()
        {
            // 处理当前横幅的生命周期
            if (_currentBanner != null)
            {
                _currentBanner.Timer += Time.deltaTime;
                float totalLife = _currentBanner.TotalDuration;

                if (_currentBanner.Timer < FadeInTime)
                {
                    // Fade in + slide
                    float t = _currentBanner.Timer / FadeInTime;
                    float ease = t * t * (3f - 2f * t); // smoothstep
                    SetBannerAlpha(_currentBanner, ease);
                    _currentBanner.Rect.anchoredPosition = new Vector2(0, Mathf.Lerp(-15f, 0f, ease));
                }
                else if (_currentBanner.Timer > totalLife - FadeOutTime)
                {
                    // Fade out
                    float t = (_currentBanner.Timer - (totalLife - FadeOutTime)) / FadeOutTime;
                    SetBannerAlpha(_currentBanner, 1f - t);
                }
                else
                {
                    SetBannerAlpha(_currentBanner, 1f);
                }

                if (_currentBanner.Timer >= totalLife)
                {
                    Destroy(_currentBanner.Root);
                    _currentBanner = null;
                    _cooldownTimer = CooldownBetween;
                }
            }

            // 冷却
            if (_cooldownTimer > 0)
            {
                _cooldownTimer -= Time.deltaTime;
                return;
            }

            // 弹出下一个
            if (_currentBanner == null && _pendingQueue.Count > 0)
            {
                var request = _pendingQueue.Dequeue();
                ShowBanner(request);
            }
        }

        private void ShowBanner(BannerRequest request)
        {
            bool isHigh = request.GiftLevel >= 6;
            bool isGuardian = request.Faction == "Guardian";

            float height = isHigh ? BannerHeightHigh : BannerHeight;
            float duration = isHigh ? BannerDurationHigh : BannerDurationBase;

            // Root
            var root = new GameObject("Banner");
            root.transform.SetParent(_container, false);
            var rect = root.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.1f, 0f);
            rect.anchorMax = new Vector2(0.9f, 1f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            // CanvasGroup for fade
            var cg = root.AddComponent<CanvasGroup>();
            cg.alpha = 0f;

            // Background
            var bg = root.AddComponent<Image>();
            bg.color = isGuardian ? GuardianBgColor : TroublemakerBgColor;

            // Left accent bar
            var accentObj = new GameObject("Accent");
            accentObj.transform.SetParent(root.transform, false);
            var accentRect = accentObj.AddComponent<RectTransform>();
            accentRect.anchorMin = Vector2.zero;
            accentRect.anchorMax = new Vector2(0.015f, 1);
            accentRect.offsetMin = Vector2.zero;
            accentRect.offsetMax = Vector2.zero;
            var accentImg = accentObj.AddComponent<Image>();
            accentImg.color = isGuardian ? GuardianColor : TroublemakerColor;

            // Icon
            var iconObj = new GameObject("Icon");
            iconObj.transform.SetParent(root.transform, false);
            var iconRect = iconObj.AddComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0, 0.5f);
            iconRect.anchorMax = new Vector2(0, 0.5f);
            iconRect.pivot = new Vector2(0, 0.5f);
            float iconSize = isHigh ? 36f : 28f;
            iconRect.anchoredPosition = new Vector2(12, 0);
            iconRect.sizeDelta = new Vector2(iconSize, iconSize);
            var iconImg = iconObj.AddComponent<Image>();
            iconImg.sprite = IconLoader.GetFactionIcon(request.Faction);
            iconImg.preserveAspect = true;

            // Text
            var textObj = new GameObject("Text");
            textObj.transform.SetParent(root.transform, false);
            var textRect = textObj.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(iconSize + 20, 0);
            textRect.offsetMax = new Vector2(-8, 0);
            var text = textObj.AddComponent<Text>();
            text.font = isHigh ? FontLoader.Bold : FontLoader.Regular;
            text.fontSize = isHigh ? FontLoader.GetFontSize(FontUsage.Body) : FontLoader.GetFontSize(FontUsage.Small);
            text.alignment = TextAnchor.MiddleLeft;
            text.color = Color.white;

            string levelTag = request.GiftLevel >= 6 ? $"<color=#FFD700>Lv{request.GiftLevel}</color>" : $"Lv{request.GiftLevel}";
            text.supportRichText = true;
            text.text = $"{request.UserName} 送出 {levelTag} {request.GiftName}!";

            // Level badge (高等级显示)
            if (isHigh)
            {
                var badgeObj = new GameObject("LvBadge");
                badgeObj.transform.SetParent(root.transform, false);
                var badgeRect = badgeObj.AddComponent<RectTransform>();
                badgeRect.anchorMin = new Vector2(1, 0.5f);
                badgeRect.anchorMax = new Vector2(1, 0.5f);
                badgeRect.pivot = new Vector2(1, 0.5f);
                badgeRect.anchoredPosition = new Vector2(-8, 0);
                badgeRect.sizeDelta = new Vector2(48, 24);
                var badgeBg = badgeObj.AddComponent<Image>();
                badgeBg.color = new Color(1f, 0.84f, 0f, 0.9f);

                var badgeTextObj = new GameObject("BadgeText");
                badgeTextObj.transform.SetParent(badgeObj.transform, false);
                var badgeTextRect = badgeTextObj.AddComponent<RectTransform>();
                badgeTextRect.anchorMin = Vector2.zero;
                badgeTextRect.anchorMax = Vector2.one;
                badgeTextRect.offsetMin = Vector2.zero;
                badgeTextRect.offsetMax = Vector2.zero;
                var badgeText = badgeTextObj.AddComponent<Text>();
                badgeText.font = FontLoader.Bold;
                badgeText.fontSize = 12;
                badgeText.alignment = TextAnchor.MiddleCenter;
                badgeText.color = new Color(0.15f, 0.1f, 0f);
                badgeText.text = $"Lv{request.GiftLevel}";
            }

            _currentBanner = new BannerSlot
            {
                Root = root,
                Rect = rect,
                CanvasGroup = cg,
                TotalDuration = duration + FadeInTime + FadeOutTime,
                Timer = 0f
            };
        }

        private void SetBannerAlpha(BannerSlot slot, float alpha)
        {
            if (slot.CanvasGroup != null)
                slot.CanvasGroup.alpha = alpha;
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        private void OnDestroy()
        {
            if (_currentBanner != null)
            {
                Destroy(_currentBanner.Root);
                _currentBanner = null;
            }
            _pendingQueue.Clear();
        }

        private struct BannerRequest
        {
            public string UserName;
            public string GiftName;
            public int GiftLevel;
            public string Faction;
        }

        private class BannerSlot
        {
            public GameObject Root;
            public RectTransform Rect;
            public CanvasGroup CanvasGroup;
            public float TotalDuration;
            public float Timer;
        }
    }
}
