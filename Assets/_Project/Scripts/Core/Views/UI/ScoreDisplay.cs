using UnityEngine;
using UnityEngine.UI;

namespace BlockParty.Core.Views.UI
{
    /// <summary>
    /// 得分显示组件
    /// 显示分数、连击、消除行数、高度（图标+中文标题+数值）
    /// </summary>
    public class ScoreDisplay : MonoBehaviour
    {
        private Text _scoreText;
        private Text _comboText;
        private Text _rowsText;
        private Text _heightText;

        private GameObject _comboRow;
        private GameObject _rowsRow;
        private GameObject _heightRow;

        private int _displayedScore;
        private int _targetScore;
        private float _scoreAnimSpeed = 5f;

        private const float IconSize = 32f;
        private const float RowHeight = 44f;

        private void Awake()
        {
            CreateUI();
        }

        private void CreateUI()
        {
            // Score (始终可见 - 位置0)
            var scoreRow = CreateStatRow("ScoreRow", new Vector2(0, 0), IconLoader.IconScore, "得分");
            _scoreText = scoreRow.valueText;
            _scoreText.text = "0";

            // Rows (始终可见 - 位置1)
            var rowsRow = CreateStatRow("RowsRow", new Vector2(0, -RowHeight), IconLoader.IconRows, "消行");
            _rowsText = rowsRow.valueText;
            _rowsText.text = "0";
            _rowsRow = rowsRow.root;

            // Height (始终可见 - 位置2)
            var heightRow = CreateStatRow("HeightRow", new Vector2(0, -RowHeight * 2), IconLoader.IconHeight, "高度");
            _heightText = heightRow.valueText;
            _heightText.text = "0";
            _heightRow = heightRow.root;

            // Combo (动态显示 - 位置3，仅连击时出现)
            var comboRow = CreateStatRow("ComboRow", new Vector2(0, -RowHeight * 3), IconLoader.IconCombo, "连击");
            _comboText = comboRow.valueText;
            _comboText.text = "";
            _comboRow = comboRow.root;
            _comboRow.SetActive(false);
        }

        private (GameObject root, Text valueText) CreateStatRow(string name, Vector2 offset, Sprite iconSprite, string title)
        {
            var rowObj = new GameObject(name);
            rowObj.transform.SetParent(transform, false);

            var rowRect = rowObj.AddComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0, 1);
            rowRect.anchorMax = new Vector2(1, 1);
            rowRect.pivot = new Vector2(0, 1);
            rowRect.anchoredPosition = offset;
            rowRect.sizeDelta = new Vector2(0, RowHeight);

            // Icon
            var iconObj = new GameObject("Icon");
            iconObj.transform.SetParent(rowObj.transform, false);
            var iconRect = iconObj.AddComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0, 0.5f);
            iconRect.anchorMax = new Vector2(0, 0.5f);
            iconRect.pivot = new Vector2(0, 0.5f);
            iconRect.anchoredPosition = new Vector2(8, 0);
            iconRect.sizeDelta = new Vector2(IconSize, IconSize);
            var icon = iconObj.AddComponent<Image>();
            icon.sprite = iconSprite;
            icon.preserveAspect = true;

            // Title label (中文)
            var titleObj = new GameObject("Title");
            titleObj.transform.SetParent(rowObj.transform, false);
            var titleRect = titleObj.AddComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0, 0);
            titleRect.anchorMax = new Vector2(0, 1);
            titleRect.pivot = new Vector2(0, 0.5f);
            titleRect.anchoredPosition = new Vector2(IconSize + 12, 0);
            titleRect.sizeDelta = new Vector2(50, 0);
            var titleText = titleObj.AddComponent<Text>();
            titleText.font = FontLoader.Regular;
            titleText.fontSize = 16;
            titleText.color = new Color(0.6f, 0.7f, 0.8f, 1f);
            titleText.alignment = TextAnchor.MiddleLeft;
            titleText.text = title;

            // Value text (数值)
            var valueObj = new GameObject("Value");
            valueObj.transform.SetParent(rowObj.transform, false);
            var valueRect = valueObj.AddComponent<RectTransform>();
            valueRect.anchorMin = new Vector2(0, 0);
            valueRect.anchorMax = new Vector2(1, 1);
            valueRect.offsetMin = new Vector2(IconSize + 64, 0);
            valueRect.offsetMax = new Vector2(-4, 0);
            var valueText = valueObj.AddComponent<Text>();
            valueText.font = FontLoader.Bold;
            valueText.fontSize = 20;
            valueText.color = Color.white;
            valueText.alignment = TextAnchor.MiddleLeft;

            return (rowObj, valueText);
        }

        private void Update()
        {
            if (_displayedScore != _targetScore)
            {
                _displayedScore = (int)Mathf.MoveTowards(_displayedScore, _targetScore, 
                    Mathf.Max(1, (_targetScore - _displayedScore) * _scoreAnimSpeed * Time.deltaTime));
                _scoreText.text = _displayedScore.ToString("N0");
            }
        }

        public void UpdateScore(int score) => _targetScore = score;

        public void UpdateCombo(int comboCount, float multiplier)
        {
            if (comboCount > 1)
            {
                _comboRow.SetActive(true);
                _comboText.text = $"x{comboCount} ({multiplier:F1}x)";
                _comboText.color = Color.yellow;
            }
            else if (comboCount == 1)
            {
                _comboRow.SetActive(false);
            }
        }

        public void ClearCombo() => _comboRow.SetActive(false);
        public void UpdateRows(int rows) => _rowsText.text = rows.ToString("N0");
        public void UpdateHeight(int height) => _heightText.text = height.ToString();

        public void ResetDisplay()
        {
            _displayedScore = 0;
            _targetScore = 0;
            _scoreText.text = "0";
            _comboRow.SetActive(false);
            _rowsText.text = "0";
            _heightText.text = "0";
        }
    }
}
