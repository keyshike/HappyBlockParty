using UnityEngine;
using UnityEngine.UI;
using BlockParty.Infrastructure.Events;

namespace BlockParty.Core.Views.UI
{
    /// <summary>
    /// 礼物视觉特效覆盖层
    /// 收到礼物时在游戏区显示分级全屏视觉效果：
    ///   Lv1-3: 边缘闪光 + 阵营色微亮
    ///   Lv4-5: 半屏冲击波 + 阵营色脉冲
    ///   Lv6-8: 全屏闪光 + 大字提示 + 强烈色彩
    /// </summary>
    public class GiftVisualEffect : MonoBehaviour
    {
        private EventDispatcher _events;

        // 全屏覆盖层
        private Image _flashOverlay;
        private CanvasGroup _flashGroup;

        // 边缘辉光
        private Image _edgeGlowLeft;
        private Image _edgeGlowRight;
        private CanvasGroup _edgeGroup;

        // 大字提示（高等级）
        private Text _bigText;
        private CanvasGroup _bigTextGroup;
        private RectTransform _bigTextRect;

        // 动画状态
        private float _flashTimer;
        private float _flashDuration;
        private Color _flashColor;
        private float _flashPeakAlpha;

        private float _edgeTimer;
        private float _edgeDuration;
        private Color _edgeColor;

        private float _textTimer;
        private float _textDuration;
        private float _textScaleFrom;
        private float _textScaleTo;

        private static readonly Color GuardianFlash = new(0.2f, 0.5f, 1f);
        private static readonly Color TroublemakerFlash = new(1f, 0.25f, 0.2f);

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

            CreateFlashOverlay();
            CreateEdgeGlow();
            CreateBigText();

            SubscribeEvents();
        }

        private void CreateFlashOverlay()
        {
            var obj = new GameObject("FlashOverlay");
            obj.transform.SetParent(transform, false);
            var rect = obj.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            _flashOverlay = obj.AddComponent<Image>();
            _flashOverlay.color = Color.clear;
            _flashOverlay.raycastTarget = false;

            _flashGroup = obj.AddComponent<CanvasGroup>();
            _flashGroup.alpha = 0f;
            _flashGroup.blocksRaycasts = false;
            _flashGroup.interactable = false;
        }

        private void CreateEdgeGlow()
        {
            var groupObj = new GameObject("EdgeGlow");
            groupObj.transform.SetParent(transform, false);
            var groupRect = groupObj.AddComponent<RectTransform>();
            groupRect.anchorMin = Vector2.zero;
            groupRect.anchorMax = Vector2.one;
            groupRect.offsetMin = Vector2.zero;
            groupRect.offsetMax = Vector2.zero;

            _edgeGroup = groupObj.AddComponent<CanvasGroup>();
            _edgeGroup.alpha = 0f;
            _edgeGroup.blocksRaycasts = false;
            _edgeGroup.interactable = false;

            // Left edge
            var leftObj = new GameObject("LeftGlow");
            leftObj.transform.SetParent(groupObj.transform, false);
            var leftRect = leftObj.AddComponent<RectTransform>();
            leftRect.anchorMin = Vector2.zero;
            leftRect.anchorMax = new Vector2(0.06f, 1);
            leftRect.offsetMin = Vector2.zero;
            leftRect.offsetMax = Vector2.zero;
            _edgeGlowLeft = leftObj.AddComponent<Image>();
            _edgeGlowLeft.raycastTarget = false;

            // Right edge
            var rightObj = new GameObject("RightGlow");
            rightObj.transform.SetParent(groupObj.transform, false);
            var rightRect = rightObj.AddComponent<RectTransform>();
            rightRect.anchorMin = new Vector2(0.94f, 0);
            rightRect.anchorMax = Vector2.one;
            rightRect.offsetMin = Vector2.zero;
            rightRect.offsetMax = Vector2.zero;
            _edgeGlowRight = rightObj.AddComponent<Image>();
            _edgeGlowRight.raycastTarget = false;
        }

        private void CreateBigText()
        {
            var obj = new GameObject("BigText");
            obj.transform.SetParent(transform, false);
            _bigTextRect = obj.AddComponent<RectTransform>();
            _bigTextRect.anchorMin = new Vector2(0.1f, 0.35f);
            _bigTextRect.anchorMax = new Vector2(0.9f, 0.65f);
            _bigTextRect.offsetMin = Vector2.zero;
            _bigTextRect.offsetMax = Vector2.zero;

            _bigTextGroup = obj.AddComponent<CanvasGroup>();
            _bigTextGroup.alpha = 0f;
            _bigTextGroup.blocksRaycasts = false;
            _bigTextGroup.interactable = false;

            _bigText = obj.AddComponent<Text>();
            _bigText.font = FontLoader.Title;
            _bigText.fontSize = FontLoader.GetFontSize(FontUsage.Title);
            _bigText.alignment = TextAnchor.MiddleCenter;
            _bigText.fontStyle = FontStyle.Bold;
            _bigText.color = Color.white;
            _bigText.raycastTarget = false;

            // Outline for readability
            var outline = obj.AddComponent<Outline>();
            outline.effectColor = new Color(0, 0, 0, 0.8f);
            outline.effectDistance = new Vector2(2, -2);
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
            int level = data.GiftLevel;
            bool isGuardian = data.Faction == "Guardian";
            Color baseColor = isGuardian ? GuardianFlash : TroublemakerFlash;

            if (level <= 3)
            {
                // 低级: 边缘闪光
                TriggerEdgeGlow(baseColor, 0.8f);
            }
            else if (level <= 5)
            {
                // 中级: 边缘闪光 + 半透明全屏闪
                TriggerEdgeGlow(baseColor, 1.2f);
                TriggerFlash(baseColor, 0.15f, 0.6f);
            }
            else
            {
                // 高级: 强烈全屏闪 + 边缘辉光 + 大字
                TriggerEdgeGlow(baseColor, 1.8f);
                TriggerFlash(baseColor, 0.25f, 1.0f);

                string factionName = isGuardian ? "守护" : "捣蛋";
                string effectDesc = GetEffectDescription(level, isGuardian);
                TriggerBigText($"{factionName} Lv{level}\n{effectDesc}", baseColor, 2.0f);
            }
        }

        private string GetEffectDescription(int level, bool isGuardian)
        {
            return level switch
            {
                6 => isGuardian ? "列清除!" : "迷雾来袭!",
                7 => isGuardian ? "机枪扫射!" : "冻结消除!",
                8 => isGuardian ? "全屏清除!" : "混乱打乱!",
                _ => ""
            };
        }

        private void TriggerFlash(Color color, float peakAlpha, float duration)
        {
            _flashColor = color;
            _flashPeakAlpha = peakAlpha;
            _flashDuration = duration;
            _flashTimer = 0f;
        }

        private void TriggerEdgeGlow(Color color, float duration)
        {
            _edgeColor = color;
            _edgeDuration = duration;
            _edgeTimer = 0f;
        }

        private void TriggerBigText(string text, Color color, float duration)
        {
            _bigText.text = text;
            _bigText.color = color;
            _textDuration = duration;
            _textTimer = 0f;
            _textScaleFrom = 1.5f;
            _textScaleTo = 1.0f;
        }

        private void Update()
        {
            UpdateFlash();
            UpdateEdgeGlow();
            UpdateBigText();
        }

        private void UpdateFlash()
        {
            if (_flashTimer >= _flashDuration)
            {
                _flashGroup.alpha = 0f;
                return;
            }

            _flashTimer += Time.deltaTime;
            float t = _flashTimer / _flashDuration;

            // 快速达到峰值，然后缓慢衰减
            float alpha;
            if (t < 0.15f)
            {
                alpha = Mathf.Lerp(0f, _flashPeakAlpha, t / 0.15f);
            }
            else
            {
                alpha = Mathf.Lerp(_flashPeakAlpha, 0f, (t - 0.15f) / 0.85f);
            }

            _flashOverlay.color = _flashColor;
            _flashGroup.alpha = alpha;
        }

        private void UpdateEdgeGlow()
        {
            if (_edgeTimer >= _edgeDuration)
            {
                _edgeGroup.alpha = 0f;
                return;
            }

            _edgeTimer += Time.deltaTime;
            float t = _edgeTimer / _edgeDuration;

            float alpha;
            if (t < 0.1f)
            {
                alpha = t / 0.1f;
            }
            else
            {
                alpha = 1f - ((t - 0.1f) / 0.9f);
            }
            alpha *= 0.7f;

            Color c = _edgeColor;
            c.a = alpha;
            _edgeGlowLeft.color = c;
            _edgeGlowRight.color = c;
            _edgeGroup.alpha = 1f;
        }

        private void UpdateBigText()
        {
            if (_textTimer >= _textDuration)
            {
                _bigTextGroup.alpha = 0f;
                return;
            }

            _textTimer += Time.deltaTime;
            float t = _textTimer / _textDuration;

            // Scale: pop in then settle
            float scale;
            float alpha;
            if (t < 0.15f)
            {
                float st = t / 0.15f;
                scale = Mathf.Lerp(_textScaleFrom, _textScaleTo, st);
                alpha = st;
            }
            else if (t < 0.7f)
            {
                scale = _textScaleTo;
                alpha = 1f;
            }
            else
            {
                float ft = (t - 0.7f) / 0.3f;
                scale = _textScaleTo;
                alpha = 1f - ft;
            }

            _bigTextGroup.alpha = alpha;
            _bigTextRect.localScale = Vector3.one * scale;
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }
    }
}
