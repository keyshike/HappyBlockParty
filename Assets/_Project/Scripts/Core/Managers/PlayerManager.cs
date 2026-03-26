using System;
using System.Collections.Generic;
using UnityEngine;
using BlockParty.Infrastructure.Events;
using BlockParty.Core.Models.Player;  // 添加引用

namespace BlockParty.Core.Managers
{
    /// <summary>
    /// 玩家管理器
    /// 管理直播间所有观众的头像数据，包括进出场、活跃度、贡献值等
    /// </summary>
    public class PlayerManager
    {
        // 左右侧最大显示人数（超过则只保留活跃玩家）
        private const int MAX_PLAYERS_PER_SIDE = 10;
        
        // 不活跃超时时间（秒）
        private const float INACTIVE_TIMEOUT = 300f; // 5分钟
        
        private readonly Dictionary<string, PlayerAvatarData> _players = new();
        private readonly List<PlayerAvatarData> _leftPlayers = new();
        private readonly List<PlayerAvatarData> _rightPlayers = new();
        
        private readonly EventDispatcher _events;
        private int _nextSlotId = 0;
        
        /// <summary>左侧玩家列表（只读）</summary>
        public IReadOnlyList<PlayerAvatarData> LeftPlayers => _leftPlayers;
        
        /// <summary>右侧玩家列表（只读）</summary>
        public IReadOnlyList<PlayerAvatarData> RightPlayers => _rightPlayers;
        
        /// <summary>总玩家数</summary>
        public int TotalPlayerCount => _players.Count;
        
        /// <summary>玩家加入事件</summary>
        public event Action<PlayerAvatarData> OnPlayerJoined;
        
        /// <summary>玩家离开事件</summary>
        public event Action<PlayerAvatarData> OnPlayerLeft;
        
        /// <summary>玩家活跃事件（送礼/评论时触发）</summary>
        public event Action<PlayerAvatarData> OnPlayerActive;
        
        public PlayerManager()
        {
            _events = EventDispatcher.Instance;
        }
        
        /// <summary>
        /// 玩家进入直播间
        /// </summary>
        public PlayerAvatarData AddPlayer(string userId, string displayName, string avatarUrl)
        {
            if (_players.ContainsKey(userId))
            {
                // 玩家已存在，刷新信息
                var existing = _players[userId];
                existing.DisplayName = displayName;
                existing.AvatarUrl = avatarUrl;
                existing.Touch();
                OnPlayerActive?.Invoke(existing);
                return existing;
            }
            
            // 分配侧边（简单轮询）
            Side side = (_nextSlotId % 2 == 0) ? Side.Left : Side.Right;
            _nextSlotId++;
            
            // 分配槽位索引
            int slotIndex = GetNextAvailableSlot(side);
            
            var player = new PlayerAvatarData(userId, displayName, avatarUrl, side, slotIndex);
            _players[userId] = player;
            
            // 加入对应列表
            if (side == Side.Left)
                _leftPlayers.Add(player);
            else
                _rightPlayers.Add(player);
            
            Debug.Log($"[PlayerManager] Player joined: {player}");
            OnPlayerJoined?.Invoke(player);
            
            // 发布事件
            _events.Publish(GameEventType.PlayerJoined);
            
            return player;
        }
        
        /// <summary>
        /// 玩家离开直播间
        /// </summary>
        public void RemovePlayer(string userId)
        {
            if (!_players.TryGetValue(userId, out var player))
                return;
            
            _players.Remove(userId);
            
            if (player.Side == Side.Left)
                _leftPlayers.Remove(player);
            else
                _rightPlayers.Remove(player);
            
            Debug.Log($"[PlayerManager] Player left: {player}");
            OnPlayerLeft?.Invoke(player);
            
            _events.Publish(GameEventType.PlayerLeft);
        }
        
        /// <summary>
        /// 获取玩家数据（不存在则返回null）
        /// </summary>
        public PlayerAvatarData GetPlayer(string userId)
        {
            return _players.GetValueOrDefault(userId);
        }
        
        /// <summary>
        /// 玩家活跃（送礼/评论时调用）
        /// </summary>
        public void MarkPlayerActive(string userId, int contribution = 0)
        {
            var player = GetPlayer(userId);
            if (player == null) return;
            
            player.Touch();
            if (contribution > 0)
                player.AddContribution(contribution);
            
            OnPlayerActive?.Invoke(player);
        }
        
        /// <summary>
        /// 获取下一个可用槽位索引
        /// </summary>
        private int GetNextAvailableSlot(Side side)
        {
            var list = side == Side.Left ? _leftPlayers : _rightPlayers;
            
            // 如果未达到上限，直接分配新索引
            if (list.Count < MAX_PLAYERS_PER_SIDE)
                return list.Count;
            
            // 达到上限，寻找最不活跃的玩家替换
            PlayerAvatarData oldest = null;
            float oldestTime = float.MaxValue;
            
            foreach (var p in list)
            {
                if (p.LastActiveTime < oldestTime)
                {
                    oldest = p;
                    oldestTime = p.LastActiveTime;
                }
            }
            
            if (oldest != null)
            {
                // 移除最老的玩家
                RemovePlayer(oldest.UserId);
                return oldest.SlotIndex; // 复用其槽位
            }
            
            return list.Count; // fallback
        }
        
        /// <summary>
        /// 每帧更新（清理超时不活跃玩家）
        /// </summary>
        public void Update(float deltaTime)
        {
            float now = Time.time;
            var toRemove = new List<string>();
            
            foreach (var kvp in _players)
            {
                if (now - kvp.Value.LastActiveTime > INACTIVE_TIMEOUT)
                {
                    toRemove.Add(kvp.Key);
                }
            }
            
            foreach (var userId in toRemove)
            {
                RemovePlayer(userId);
            }
        }
        
        /// <summary>
        /// 清空所有玩家
        /// </summary>
        public void Clear()
        {
            var userIds = new List<string>(_players.Keys);
            foreach (var userId in userIds)
            {
                RemovePlayer(userId);
            }
            
            _players.Clear();
            _leftPlayers.Clear();
            _rightPlayers.Clear();
            _nextSlotId = 0;
        }
        
        /// <summary>
        /// 获取指定侧的玩家列表副本（按槽位排序）
        /// </summary>
        public List<PlayerAvatarData> GetSortedPlayers(Side side)
        {
            var list = side == Side.Left ? new List<PlayerAvatarData>(_leftPlayers) : new List<PlayerAvatarData>(_rightPlayers);
            list.Sort((a, b) => a.SlotIndex.CompareTo(b.SlotIndex));
            return list;
        }
    }
}