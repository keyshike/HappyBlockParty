using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using BlockParty.Core.Systems.Interaction;

namespace BlockParty.Core.Views.UI
{
    /// <summary>
    /// AI 技能能量条 UI（世界空间）
    /// 6 条独立能量条纵向堆积，紧贴棋盘左侧
    /// 从上到下：消除3行 → 消除4行 → 连消 → 累计消5行 → 进化 → 终极
    /// 每条：图标(顶) → 竖向能量条(中) → 计数(底)，无文字说明
    /// </summary>
    public class AISkillEnergyBarUI : MonoBehaviour
    {
        private AISkillManager _mgr;
        private EnergyBar[] _bars;

        private Text _popupText;
        private CanvasGroup _popupGroup;
        private Coroutine _popupCoroutine;

        // === 6 条能量条配色 ===
        private static readonly Color[] FillColors =
        {
            new Color(1f, 0.25f, 0.2f, 1f),     // 0: 消除3行 (红)
            new Color(0.85f, 0.1f, 0.15f, 1f),  // 1: 消除4行 (深红)
            new Color(1f, 0.6f, 0.1f, 1f),      // 2: 连消 (橙)
            new Color(0.3f, 0.55f, 1f, 1f),     // 3: 累计消5行 (蓝)
            new Color(0.2f, 0.8f, 0.8f, 1f),    // 4: 进化 (青)
            new Color(1f, 0.85f, 0.15f, 1f),    // 5: 终极 (金)
        };

        private static readonly Color[] GlowColors =
        {
            new Color(1f, 0.5f, 0.45f, 1f),
            new Color(1f, 0.35f, 0.4f, 1f),
            new Color(1f, 0.8f, 0.3f, 1f),
            new Color(0.5f, 0.75f, 1f, 1f),
            new Color(0.4f, 1f, 1f, 1f),
            new Color(1f, 0.95f, 0.5f, 1f),
        };

        private static readonly string[] IconChars = { "3", "4", "C", "5", "E", "U" };

        private static readonly Color BarBgColor = new Color(0.08f, 0.08f, 0.14f, 0.85f);

        // === 布局常量 (Canvas 像素, scale=0.05 → 1px=0.05 世界单位) ===
        private const float CanvasScale = 0.05f;
        private const float CanvasWidth = 40f;
        private const float IconSize = 16f;
        private const float BarWidth = 16f;
        private const float BarHeight = 90f;
        private const float CountHeight = 16f;
        private const float Gap = 3f;
        private const float SectionSpacing = 6f;
        private const int BarCount = 6;
        private const float SectionHeight = IconSize + Gap + BarHeight + Gap + CountHeight;
        private const float TotalCanvasHeight = SectionHeight * BarCount + SectionSpacing * (BarCount - 1);

        public void Initialize(AISkillManager mgr)
        {
            _mgr = mgr;
            _bars = new EnergyBar[BarCount];
            CreateUI();
            SubscribeEvents();
            RefreshBars();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
        }

        #region Events

        private void SubscribeEvents()
        {
            if (_mgr == null) return;
            _mgr.OnEnergyChanged += RefreshBars;
            _mgr.OnInstantClearBomb += OnInstantClearBomb;
            _mgr.OnComboBomb += OnComboBomb;
            _mgr.OnCumulativeBomb += OnCumulativeBomb;
            _mgr.OnEvolutionTriggered += OnEvolution;
            _mgr.OnUltimateTriggered += OnUltimate;
        }

        private void UnsubscribeEvents()
        {
            if (_mgr == null) return;
            _mgr.OnEnergyChanged -= RefreshBars;
            _mgr.OnInstantClearBomb -= OnInstantClearBomb;
            _mgr.OnComboBomb -= OnComboBomb;
            _mgr.OnCumulativeBomb -= OnCumulativeBomb;
            _mgr.OnEvolutionTriggered -= OnEvolution;
            _mgr.OnUltimateTriggered -= OnUltimate;
        }

        #endregion

        #region UI Creation

        private void CreateUI()
        {
            // World Space Canvas
            var canvasObj = new GameObject("EnergyCanvas");
            canvasObj.transform.SetParent(transform, false);
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 50;

            var rt = canvasObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(CanvasWidth, TotalCanvasHeight);
            rt.localPosition = new Vector3(0, TotalCanvasHeight * CanvasScale * 0.5f, 0);
            rt.localScale = Vector3.one * CanvasScale;

            canvasObj.AddComponent<GraphicRaycaster>();

            // 6 条能量条从上到下
            float y = TotalCanvasHeight * 0.5f;
            for (int i = 0; i < BarCount; i++)
            {
                y -= SectionHeight * 0.5f;
                _bars[i] = CreateBarSection(canvasObj.transform, y, i);
                y -= SectionHeight * 0.5f + SectionSpacing;
            }

            // 弹出提示
            CreatePopup(canvasObj.transform);
        }

        private EnergyBar CreateBarSection(Transform parent, float centerY, int index)
        {
            var bar = new EnergyBar
            {
                FillColor = FillColors[index],
                GlowColor = GlowColors[index]
            };

            // 区域容器
            var section = new GameObject($"Bar_{index}");
            section.transform.SetParent(parent, false);
            var sectionRect = section.AddComponent<RectTransform>();
            sectionRect.anchoredPosition = new Vector2(0, centerY);
            sectionRect.sizeDelta = new Vector2(CanvasWidth, SectionHeight);
            bar.Container = section;

            float curY = SectionHeight * 0.5f;

            // 1. 顶部图标（带颜色背景的字符）
            curY -= IconSize * 0.5f;
            CreateIcon(section.transform, curY, index);
            curY -= IconSize * 0.5f + Gap;

            // 2. 竖向能量条
            float barCenterY = curY - BarHeight * 0.5f;
            curY -= BarHeight + Gap;

            // 2a. 条背景
            var bgObj = new GameObject("BarBG");
            bgObj.transform.SetParent(section.transform, false);
            var bgRect = bgObj.AddComponent<RectTransform>();
            bgRect.anchoredPosition = new Vector2(0, barCenterY);
            bgRect.sizeDelta = new Vector2(BarWidth, BarHeight);
            var bgImg = bgObj.AddComponent<Image>();
            bgImg.color = BarBgColor;

            // 2b. 条填充（从底部向上）
            var fillObj = new GameObject("BarFill");
            fillObj.transform.SetParent(bgObj.transform, false);
            var fillRect = fillObj.AddComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(0, 0);
            fillRect.anchorMax = new Vector2(1, 0);
            fillRect.pivot = new Vector2(0.5f, 0);
            fillRect.offsetMin = new Vector2(1, 1);
            fillRect.offsetMax = new Vector2(-1, 0);
            var fillImg = fillObj.AddComponent<Image>();
            fillImg.color = FillColors[index];
            bar.FillRect = fillRect;
            bar.FillImage = fillImg;
            bar.BarBGRect = bgRect;

            // 3. 底部计数文本
            var countObj = new GameObject("Count");
            countObj.transform.SetParent(section.transform, false);
            var countRect = countObj.AddComponent<RectTransform>();
            countRect.anchoredPosition = new Vector2(0, curY - CountHeight * 0.5f);
            countRect.sizeDelta = new Vector2(CanvasWidth, CountHeight);
            var countText = countObj.AddComponent<Text>();
            countText.font = FontLoader.Bold;
            countText.fontSize = 11;
            countText.color = Color.white;
            countText.alignment = TextAnchor.MiddleCenter;
            countText.text = "0";
            countText.horizontalOverflow = HorizontalWrapMode.Overflow;
            var outline = countObj.AddComponent<Outline>();
            outline.effectColor = new Color(0, 0, 0, 0.85f);
            outline.effectDistance = new Vector2(1, -1);
            bar.CountText = countText;

            return bar;
        }

        private void CreateIcon(Transform parent, float centerY, int index)
        {
            // 图标背景
            var iconBg = new GameObject("IconBG");
            iconBg.transform.SetParent(parent, false);
            var bgRect = iconBg.AddComponent<RectTransform>();
            bgRect.anchoredPosition = new Vector2(0, centerY);
            bgRect.sizeDelta = new Vector2(IconSize, IconSize);
            var bgImg = iconBg.AddComponent<Image>();
            bgImg.color = FillColors[index];

            // 图标字符
            var iconText = new GameObject("IconText");
            iconText.transform.SetParent(iconBg.transform, false);
            var textRect = iconText.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            var text = iconText.AddComponent<Text>();
            text.font = FontLoader.Bold;
            text.fontSize = 10;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            text.text = IconChars[index];
        }

        private void CreatePopup(Transform parent)
        {
            var popupObj = new GameObject("SkillPopup");
            popupObj.transform.SetParent(parent, false);
            var popupRect = popupObj.AddComponent<RectTransform>();
            popupRect.anchoredPosition = new Vector2(-40, 0);
            popupRect.sizeDelta = new Vector2(100, 22);

            _popupGroup = popupObj.AddComponent<CanvasGroup>();
            _popupGroup.alpha = 0;
            _popupGroup.blocksRaycasts = false;

            var bg = popupObj.AddComponent<Image>();
            bg.color = new Color(0.04f, 0.04f, 0.12f, 0.92f);

            var textObj = new GameObject("Text");
            textObj.transform.SetParent(popupObj.transform, false);
            var textRect = textObj.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(3, 0);
            textRect.offsetMax = new Vector2(-3, 0);
            _popupText = textObj.AddComponent<Text>();
            _popupText.font = FontLoader.Bold;
            _popupText.fontSize = 10;
            _popupText.color = Color.white;
            _popupText.alignment = TextAnchor.MiddleCenter;
            _popupText.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        #endregion

        #region Refresh

        private void RefreshBars()
        {
            if (_mgr == null) return;

            int lc = _mgr.LastClearCount;

            // 0: 一次性消除3行
            int v0 = Mathf.Min(lc, 3);
            _bars[0].SetProgress(v0 / 3f);
            _bars[0].CountText.text = $"{v0}/3";
            _bars[0].FillImage.color = lc >= 3 ? _bars[0].GlowColor : _bars[0].FillColor;

            // 1: 一次性消除4行
            int v1 = Mathf.Min(lc, 4);
            _bars[1].SetProgress(v1 / 4f);
            _bars[1].CountText.text = $"{v1}/4";
            _bars[1].FillImage.color = lc >= 4 ? _bars[1].GlowColor : _bars[1].FillColor;

            // 2: 连消
            int combo = _mgr.CurrentCombo;
            int ct = _mgr.ComboThreshold;
            _bars[2].SetProgress(ct > 0 ? Mathf.Clamp01((float)combo / ct) : 0f);
            _bars[2].CountText.text = $"{combo}/{ct}";
            _bars[2].FillImage.color = combo >= ct ? _bars[2].GlowColor : _bars[2].FillColor;

            // 3: 累计消行炸弹（每5行）
            int lsb = _mgr.LinesSinceLastBomb;
            int btl = _mgr.BombTriggerLines;
            _bars[3].SetProgress(btl > 0 ? Mathf.Clamp01((float)lsb / btl) : 0f);
            _bars[3].CountText.text = $"{lsb}/{btl}";

            // 4: 进化（每20行）
            int lse = Mathf.Max(0, _mgr.LinesSinceLastEvolution);
            int etl = _mgr.EvolutionTriggerLines;
            _bars[4].SetProgress(etl > 0 ? Mathf.Clamp01((float)lse / etl) : 0f);
            _bars[4].CountText.text = $"{lse}/{etl}";

            // 5: 终极（每50行）
            int lsu = Mathf.Max(0, _mgr.LinesSinceLastUltimate);
            int utl = _mgr.UltimateTriggerLines;
            _bars[5].SetProgress(utl > 0 ? Mathf.Clamp01((float)lsu / utl) : 0f);
            _bars[5].CountText.text = $"{lsu}/{utl}";
        }

        #endregion

        #region Skill Event Handlers

        private void OnInstantClearBomb(int lines, int radius)
        {
            FlashBar(lines >= 4 ? 1 : 0);
            ShowPopup($"{lines}行 {radius}x{radius}", FillColors[lines >= 4 ? 1 : 0]);
        }

        private void OnComboBomb(int combo, int bombCount)
        {
            FlashBar(2);
            ShowPopup($"x{combo} x{bombCount}", FillColors[2]);
        }

        private void OnCumulativeBomb(int radius)
        {
            FlashBar(3);
            ShowPopup($"{radius}x{radius}", FillColors[3]);
        }

        private void OnEvolution(float duration)
        {
            FlashBar(4);
            ShowPopup($"{duration:F0}s", FillColors[4]);
        }

        private void OnUltimate(float duration)
        {
            FlashBar(5);
            ShowPopup($"{duration:F0}s", FillColors[5]);
        }

        #endregion

        #region Animations

        private void FlashBar(int index)
        {
            if (index < 0 || index >= BarCount || _bars[index] == null) return;
            StartCoroutine(FlashCoroutine(_bars[index]));
        }

        private IEnumerator FlashCoroutine(EnergyBar bar)
        {
            Color original = bar.FillImage.color;
            for (int i = 0; i < 3; i++)
            {
                bar.FillImage.color = Color.white;
                yield return new WaitForSeconds(0.07f);
                bar.FillImage.color = bar.GlowColor;
                yield return new WaitForSeconds(0.07f);
            }
            bar.FillImage.color = original;
        }

        private void ShowPopup(string text, Color color)
        {
            if (_popupCoroutine != null)
                StopCoroutine(_popupCoroutine);
            _popupText.text = text;
            _popupText.color = color;
            _popupCoroutine = StartCoroutine(PopupCoroutine());
        }

        private IEnumerator PopupCoroutine()
        {
            float fadeIn = 0.12f;
            float elapsed = 0f;
            while (elapsed < fadeIn)
            {
                elapsed += Time.deltaTime;
                _popupGroup.alpha = Mathf.Clamp01(elapsed / fadeIn);
                yield return null;
            }
            _popupGroup.alpha = 1f;

            yield return new WaitForSeconds(1.2f);

            float fadeOut = 0.3f;
            elapsed = 0f;
            while (elapsed < fadeOut)
            {
                elapsed += Time.deltaTime;
                _popupGroup.alpha = 1f - Mathf.Clamp01(elapsed / fadeOut);
                yield return null;
            }
            _popupGroup.alpha = 0f;
            _popupCoroutine = null;
        }

        #endregion

        #region Inner Types

        private class EnergyBar
        {
            public GameObject Container;
            public RectTransform FillRect;
            public RectTransform BarBGRect;
            public Image FillImage;
            public Text CountText;
            public Color FillColor;
            public Color GlowColor;

            public void SetProgress(float progress)
            {
                progress = Mathf.Clamp01(progress);
                if (FillRect != null)
                    FillRect.anchorMax = new Vector2(1, progress);
            }
        }

        #endregion
    }
}
