using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using BlockParty.Core.Systems.Interaction;
using BlockParty.Infrastructure.Events;

namespace BlockParty.Core.Views.UI
{
    /// <summary>
    /// 右侧效果指示器 UI（精简版）
    /// 以紧凑的图标列表展示当前活跃的持续性效果
    /// </summary>
    public class EffectIndicatorUI : MonoBehaviour
    {
        private EffectManager _effectManager;
        private RectTransform _container;
        private readonly List<EffectSlot> _slots = new();

        private static readonly Color DefaultEffectColor = new(0.4f, 0.75f, 1f, 0.85f);
        private static readonly Color BarBgColor = new(0.08f, 0.08f, 0.08f, 0.65f);

        // 更紧凑的尺寸
        private const float SlotHeight = 28f;
        private const float SlotSpacing = 2f;
        private const float PanelWidth = 150f;
        private const float IconSize = 22f;
        private const float RightMargin = 66f; // 为 FocusQueueUI 留出空间

        public void Initialize(EffectManager effectManager)
        {
            _effectManager = effectManager;
            
            // 确保自身 RectTransform 覆盖全屏
            var selfRect = GetComponent<RectTransform>();
            if (selfRect == null)
                selfRect = gameObject.AddComponent<RectTransform>();
            selfRect.anchorMin = Vector2.zero;
            selfRect.anchorMax = Vector2.one;
            selfRect.offsetMin = Vector2.zero;
            selfRect.offsetMax = Vector2.zero;
            
            CreateContainer();
        }

        private void CreateContainer()
        {
            var containerObj = new GameObject("EffectList");
            containerObj.transform.SetParent(transform, false);

            _container = containerObj.AddComponent<RectTransform>();
            _container.anchorMin = new Vector2(1, 0.45f);
            _container.anchorMax = new Vector2(1, 0.88f);
            _container.pivot = new Vector2(1, 1);
            _container.anchoredPosition = new Vector2(-RightMargin, 0);
            _container.sizeDelta = new Vector2(PanelWidth, 0);
        }

        private void Update()
        {
            if (_effectManager == null) return;
            SyncSlots();
        }

        private void SyncSlots()
        {
            var activeEffects = _effectManager.ActiveEffects;
            int needed = activeEffects.Count;

            // Grow pool
            while (_slots.Count < needed)
            {
                _slots.Add(CreateSlot(_slots.Count));
            }

            // Update visible slots
            for (int i = 0; i < needed; i++)
            {
                var active = activeEffects[i];
                var slot = _slots[i];
                slot.Root.SetActive(true);

                Color effectColor = DefaultEffectColor;

                // 更新图标
                var effectIcon = IconLoader.GetEffectIcon(active.Effect.EffectId);
                if (effectIcon != null)
                {
                    slot.Icon.sprite = effectIcon;
                    slot.Icon.color = Color.white;
                }
                else
                {
                    slot.Icon.color = effectColor;
                }

                // 简化显示：仅效果名 + 时间
                slot.NameLabel.text = active.Effect.EffectName;
                slot.NameLabel.color = effectColor;

                slot.TimeLabel.text = $"{active.RemainingTime:F0}s";
                slot.TimeLabel.color = new Color(1, 1, 1, 0.8f);

                float progress = active.Progress;
                slot.BarFill.fillAmount = progress;
                slot.BarFill.color = new Color(effectColor.r, effectColor.g, effectColor.b, 0.25f);

                // Stack indicator (更紧凑)
                if (active.StackIndex > 0)
                {
                    slot.StackLabel.text = $"x{active.StackIndex + 1}";
                    slot.StackLabel.gameObject.SetActive(true);
                }
                else
                {
                    slot.StackLabel.gameObject.SetActive(false);
                }

                // Position
                float y = -(SlotHeight + SlotSpacing) * i;
                slot.Rect.anchoredPosition = new Vector2(0, y);
            }

            // Hide excess
            for (int i = needed; i < _slots.Count; i++)
            {
                _slots[i].Root.SetActive(false);
            }
        }

        private EffectSlot CreateSlot(int index)
        {
            var root = new GameObject($"EffectSlot_{index}");
            root.transform.SetParent(_container, false);

            var rect = root.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(0, 1);
            rect.sizeDelta = new Vector2(0, SlotHeight);

            // Background
            var bgImg = root.AddComponent<Image>();
            bgImg.color = BarBgColor;

            // Progress bar fill
            var barObj = new GameObject("BarFill");
            barObj.transform.SetParent(root.transform, false);
            var barRect = barObj.AddComponent<RectTransform>();
            barRect.anchorMin = Vector2.zero;
            barRect.anchorMax = Vector2.one;
            barRect.offsetMin = Vector2.zero;
            barRect.offsetMax = Vector2.zero;
            var barFill = barObj.AddComponent<Image>();
            barFill.type = Image.Type.Filled;
            barFill.fillMethod = Image.FillMethod.Horizontal;
            barFill.fillAmount = 1f;
            barFill.color = new Color(1, 1, 1, 0.12f);

            // Icon (左侧)
            var iconObj = new GameObject("Icon");
            iconObj.transform.SetParent(root.transform, false);
            var iconRect = iconObj.AddComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0, 0.5f);
            iconRect.anchorMax = new Vector2(0, 0.5f);
            iconRect.pivot = new Vector2(0, 0.5f);
            iconRect.anchoredPosition = new Vector2(3, 0);
            iconRect.sizeDelta = new Vector2(IconSize, IconSize);
            var icon = iconObj.AddComponent<Image>();
            icon.preserveAspect = true;

            // Name label
            var nameObj = new GameObject("Name");
            nameObj.transform.SetParent(root.transform, false);
            var nameRect = nameObj.AddComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0, 0);
            nameRect.anchorMax = new Vector2(0.7f, 1);
            nameRect.offsetMin = new Vector2(IconSize + 6, 0);
            nameRect.offsetMax = Vector2.zero;
            var nameLabel = nameObj.AddComponent<Text>();
            nameLabel.font = FontLoader.Regular;
            nameLabel.fontSize = 11;
            nameLabel.alignment = TextAnchor.MiddleLeft;
            nameLabel.color = Color.white;

            // Time label
            var timeObj = new GameObject("Time");
            timeObj.transform.SetParent(root.transform, false);
            var timeRect = timeObj.AddComponent<RectTransform>();
            timeRect.anchorMin = new Vector2(0.7f, 0);
            timeRect.anchorMax = new Vector2(0.9f, 1);
            timeRect.offsetMin = Vector2.zero;
            timeRect.offsetMax = Vector2.zero;
            var timeLabel = timeObj.AddComponent<Text>();
            timeLabel.font = FontLoader.Regular;
            timeLabel.fontSize = 10;
            timeLabel.alignment = TextAnchor.MiddleRight;
            timeLabel.color = new Color(1, 1, 1, 0.7f);

            // Stack label
            var stackObj = new GameObject("Stack");
            stackObj.transform.SetParent(root.transform, false);
            var stackRect = stackObj.AddComponent<RectTransform>();
            stackRect.anchorMin = new Vector2(0.9f, 0);
            stackRect.anchorMax = new Vector2(1f, 1);
            stackRect.offsetMin = Vector2.zero;
            stackRect.offsetMax = new Vector2(-1, 0);
            var stackLabel = stackObj.AddComponent<Text>();
            stackLabel.font = FontLoader.Bold;
            stackLabel.fontSize = 9;
            stackLabel.alignment = TextAnchor.MiddleCenter;
            stackLabel.color = new Color(1f, 0.85f, 0.3f, 0.9f);
            stackObj.SetActive(false);

            return new EffectSlot
            {
                Root = root,
                Rect = rect,
                Icon = icon,
                BarFill = barFill,
                NameLabel = nameLabel,
                TimeLabel = timeLabel,
                StackLabel = stackLabel
            };
        }

        private class EffectSlot
        {
            public GameObject Root;
            public RectTransform Rect;
            public Image Icon;
            public Image BarFill;
            public Text NameLabel;
            public Text TimeLabel;
            public Text StackLabel;
        }
    }
}
