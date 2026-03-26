using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using BlockParty.Core.Systems.Leaderboard;

namespace BlockParty.Core.Views.UI
{
    /// <summary>
    /// 完整排行榜面板
    /// 游戏结束时弹出，或按Tab键临时查看
    /// </summary>
    public class LeaderboardUI : MonoBehaviour
    {
        private LeaderboardManager _leaderboard;
        private CanvasGroup _canvasGroup;
        
        // UI Elements
        private RectTransform _panelRoot;
        private Text _mvpNameText;
        private Text _mvpScoreText;
        private Image _mvpFactionIcon;
        private List<LeaderboardSlot> _guardianSlots = new();
        private List<LeaderboardSlot> _troublemakerSlots = new();
        
        // Animation
        private bool _isShowing;
        private float _animProgress;
        private const float AnimDuration = 0.3f;
        
        // Colors
        private static readonly Color GuardianColor = new Color(0f, 0.83f, 1f);
        private static readonly Color TroublemakerColor = new Color(1f, 0.2f, 0.4f);
        private static readonly Color GoldColor = new Color(1f, 0.85f, 0.2f);
        private static readonly Color PanelBg = new Color(0.02f, 0.02f, 0.08f, 0.95f);
        private static readonly Color SlotBg = new Color(0.1f, 0.1f, 0.15f, 0.8f);
        
        private const int SlotsPerSide = 5;
        private const float SlotHeight = 36f;
        
        public void Initialize(LeaderboardManager leaderboard)
        {
            _leaderboard = leaderboard;
            
            _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            _canvasGroup.alpha = 0;
            _canvasGroup.blocksRaycasts = false;
            
            CreateUI();
            gameObject.SetActive(false);
        }
        
        private void CreateUI()
        {
            // Self rect - 全屏覆盖
            var selfRect = GetComponent<RectTransform>();
            if (selfRect == null)
                selfRect = gameObject.AddComponent<RectTransform>();
            selfRect.anchorMin = Vector2.zero;
            selfRect.anchorMax = Vector2.one;
            selfRect.offsetMin = Vector2.zero;
            selfRect.offsetMax = Vector2.zero;
            
            // 半透明遮罩背景
            var maskImg = gameObject.AddComponent<Image>();
            maskImg.color = new Color(0, 0, 0, 0.7f);
            
            // 主面板
            var panelObj = new GameObject("Panel");
            panelObj.transform.SetParent(transform, false);
            _panelRoot = panelObj.AddComponent<RectTransform>();
            _panelRoot.anchorMin = new Vector2(0.1f, 0.1f);
            _panelRoot.anchorMax = new Vector2(0.9f, 0.9f);
            _panelRoot.offsetMin = Vector2.zero;
            _panelRoot.offsetMax = Vector2.zero;
            var panelBg = panelObj.AddComponent<Image>();
            panelBg.color = PanelBg;
            
            // 标题
            CreateTitle();
            
            // MVP 区域 (中央)
            CreateMVPSection();
            
            // 守护榜 (左侧)
            CreateFactionPanel("守护榜", true, new Vector2(0.02f, 0.1f), new Vector2(0.38f, 0.7f));
            
            // 捣蛋榜 (右侧)
            CreateFactionPanel("捣蛋榜", false, new Vector2(0.62f, 0.1f), new Vector2(0.98f, 0.7f));
        }
        
        private void CreateTitle()
        {
            var titleObj = new GameObject("Title");
            titleObj.transform.SetParent(_panelRoot, false);
            var titleRect = titleObj.AddComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0, 0.9f);
            titleRect.anchorMax = new Vector2(1, 1f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;
            
            var titleText = titleObj.AddComponent<Text>();
            titleText.font = FontLoader.Title;
            titleText.fontSize = 28;
            titleText.color = GoldColor;
            titleText.alignment = TextAnchor.MiddleCenter;
            titleText.text = "本局排行榜";
        }
        
        private void CreateMVPSection()
        {
            var mvpObj = new GameObject("MVP");
            mvpObj.transform.SetParent(_panelRoot, false);
            var mvpRect = mvpObj.AddComponent<RectTransform>();
            mvpRect.anchorMin = new Vector2(0.38f, 0.45f);
            mvpRect.anchorMax = new Vector2(0.62f, 0.88f);
            mvpRect.offsetMin = Vector2.zero;
            mvpRect.offsetMax = Vector2.zero;
            
            // MVP标题
            var mvpTitleObj = new GameObject("MVPTitle");
            mvpTitleObj.transform.SetParent(mvpRect, false);
            var mvpTitleRect = mvpTitleObj.AddComponent<RectTransform>();
            mvpTitleRect.anchorMin = new Vector2(0, 0.85f);
            mvpTitleRect.anchorMax = new Vector2(1, 1);
            mvpTitleRect.offsetMin = Vector2.zero;
            mvpTitleRect.offsetMax = Vector2.zero;
            var mvpTitleText = mvpTitleObj.AddComponent<Text>();
            mvpTitleText.font = FontLoader.Bold;
            mvpTitleText.fontSize = 20;
            mvpTitleText.color = GoldColor;
            mvpTitleText.alignment = TextAnchor.MiddleCenter;
            mvpTitleText.text = "本局 MVP";
            
            // MVP阵营图标
            var iconObj = new GameObject("FactionIcon");
            iconObj.transform.SetParent(mvpRect, false);
            var iconRect = iconObj.AddComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.5f, 0.55f);
            iconRect.anchorMax = new Vector2(0.5f, 0.55f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = new Vector2(60, 60);
            _mvpFactionIcon = iconObj.AddComponent<Image>();
            _mvpFactionIcon.preserveAspect = true;
            
            // MVP名字
            var nameObj = new GameObject("Name");
            nameObj.transform.SetParent(mvpRect, false);
            var nameRect = nameObj.AddComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0, 0.25f);
            nameRect.anchorMax = new Vector2(1, 0.45f);
            nameRect.offsetMin = Vector2.zero;
            nameRect.offsetMax = Vector2.zero;
            _mvpNameText = nameObj.AddComponent<Text>();
            _mvpNameText.font = FontLoader.Bold;
            _mvpNameText.fontSize = 22;
            _mvpNameText.color = Color.white;
            _mvpNameText.alignment = TextAnchor.MiddleCenter;
            
            // MVP分数
            var scoreObj = new GameObject("Score");
            scoreObj.transform.SetParent(mvpRect, false);
            var scoreRect = scoreObj.AddComponent<RectTransform>();
            scoreRect.anchorMin = new Vector2(0, 0.05f);
            scoreRect.anchorMax = new Vector2(1, 0.25f);
            scoreRect.offsetMin = Vector2.zero;
            scoreRect.offsetMax = Vector2.zero;
            _mvpScoreText = scoreObj.AddComponent<Text>();
            _mvpScoreText.font = FontLoader.Bold;
            _mvpScoreText.fontSize = 26;
            _mvpScoreText.color = GoldColor;
            _mvpScoreText.alignment = TextAnchor.MiddleCenter;
        }
        
        private void CreateFactionPanel(string title, bool isGuardian, Vector2 anchorMin, Vector2 anchorMax)
        {
            var panelObj = new GameObject(isGuardian ? "GuardianPanel" : "TroublemakerPanel");
            panelObj.transform.SetParent(_panelRoot, false);
            var panelRect = panelObj.AddComponent<RectTransform>();
            panelRect.anchorMin = anchorMin;
            panelRect.anchorMax = anchorMax;
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
            
            var panelBg = panelObj.AddComponent<Image>();
            panelBg.color = new Color(0.05f, 0.05f, 0.1f, 0.6f);
            
            Color factionColor = isGuardian ? GuardianColor : TroublemakerColor;
            
            // 标题
            var titleObj = new GameObject("Title");
            titleObj.transform.SetParent(panelRect, false);
            var titleRect = titleObj.AddComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0, 0.88f);
            titleRect.anchorMax = new Vector2(1, 1);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;
            var titleText = titleObj.AddComponent<Text>();
            titleText.font = FontLoader.Bold;
            titleText.fontSize = 18;
            titleText.color = factionColor;
            titleText.alignment = TextAnchor.MiddleCenter;
            titleText.text = title;
            
            // 创建槽位
            var slots = isGuardian ? _guardianSlots : _troublemakerSlots;
            for (int i = 0; i < SlotsPerSide; i++)
            {
                var slot = CreateSlot(panelRect, i, factionColor);
                slots.Add(slot);
            }
        }
        
        private LeaderboardSlot CreateSlot(RectTransform parent, int index, Color factionColor)
        {
            float yRatio = 0.85f - (index + 1) * 0.16f;
            
            var slotObj = new GameObject($"Slot_{index}");
            slotObj.transform.SetParent(parent, false);
            var slotRect = slotObj.AddComponent<RectTransform>();
            slotRect.anchorMin = new Vector2(0.05f, yRatio);
            slotRect.anchorMax = new Vector2(0.95f, yRatio + 0.14f);
            slotRect.offsetMin = Vector2.zero;
            slotRect.offsetMax = Vector2.zero;
            
            var slotBg = slotObj.AddComponent<Image>();
            slotBg.color = SlotBg;
            
            // 排名
            var rankObj = new GameObject("Rank");
            rankObj.transform.SetParent(slotRect, false);
            var rankRect = rankObj.AddComponent<RectTransform>();
            rankRect.anchorMin = new Vector2(0, 0);
            rankRect.anchorMax = new Vector2(0.15f, 1);
            rankRect.offsetMin = Vector2.zero;
            rankRect.offsetMax = Vector2.zero;
            var rankText = rankObj.AddComponent<Text>();
            rankText.font = FontLoader.Bold;
            rankText.fontSize = 16;
            rankText.color = index == 0 ? GoldColor : Color.white;
            rankText.alignment = TextAnchor.MiddleCenter;
            rankText.text = $"#{index + 1}";
            
            // 名字
            var nameObj = new GameObject("Name");
            nameObj.transform.SetParent(slotRect, false);
            var nameRect = nameObj.AddComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0.15f, 0);
            nameRect.anchorMax = new Vector2(0.7f, 1);
            nameRect.offsetMin = Vector2.zero;
            nameRect.offsetMax = Vector2.zero;
            var nameText = nameObj.AddComponent<Text>();
            nameText.font = FontLoader.Regular;
            nameText.fontSize = 14;
            nameText.color = factionColor;
            nameText.alignment = TextAnchor.MiddleLeft;
            
            // 分数
            var scoreObj = new GameObject("Score");
            scoreObj.transform.SetParent(slotRect, false);
            var scoreRect = scoreObj.AddComponent<RectTransform>();
            scoreRect.anchorMin = new Vector2(0.7f, 0);
            scoreRect.anchorMax = new Vector2(1, 1);
            scoreRect.offsetMin = Vector2.zero;
            scoreRect.offsetMax = Vector2.zero;
            var scoreText = scoreObj.AddComponent<Text>();
            scoreText.font = FontLoader.Bold;
            scoreText.fontSize = 14;
            scoreText.color = Color.white;
            scoreText.alignment = TextAnchor.MiddleRight;
            
            return new LeaderboardSlot
            {
                Root = slotObj,
                RankText = rankText,
                NameText = nameText,
                ScoreText = scoreText
            };
        }
        
        private void Update()
        {
            // 动画更新
            if (_isShowing && _canvasGroup.alpha < 1)
            {
                _animProgress += Time.deltaTime / AnimDuration;
                _canvasGroup.alpha = Mathf.Clamp01(_animProgress);
            }
            else if (!_isShowing && _canvasGroup.alpha > 0)
            {
                _animProgress -= Time.deltaTime / AnimDuration;
                _canvasGroup.alpha = Mathf.Clamp01(_animProgress);
                if (_canvasGroup.alpha <= 0)
                {
                    gameObject.SetActive(false);
                }
            }
        }
        
        /// <summary>
        /// 显示排行榜
        /// </summary>
        public void Show()
        {
            gameObject.SetActive(true);
            _isShowing = true;
            _animProgress = 0;
            _canvasGroup.blocksRaycasts = true;
            RefreshData();
        }
        
        /// <summary>
        /// 隐藏排行榜
        /// </summary>
        public void Hide()
        {
            _isShowing = false;
            _canvasGroup.blocksRaycasts = false;
        }
        
        /// <summary>
        /// 刷新数据显示
        /// </summary>
        public void RefreshData()
        {
            if (_leaderboard == null) return;
            
            // MVP
            var mvp = _leaderboard.GetMVP();
            if (mvp != null && mvp.TotalScore > 0)
            {
                _mvpNameText.text = mvp.UserName;
                _mvpScoreText.text = mvp.TotalScore.ToString("N0");
                _mvpFactionIcon.sprite = mvp.Faction == "Guardian" 
                    ? IconLoader.FactionGuardian 
                    : IconLoader.FactionTroublemaker;
                _mvpFactionIcon.color = Color.white;
            }
            else
            {
                _mvpNameText.text = "暂无";
                _mvpScoreText.text = "-";
                _mvpFactionIcon.color = new Color(1, 1, 1, 0.3f);
            }
            
            // Guardian ranking
            var gRanking = _leaderboard.GetGuardianRanking(SlotsPerSide);
            for (int i = 0; i < _guardianSlots.Count; i++)
            {
                if (i < gRanking.Count)
                {
                    _guardianSlots[i].NameText.text = TruncateName(gRanking[i].UserName);
                    _guardianSlots[i].ScoreText.text = gRanking[i].TotalScore.ToString("N0");
                    _guardianSlots[i].Root.SetActive(true);
                }
                else
                {
                    _guardianSlots[i].Root.SetActive(false);
                }
            }
            
            // Troublemaker ranking
            var tRanking = _leaderboard.GetTroublemakerRanking(SlotsPerSide);
            for (int i = 0; i < _troublemakerSlots.Count; i++)
            {
                if (i < tRanking.Count)
                {
                    _troublemakerSlots[i].NameText.text = TruncateName(tRanking[i].UserName);
                    _troublemakerSlots[i].ScoreText.text = tRanking[i].TotalScore.ToString("N0");
                    _troublemakerSlots[i].Root.SetActive(true);
                }
                else
                {
                    _troublemakerSlots[i].Root.SetActive(false);
                }
            }
        }
        
        private string TruncateName(string name, int maxLen = 10)
        {
            if (string.IsNullOrEmpty(name)) return "???";
            return name.Length > maxLen ? name.Substring(0, maxLen) + ".." : name;
        }
        
        public bool IsVisible => _isShowing;
        
        private class LeaderboardSlot
        {
            public GameObject Root;
            public Text RankText;
            public Text NameText;
            public Text ScoreText;
        }
    }
}
