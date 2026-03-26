using UnityEngine;
using UnityEngine.UI;
using BlockParty.Core.Systems.Leaderboard;

namespace BlockParty.Core.Views.UI
{
    /// <summary>
    /// 迷你贡献指示器
    /// 游戏进行中显示在右下角，展示双方阵营 Top 1
    /// </summary>
    public class MiniContributionIndicator : MonoBehaviour
    {
        private LeaderboardManager _leaderboard;
        private RectTransform _container;
        
        private Text _guardianText;
        private Text _troublemakerText;
        private Image _guardianIcon;
        private Image _troublemakerIcon;
        
        private static readonly Color GuardianColor = new Color(0f, 0.83f, 1f);
        private static readonly Color TroublemakerColor = new Color(1f, 0.2f, 0.4f);
        private static readonly Color BgColor = new Color(0.05f, 0.05f, 0.1f, 0.85f);
        
        private const float UpdateInterval = 1f;
        private float _updateTimer;
        
        public void Initialize(LeaderboardManager leaderboard)
        {
            _leaderboard = leaderboard;
            CreateUI();
        }
        
        private void CreateUI()
        {
            // Self rect - 右下角
            var selfRect = GetComponent<RectTransform>();
            if (selfRect == null)
                selfRect = gameObject.AddComponent<RectTransform>();

            selfRect.anchorMin = new Vector2(1, 0);
            selfRect.anchorMax = new Vector2(1, 0);
            selfRect.pivot = new Vector2(1, 0);
            selfRect.anchoredPosition = new Vector2(-10, 10);
            selfRect.sizeDelta = new Vector2(200, 70);
            
            // Background
            var bgImg = gameObject.AddComponent<Image>();
            bgImg.color = BgColor;
            
            // Title
            var titleObj = CreateChild("Title", selfRect);
            var titleRect = titleObj.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0, 1);
            titleRect.anchorMax = new Vector2(1, 1);
            titleRect.pivot = new Vector2(0.5f, 1);
            titleRect.anchoredPosition = Vector2.zero;
            titleRect.sizeDelta = new Vector2(0, 20);
            var titleText = titleObj.AddComponent<Text>();
            titleText.font = FontLoader.Bold;
            titleText.fontSize = 12;
            titleText.color = new Color(1f, 0.9f, 0.3f);
            titleText.alignment = TextAnchor.MiddleCenter;
            titleText.text = "本局贡献 Top1";
            
            // Guardian row
            var gRow = CreateChild("GuardianRow", selfRect);
            var gRowRect = gRow.GetComponent<RectTransform>();
            gRowRect.anchorMin = new Vector2(0, 0.5f);
            gRowRect.anchorMax = new Vector2(1, 1);
            gRowRect.offsetMin = new Vector2(4, 0);
            gRowRect.offsetMax = new Vector2(-4, -20);
            
            var gIconObj = CreateChild("Icon", gRowRect);
            var gIconRect = gIconObj.GetComponent<RectTransform>();
            gIconRect.anchorMin = new Vector2(0, 0.5f);
            gIconRect.anchorMax = new Vector2(0, 0.5f);
            gIconRect.pivot = new Vector2(0, 0.5f);
            gIconRect.anchoredPosition = Vector2.zero;
            gIconRect.sizeDelta = new Vector2(20, 20);
            _guardianIcon = gIconObj.AddComponent<Image>();
            _guardianIcon.sprite = IconLoader.FactionGuardian;
            _guardianIcon.preserveAspect = true;
            
            var gTextObj = CreateChild("Text", gRowRect);
            var gTextRect = gTextObj.GetComponent<RectTransform>();
            gTextRect.anchorMin = Vector2.zero;
            gTextRect.anchorMax = Vector2.one;
            gTextRect.offsetMin = new Vector2(24, 0);
            gTextRect.offsetMax = Vector2.zero;
            _guardianText = gTextObj.AddComponent<Text>();
            _guardianText.font = FontLoader.Regular;
            _guardianText.fontSize = 12;
            _guardianText.color = GuardianColor;
            _guardianText.alignment = TextAnchor.MiddleLeft;
            _guardianText.text = "- 暂无 -";
            
            // Troublemaker row
            var tRow = CreateChild("TroublemakerRow", selfRect);
            var tRowRect = tRow.GetComponent<RectTransform>();
            tRowRect.anchorMin = new Vector2(0, 0);
            tRowRect.anchorMax = new Vector2(1, 0.5f);
            tRowRect.offsetMin = new Vector2(4, 0);
            tRowRect.offsetMax = new Vector2(-4, 0);
            
            var tIconObj = CreateChild("Icon", tRowRect);
            var tIconRect = tIconObj.GetComponent<RectTransform>();
            tIconRect.anchorMin = new Vector2(0, 0.5f);
            tIconRect.anchorMax = new Vector2(0, 0.5f);
            tIconRect.pivot = new Vector2(0, 0.5f);
            tIconRect.anchoredPosition = Vector2.zero;
            tIconRect.sizeDelta = new Vector2(20, 20);
            _troublemakerIcon = tIconObj.AddComponent<Image>();
            _troublemakerIcon.sprite = IconLoader.FactionTroublemaker;
            _troublemakerIcon.preserveAspect = true;
            
            var tTextObj = CreateChild("Text", tRowRect);
            var tTextRect = tTextObj.GetComponent<RectTransform>();
            tTextRect.anchorMin = Vector2.zero;
            tTextRect.anchorMax = Vector2.one;
            tTextRect.offsetMin = new Vector2(24, 0);
            tTextRect.offsetMax = Vector2.zero;
            _troublemakerText = tTextObj.AddComponent<Text>();
            _troublemakerText.font = FontLoader.Regular;
            _troublemakerText.fontSize = 12;
            _troublemakerText.color = TroublemakerColor;
            _troublemakerText.alignment = TextAnchor.MiddleLeft;
            _troublemakerText.text = "- 暂无 -";
        }
        
        private GameObject CreateChild(string name, RectTransform parent)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.AddComponent<RectTransform>();
            return obj;
        }
        
        private void Update()
        {
            if (_leaderboard == null) return;
            
            _updateTimer += Time.deltaTime;
            if (_updateTimer >= UpdateInterval)
            {
                _updateTimer = 0f;
                RefreshDisplay();
            }
        }
        
        private void RefreshDisplay()
        {
            var gTop = _leaderboard.GetGuardianTop1();
            if (gTop != null && gTop.TotalScore > 0)
            {
                _guardianText.text = $"{TruncateName(gTop.UserName)} {gTop.TotalScore:N0}";
            }
            else
            {
                _guardianText.text = "- 暂无 -";
            }
            
            var tTop = _leaderboard.GetTroublemakerTop1();
            if (tTop != null && tTop.TotalScore > 0)
            {
                _troublemakerText.text = $"{TruncateName(tTop.UserName)} {tTop.TotalScore:N0}";
            }
            else
            {
                _troublemakerText.text = "- 暂无 -";
            }
        }
        
        private string TruncateName(string name, int maxLen = 8)
        {
            if (string.IsNullOrEmpty(name)) return "???";
            return name.Length > maxLen ? name.Substring(0, maxLen) + ".." : name;
        }
        
        public void Show() => gameObject.SetActive(true);
        public void Hide() => gameObject.SetActive(false);
    }
}
