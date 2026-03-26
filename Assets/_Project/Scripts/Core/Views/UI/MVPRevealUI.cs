using System;
using UnityEngine;
using UnityEngine.UI;
using BlockParty.Core.Systems.Leaderboard;

namespace BlockParty.Core.Views.UI
{
    /// <summary>
    /// MVP 揭晓动画
    /// 游戏结束时短暂展示本局 MVP
    /// </summary>
    public class MVPRevealUI : MonoBehaviour
    {
        private LeaderboardManager _leaderboard;
        private CanvasGroup _canvasGroup;
        
        private RectTransform _contentRoot;
        private Text _titleText;
        private Text _nameText;
        private Text _scoreText;
        private Text _factionText;
        private Image _factionIcon;
        private Image _glowEffect;
        
        // 动画状态
        private enum State { Hidden, FadeIn, Display, FadeOut }
        private State _state = State.Hidden;
        private float _timer;
        
        private const float FadeInDuration = 0.5f;
        private const float DisplayDuration = 2.5f;
        private const float FadeOutDuration = 0.3f;
        
        // 回调
        public event Action OnRevealComplete;
        
        // Colors
        private static readonly Color GuardianColor = new Color(0f, 0.83f, 1f);
        private static readonly Color TroublemakerColor = new Color(1f, 0.2f, 0.4f);
        private static readonly Color GoldColor = new Color(1f, 0.85f, 0.2f);
        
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
            // Self rect - 屏幕中央
            var selfRect = GetComponent<RectTransform>();
            if (selfRect == null)
                selfRect = gameObject.AddComponent<RectTransform>();
            selfRect.anchorMin = Vector2.zero;
            selfRect.anchorMax = Vector2.one;
            selfRect.offsetMin = Vector2.zero;
            selfRect.offsetMax = Vector2.zero;
            
            // 半透明背景
            var bgImg = gameObject.AddComponent<Image>();
            bgImg.color = new Color(0, 0, 0, 0.8f);
            
            // 内容容器
            var contentObj = new GameObject("Content");
            contentObj.transform.SetParent(transform, false);
            _contentRoot = contentObj.AddComponent<RectTransform>();
            _contentRoot.anchorMin = new Vector2(0.25f, 0.3f);
            _contentRoot.anchorMax = new Vector2(0.75f, 0.7f);
            _contentRoot.offsetMin = Vector2.zero;
            _contentRoot.offsetMax = Vector2.zero;
            
            // 发光效果背景
            var glowObj = new GameObject("Glow");
            glowObj.transform.SetParent(_contentRoot, false);
            var glowRect = glowObj.AddComponent<RectTransform>();
            glowRect.anchorMin = Vector2.zero;
            glowRect.anchorMax = Vector2.one;
            glowRect.offsetMin = new Vector2(-30, -30);
            glowRect.offsetMax = new Vector2(30, 30);
            _glowEffect = glowObj.AddComponent<Image>();
            _glowEffect.color = new Color(1f, 0.85f, 0.2f, 0.3f);
            
            // 主面板背景
            var panelObj = new GameObject("Panel");
            panelObj.transform.SetParent(_contentRoot, false);
            var panelRect = panelObj.AddComponent<RectTransform>();
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
            var panelBg = panelObj.AddComponent<Image>();
            panelBg.color = new Color(0.02f, 0.02f, 0.08f, 0.95f);
            
            // 标题
            var titleObj = new GameObject("Title");
            titleObj.transform.SetParent(panelRect, false);
            var titleRect = titleObj.AddComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0, 0.75f);
            titleRect.anchorMax = new Vector2(1, 0.95f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;
            _titleText = titleObj.AddComponent<Text>();
            _titleText.font = FontLoader.Title;
            _titleText.fontSize = 32;
            _titleText.color = GoldColor;
            _titleText.alignment = TextAnchor.MiddleCenter;
            _titleText.text = "本局 MVP";
            
            // 阵营图标
            var iconObj = new GameObject("FactionIcon");
            iconObj.transform.SetParent(panelRect, false);
            var iconRect = iconObj.AddComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.5f, 0.45f);
            iconRect.anchorMax = new Vector2(0.5f, 0.45f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = new Vector2(80, 80);
            _factionIcon = iconObj.AddComponent<Image>();
            _factionIcon.preserveAspect = true;
            
            // 名字
            var nameObj = new GameObject("Name");
            nameObj.transform.SetParent(panelRect, false);
            var nameRect = nameObj.AddComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0, 0.2f);
            nameRect.anchorMax = new Vector2(1, 0.4f);
            nameRect.offsetMin = Vector2.zero;
            nameRect.offsetMax = Vector2.zero;
            _nameText = nameObj.AddComponent<Text>();
            _nameText.font = FontLoader.Bold;
            _nameText.fontSize = 28;
            _nameText.color = Color.white;
            _nameText.alignment = TextAnchor.MiddleCenter;
            
            // 分数
            var scoreObj = new GameObject("Score");
            scoreObj.transform.SetParent(panelRect, false);
            var scoreRect = scoreObj.AddComponent<RectTransform>();
            scoreRect.anchorMin = new Vector2(0, 0.02f);
            scoreRect.anchorMax = new Vector2(1, 0.2f);
            scoreRect.offsetMin = Vector2.zero;
            scoreRect.offsetMax = Vector2.zero;
            _scoreText = scoreObj.AddComponent<Text>();
            _scoreText.font = FontLoader.Bold;
            _scoreText.fontSize = 36;
            _scoreText.color = GoldColor;
            _scoreText.alignment = TextAnchor.MiddleCenter;
        }
        
        private void Update()
        {
            if (_state == State.Hidden) return;
            
            _timer += Time.deltaTime;
            
            switch (_state)
            {
                case State.FadeIn:
                    float fadeInProgress = _timer / FadeInDuration;
                    _canvasGroup.alpha = Mathf.Clamp01(fadeInProgress);
                    _contentRoot.localScale = Vector3.Lerp(Vector3.one * 0.8f, Vector3.one, fadeInProgress);
                    if (_timer >= FadeInDuration)
                    {
                        _state = State.Display;
                        _timer = 0;
                    }
                    break;
                    
                case State.Display:
                    // 呼吸发光效果
                    float pulse = 0.3f + Mathf.Sin(_timer * 3f) * 0.15f;
                    _glowEffect.color = new Color(1f, 0.85f, 0.2f, pulse);
                    if (_timer >= DisplayDuration)
                    {
                        _state = State.FadeOut;
                        _timer = 0;
                    }
                    break;
                    
                case State.FadeOut:
                    _canvasGroup.alpha = 1f - (_timer / FadeOutDuration);
                    if (_timer >= FadeOutDuration)
                    {
                        _state = State.Hidden;
                        gameObject.SetActive(false);
                        OnRevealComplete?.Invoke();
                    }
                    break;
            }
        }
        
        /// <summary>
        /// 播放 MVP 揭晓动画
        /// </summary>
        public void PlayReveal()
        {
            var mvp = _leaderboard?.GetMVP();
            if (mvp == null || mvp.TotalScore <= 0)
            {
                // 没有 MVP，直接完成
                OnRevealComplete?.Invoke();
                return;
            }
            
            // 设置数据
            _nameText.text = mvp.UserName;
            _scoreText.text = mvp.TotalScore.ToString("N0");
            
            bool isGuardian = mvp.Faction == "Guardian";
            _factionIcon.sprite = isGuardian ? IconLoader.FactionGuardian : IconLoader.FactionTroublemaker;
            _nameText.color = isGuardian ? GuardianColor : TroublemakerColor;
            
            // 开始动画
            gameObject.SetActive(true);
            _state = State.FadeIn;
            _timer = 0;
            _canvasGroup.alpha = 0;
            _contentRoot.localScale = Vector3.one * 0.8f;
        }
        
        /// <summary>
        /// 跳过动画
        /// </summary>
        public void Skip()
        {
            if (_state != State.Hidden)
            {
                _state = State.Hidden;
                gameObject.SetActive(false);
                OnRevealComplete?.Invoke();
            }
        }
        
        public bool IsPlaying => _state != State.Hidden;
    }
}
