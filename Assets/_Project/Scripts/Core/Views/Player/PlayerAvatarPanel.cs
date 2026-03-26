using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using BlockParty.Core.Models.Player;
using BlockParty.Core.Managers;

namespace BlockParty.Core.Views.Player
{
    /// <summary>
    /// 玩家头像面板（左/右侧容器）
    /// 管理该侧所有玩家头像的布局和显示
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class PlayerAvatarPanel : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform _avatarContainer;
        [SerializeField] private GameObject _avatarPrefab;
        [SerializeField] private VerticalLayoutGroup _layoutGroup;
        
        [Header("Settings")]
        [SerializeField] private Side _side = Side.Left;
        [SerializeField] private float _spacing = 10f;
        [SerializeField] private Vector2 _avatarSize = new Vector2(60, 80);
        
        private PlayerManager _playerManager;
        private readonly Dictionary<string, PlayerAvatarView> _avatarViews = new();
        private RectTransform _rectTransform;
        
        public Side Side => _side;
        
        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            
            if (_layoutGroup == null)
                _layoutGroup = GetComponent<VerticalLayoutGroup>();
            
            if (_layoutGroup == null)
            {
                _layoutGroup = gameObject.AddComponent<VerticalLayoutGroup>();
                _layoutGroup.childAlignment = TextAnchor.UpperCenter;
                _layoutGroup.spacing = _spacing;
                _layoutGroup.childForceExpandWidth = false;
                _layoutGroup.childForceExpandHeight = false;
                _layoutGroup.childControlWidth = false;
                _layoutGroup.childControlHeight = false;
            }
            
            if (_avatarContainer == null)
                _avatarContainer = transform;
        }
        
        /// <summary>
        /// 初始化面板
        /// </summary>
        public void Initialize(PlayerManager playerManager)
        {
            _playerManager = playerManager;
            
            // 注册事件监听
            _playerManager.OnPlayerJoined += OnPlayerJoined;
            _playerManager.OnPlayerLeft += OnPlayerLeft;
            _playerManager.OnPlayerActive += OnPlayerActive;
            
            // 初始填充现有玩家
            RefreshAllPlayers();
        }
        
        /// <summary>
        /// 玩家加入回调
        /// </summary>
        private void OnPlayerJoined(PlayerAvatarData player)
        {
            if (player.Side != _side) return;
            
            CreateAvatarView(player);
        }
        
        /// <summary>
        /// 玩家离开回调
        /// </summary>
        private void OnPlayerLeft(PlayerAvatarData player)
        {
            if (player.Side != _side) return;
            
            RemoveAvatarView(player.UserId);
        }
        
        /// <summary>
        /// 玩家活跃回调
        /// </summary>
        private void OnPlayerActive(PlayerAvatarData player)
        {
            if (player.Side != _side) return;
            
            if (_avatarViews.TryGetValue(player.UserId, out var view))
            {
                view.RefreshDisplay();
                view.Highlight();
            }
        }
        
        /// <summary>
        /// 创建头像视图
        /// </summary>
        private void CreateAvatarView(PlayerAvatarData player)
        {
            if (_avatarPrefab == null)
            {
                Debug.LogError("[PlayerAvatarPanel] Avatar prefab not assigned!");
                return;
            }
            
            var avatarObj = Instantiate(_avatarPrefab, _avatarContainer);
            var avatarView = avatarObj.GetComponent<PlayerAvatarView>();
            
            if (avatarView == null)
            {
                avatarView = avatarObj.AddComponent<PlayerAvatarView>();
                Debug.LogWarning("[PlayerAvatarPanel] PlayerAvatarView component added dynamically");
            }
            
            // 设置尺寸
            var rt = avatarObj.GetComponent<RectTransform>();
            if (rt != null)
                rt.sizeDelta = _avatarSize;
            
            avatarView.Initialize(player);
            avatarView.PlayEnterAnimation();
            
            _avatarViews[player.UserId] = avatarView;
        }
        
        /// <summary>
        /// 移除头像视图
        /// </summary>
        private void RemoveAvatarView(string userId)
        {
            if (_avatarViews.TryGetValue(userId, out var view))
            {
                view.PlayExitAnimation(() =>
                {
                    if (view != null && view.gameObject != null)
                        Destroy(view.gameObject);
                });
                
                _avatarViews.Remove(userId);
            }
        }
        
        /// <summary>
        /// 刷新所有玩家显示（重新排序）
        /// </summary>
        public void RefreshAllPlayers()
        {
            // 清除现有视图
            foreach (var view in _avatarViews.Values)
            {
                if (view != null && view.gameObject != null)
                    Destroy(view.gameObject);
            }
            _avatarViews.Clear();
            
            // 重新创建
            var players = _playerManager.GetSortedPlayers(_side);
            foreach (var player in players)
            {
                CreateAvatarView(player);
            }
        }
        
        /// <summary>
        /// 获取指定玩家的头像视图
        /// </summary>
        public PlayerAvatarView GetAvatarView(string userId)
        {
            _avatarViews.TryGetValue(userId, out var view);
            return view;
        }
        
        /// <summary>
        /// 播放指定玩家的投掷动画
        /// </summary>
        public void PlayThrowAnimation(string userId, System.Action onComplete = null)
        {
            var view = GetAvatarView(userId);
            if (view != null)
                view.PlayThrowAnimation(onComplete);
        }
        
        /// <summary>
        /// 设置面板位置（相对于屏幕边缘的距离）
        /// </summary>
        public void SetPanelPosition(float distanceFromEdge)
        {
            var anchorMin = _side == Side.Left ? Vector2.zero : Vector2.one;
            var anchorMax = _side == Side.Left ? Vector2.zero : Vector2.one;
            var pivot = _side == Side.Left ? Vector2.zero : Vector2.one;
            
            _rectTransform.anchorMin = anchorMin;
            _rectTransform.anchorMax = anchorMax;
            _rectTransform.pivot = pivot;
            
            float xPos = _side == Side.Left ? distanceFromEdge : -distanceFromEdge;
            _rectTransform.anchoredPosition = new Vector2(xPos, 0);
        }
        
        private void OnDestroy()
        {
            if (_playerManager != null)
            {
                _playerManager.OnPlayerJoined -= OnPlayerJoined;
                _playerManager.OnPlayerLeft -= OnPlayerLeft;
                _playerManager.OnPlayerActive -= OnPlayerActive;
            }
        }
    }
}