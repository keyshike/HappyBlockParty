using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using BlockParty.Core.Models.Player;

namespace BlockParty.Core.Views.Player
{
    /// <summary>
    /// 单个玩家头像UI组件
    /// 显示玩家头像、昵称、贡献值等信息
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class PlayerAvatarView : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Image _avatarImage;
        [SerializeField] private Text _nameText;
        [SerializeField] private Text _contribText;
        [SerializeField] private GameObject _vipBadge;
        [SerializeField] private RectTransform _throwEffectContainer;
        
        [Header("Settings")]
        [SerializeField] private float _throwEffectDuration = 0.5f;
        [SerializeField] private AnimationCurve _throwScaleCurve = AnimationCurve.EaseInOut(0, 1, 1, 1.2f);
        [SerializeField] private AnimationCurve _throwAlphaCurve = AnimationCurve.EaseInOut(0, 1, 1, 0);
        
        private PlayerAvatarData _playerData;
        private RectTransform _rectTransform;
        private CanvasGroup _canvasGroup;
        
        // 投掷动画状态
        private bool _isThrowing;
        private float _throwTimer;
        private Vector3 _originalScale;
        
        public PlayerAvatarData PlayerData => _playerData;
        
        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            _canvasGroup = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
            _originalScale = _rectTransform.localScale;
        }
        
        /// <summary>
        /// 初始化玩家头像视图
        /// </summary>
        public void Initialize(PlayerAvatarData playerData)
        {
            _playerData = playerData;
            RefreshDisplay();
        }
        
        /// <summary>
        /// 刷新显示内容
        /// </summary>
        public void RefreshDisplay()
        {
            if (_playerData == null) return;
            
            // 昵称（截断过长）
            string displayName = _playerData.DisplayName;
            if (displayName.Length > 8)
                displayName = displayName.Substring(0, 7) + "..";
            _nameText.text = displayName;
            
            // 贡献值
            _contribText.text = _playerData.Contribution.ToString();
            
            // VIP标识
            if (_vipBadge != null)
                _vipBadge.SetActive(_playerData.IsVIP);
            
            // 头像加载（TODO: 异步加载图片）
            LoadAvatar(_playerData.AvatarUrl);
        }
        
        /// <summary>
        /// 加载头像图片（占位实现）
        /// </summary>
        private void LoadAvatar(string url)
        {
            if (_avatarImage == null) return;
            
            // TODO: 实际项目中应使用 UnityWebRequest 或第三方库加载网络图片
            // 这里先用纯色占位
            _avatarImage.color = GetPlaceholderColor(_playerData.UserId);
        }
        
        /// <summary>
        /// 生成占位颜色（基于用户ID哈希）
        /// </summary>
        private Color GetPlaceholderColor(string userId)
        {
            int hash = userId.GetHashCode();
            float r = ((hash & 0xFF0000) >> 16) / 255f;
            float g = ((hash & 0x00FF00) >> 8) / 255f;
            float b = (hash & 0x0000FF) / 255f;
            return new Color(r, g, b, 1f);
        }
        
        /// <summary>
        /// 播放投掷动画（玩家送礼时调用）
        /// </summary>
        public void PlayThrowAnimation(System.Action onComplete = null)
        {
            if (_isThrowing) return;
            
            _isThrowing = true;
            _throwTimer = 0f;
            
            StartCoroutine(ThrowAnimationCoroutine(onComplete));
        }
        
        private IEnumerator ThrowAnimationCoroutine(System.Action onComplete)
        {
            while (_throwTimer < _throwEffectDuration)
            {
                _throwTimer += Time.deltaTime;
                float t = _throwTimer / _throwEffectDuration;
                
                // 缩放动画
                float scale = _throwScaleCurve.Evaluate(t);
                _rectTransform.localScale = _originalScale * scale;
                
                // 透明度动画
                float alpha = _throwAlphaCurve.Evaluate(t);
                _canvasGroup.alpha = alpha;
                
                yield return null;
            }
            
            // 恢复初始状态
            _rectTransform.localScale = _originalScale;
            _canvasGroup.alpha = 1f;
            _isThrowing = false;
            
            onComplete?.Invoke();
        }
        
        /// <summary>
        /// 播放进入动画（首次显示时）
        /// </summary>
        public void PlayEnterAnimation()
        {
            _rectTransform.localScale = Vector3.zero;
            StartCoroutine(ScaleAnimation(Vector3.zero, _originalScale, 0.3f, null));
        }
        
        /// <summary>
        /// 播放离开动画
        /// </summary>
        public void PlayExitAnimation(System.Action onComplete = null)
        {
            StartCoroutine(ScaleAnimation(_rectTransform.localScale, Vector3.zero, 0.2f, onComplete));
        }
        
        /// <summary>
        /// 高亮显示（玩家活跃时）
        /// </summary>
        public void Highlight(float duration = 1f)
        {
            if (_avatarImage == null) return;
            StartCoroutine(HighlightCoroutine(duration));
        }
        
        private IEnumerator ScaleAnimation(Vector3 from, Vector3 to, float duration, System.Action onComplete)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                // easeOutBack 近似
                float overshoot = 1.70158f;
                float t1 = t - 1f;
                float ease = t1 * t1 * ((overshoot + 1f) * t1 + overshoot) + 1f;
                _rectTransform.localScale = Vector3.LerpUnclamped(from, to, ease);
                yield return null;
            }
            _rectTransform.localScale = to;
            onComplete?.Invoke();
        }
        
        private IEnumerator HighlightCoroutine(float duration)
        {
            var originalColor = _avatarImage.color;
            _avatarImage.color = Color.yellow;
            yield return new WaitForSeconds(duration);
            if (_avatarImage != null)
                _avatarImage.color = originalColor;
        }
        
        private void OnDestroy()
        {
            StopAllCoroutines();
        }
    }
}