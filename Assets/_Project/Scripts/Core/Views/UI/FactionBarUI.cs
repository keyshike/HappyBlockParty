using UnityEngine;
using UnityEngine.UI;
using BlockParty.Core.Systems.Leaderboard;

namespace BlockParty.Core.Views.UI
{
    /// <summary>
    /// 顶部对比条 UI
    /// 以双色进度条实时展示排行榜贡献分
    /// </summary>
    public class FactionBarUI : MonoBehaviour
    {
        private LeaderboardManager _leaderboardManager;

        private RectTransform _barRoot;
        private RectTransform _leftFillRect;
        private RectTransform _rightFillRect;
        private Image _leftFill;
        private Image _rightFill;
        private Text _leftLabel;
        private Text _rightLabel;
        private Text _centerLabel;

        // 动画平滑
        private float _displayRatio = 0.5f;
        private const float SmoothSpeed = 4f;

        private static readonly Color LeftColor = new(0.2f, 0.55f, 1f, 0.9f);
        private static readonly Color RightColor = new(1f, 0.3f, 0.3f, 0.9f);
        private static readonly Color BarBgColor = new(0.12f, 0.12f, 0.12f, 0.7f);

        public void Initialize(LeaderboardManager leaderboardManager)
        {
            _leaderboardManager = leaderboardManager;

            // 确保自身有 RectTransform 并覆盖全屏
            var selfRect = GetComponent<RectTransform>();
            if (selfRect == null)
                selfRect = gameObject.AddComponent<RectTransform>();
            selfRect.anchorMin = Vector2.zero;
            selfRect.anchorMax = Vector2.one;
            selfRect.offsetMin = Vector2.zero;
            selfRect.offsetMax = Vector2.zero;

            CreateUI();
        }

        private void CreateUI()
        {
            // Root panel (top center)
            var rootObj = new GameObject("FactionBar");
            rootObj.transform.SetParent(transform, false);
            _barRoot = rootObj.AddComponent<RectTransform>();
            _barRoot.anchorMin = new Vector2(0.2f, 0.92f);
            _barRoot.anchorMax = new Vector2(0.8f, 0.97f);
            _barRoot.offsetMin = Vector2.zero;
            _barRoot.offsetMax = Vector2.zero;

            // Background
            var bg = rootObj.AddComponent<Image>();
            bg.color = BarBgColor;

            // Left fill
            var lObj = new GameObject("LeftFill");
            lObj.transform.SetParent(rootObj.transform, false);
            _leftFillRect = lObj.AddComponent<RectTransform>();
            _leftFillRect.anchorMin = Vector2.zero;
            _leftFillRect.anchorMax = new Vector2(0.5f, 1);
            _leftFillRect.offsetMin = Vector2.zero;
            _leftFillRect.offsetMax = Vector2.zero;
            _leftFill = lObj.AddComponent<Image>();
            _leftFill.color = LeftColor;

            // Right fill
            var rObj = new GameObject("RightFill");
            rObj.transform.SetParent(rootObj.transform, false);
            _rightFillRect = rObj.AddComponent<RectTransform>();
            _rightFillRect.anchorMin = new Vector2(0.5f, 0);
            _rightFillRect.anchorMax = Vector2.one;
            _rightFillRect.offsetMin = Vector2.zero;
            _rightFillRect.offsetMax = Vector2.zero;
            _rightFill = rObj.AddComponent<Image>();
            _rightFill.color = RightColor;

            // Left label
            var lLabelObj = new GameObject("LeftLabel");
            lLabelObj.transform.SetParent(rootObj.transform, false);
            var lLabelRect = lLabelObj.AddComponent<RectTransform>();
            lLabelRect.anchorMin = Vector2.zero;
            lLabelRect.anchorMax = new Vector2(0.4f, 1);
            lLabelRect.offsetMin = new Vector2(10, 0);
            lLabelRect.offsetMax = Vector2.zero;
            _leftLabel = lLabelObj.AddComponent<Text>();
            _leftLabel.font = FontLoader.Bold;
            _leftLabel.fontSize = FontLoader.GetFontSize(FontUsage.Small);
            _leftLabel.alignment = TextAnchor.MiddleLeft;
            _leftLabel.color = Color.white;
            _leftLabel.text = "贡献 0";

            // Right label
            var rLabelObj = new GameObject("RightLabel");
            rLabelObj.transform.SetParent(rootObj.transform, false);
            var rLabelRect = rLabelObj.AddComponent<RectTransform>();
            rLabelRect.anchorMin = new Vector2(0.6f, 0);
            rLabelRect.anchorMax = Vector2.one;
            rLabelRect.offsetMin = Vector2.zero;
            rLabelRect.offsetMax = new Vector2(-10, 0);
            _rightLabel = rLabelObj.AddComponent<Text>();
            _rightLabel.font = FontLoader.Bold;
            _rightLabel.fontSize = FontLoader.GetFontSize(FontUsage.Small);
            _rightLabel.alignment = TextAnchor.MiddleRight;
            _rightLabel.color = Color.white;
            _rightLabel.text = "";

            // Center label
            var cObj = new GameObject("CenterLabel");
            cObj.transform.SetParent(rootObj.transform, false);
            var cRect = cObj.AddComponent<RectTransform>();
            cRect.anchorMin = new Vector2(0.35f, 0);
            cRect.anchorMax = new Vector2(0.65f, 1);
            cRect.offsetMin = Vector2.zero;
            cRect.offsetMax = Vector2.zero;
            _centerLabel = cObj.AddComponent<Text>();
            _centerLabel.font = FontLoader.Title;
            _centerLabel.fontSize = FontLoader.GetFontSize(FontUsage.Small);
            _centerLabel.alignment = TextAnchor.MiddleCenter;
            _centerLabel.fontStyle = FontStyle.Bold;
            _centerLabel.color = Color.yellow;
            _centerLabel.text = "Leaderboard";
        }

        private void Update()
        {
            if (_leaderboardManager == null) return;

            int totalScore = _leaderboardManager.GetGuardianTotalScore() + _leaderboardManager.GetTroublemakerTotalScore();
            _leftLabel.text = $"Total: {FormatScore(totalScore)}";
        }

        private static string FormatScore(int score)
        {
            if (score >= 1000000) return $"{score / 1000000f:F1}M";
            if (score >= 10000) return $"{score / 1000f:F1}K";
            return score.ToString();
        }
    }
}
