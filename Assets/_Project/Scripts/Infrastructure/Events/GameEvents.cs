using UnityEngine;

namespace BlockParty.Infrastructure.Events
{
    /// <summary>
    /// 游戏事件数据基类
    /// </summary>
    public abstract class GameEventData { }

    #region 方块事件数据
    
    /// <summary>
    /// 方块生成事件数据
    /// </summary>
    public class BlockSpawnedEventData : GameEventData
    {
        public int BlockId;
        public string ShapeId;
        public Vector2Int Position;
    }

    /// <summary>
    /// 方块锁定事件数据
    /// </summary>
    public class BlockLockedEventData : GameEventData
    {
        public int BlockId;
        public string ShapeId;
        public Vector2Int[] OccupiedCells;
        public int LockedRow; // 锁定时的最低行
    }

    /// <summary>
    /// 方块移动事件数据
    /// </summary>
    public class BlockMovedEventData : GameEventData
    {
        public int BlockId;
        public Vector2Int OldPosition;
        public Vector2Int NewPosition;
    }

    /// <summary>
    /// 方块旋转事件数据
    /// </summary>
    public class BlockRotatedEventData : GameEventData
    {
        public int BlockId;
        public int OldRotation;
        public int NewRotation;
    }
    
    #endregion

    #region 焦点事件数据
    
    /// <summary>
    /// 焦点切换事件数据
    /// </summary>
    public class FocusSwitchedEventData : GameEventData
    {
        public int OldFocusBlockId;
        public int NewFocusBlockId;
        public bool IsManualSwitch; // 是否手动切换(Tab)
    }
    
    #endregion

    #region 消除事件数据
    
    /// <summary>
    /// 行消除事件数据
    /// </summary>
    public class RowsClearedEventData : GameEventData
    {
        public int[] ClearedRows;
        public int[] CollapsedRows;
        public int RowCount;
        public int BaseScore;
    }

    /// <summary>
    /// 连击更新事件数据
    /// </summary>
    public class ComboUpdatedEventData : GameEventData
    {
        public int ComboCount;
        public float Multiplier;
        public int BonusScore;
    }
    
    #endregion

    #region 得分事件数据
    
    /// <summary>
    /// 得分更新事件数据
    /// </summary>
    public class ScoreUpdatedEventData : GameEventData
    {
        public int TotalScore;
        public int AddedScore;
        public string ScoreSource; // 来源（消除、连击、里程碑等）
    }

    /// <summary>
    /// 里程碑达成事件数据
    /// </summary>
    public class MilestoneReachedEventData : GameEventData
    {
        public int Height;
        public string MilestoneName;
        public int BonusScore;
    }
    
    #endregion

    #region 游戏状态事件数据
    
    /// <summary>
    /// 游戏结束事件数据
    /// </summary>
    public class GameOverEventData : GameEventData
    {
        public int FinalScore;
        public int MaxHeight;
        public float GameDuration;
        public int TotalRowsCleared;
        public int MaxCombo;
        public string FailureReason; // F1: 溢出, F2: 生成碰撞
    }

    /// <summary>
    /// 高度更新事件数据
    /// </summary>
    public class HeightUpdatedEventData : GameEventData
    {
        public int CurrentHeight;
        public int MaxHeight;
    }
    
    #endregion

    #region 互动事件数据
    
    /// <summary>
    /// 礼物接收事件数据
    /// </summary>
    public class GiftReceivedEventData : GameEventData
    {
        public string UserId;
        public string UserName;
        public string GiftId;
        public string GiftName;
        public int GiftLevel;       // 游戏内等级 1-7
        public int GiftValue;       // 抖币价值
        public int Count;           // 数量
        public string Faction;      // 派别
    }

    /// <summary>
    /// 评论接收事件数据
    /// </summary>
    public class CommentReceivedEventData : GameEventData
    {
        public string UserId;
        public string UserName;
        public string Content;
    }

    /// <summary>
    /// 点赞接收事件数据
    /// </summary>
    public class LikeReceivedEventData : GameEventData
    {
        public string UserId;
        public int LikeCount;
        public int TotalLikes;
    }

    /// <summary>
    /// 派别变化事件数据
    /// </summary>
    public class FactionChangedEventData : GameEventData
    {
        public int GuardianCount;
        public int TroublemakerCount;
        public string DominantFaction;
    }

    /// <summary>
    /// 效果激活事件数据
    /// </summary>
    public class EffectActivatedEventData : GameEventData
    {
        public string EffectId;
        public string EffectName;
        public string Faction;
        public float Duration;
        public string TriggerUser;
    }

    /// <summary>
    /// 效果结束事件数据
    /// </summary>
    public class EffectDeactivatedEventData : GameEventData
    {
        public string EffectId;
        public string EffectName;
    }
    
    #endregion

    #region 难度事件数据
    
    /// <summary>
    /// 难度阶段变化事件数据
    /// </summary>
    public class DifficultyStageChangedEventData : GameEventData
    {
        public int Stage;
        public float SpawnModifier;
        public float DropModifier;
    }

    /// <summary>
    /// 参数更新事件数据
    /// </summary>
    public class ParametersUpdatedEventData : GameEventData
    {
        public float CurrentTSpawn;
        public float CurrentTDrop;
        public string UpdateReason; // 难度递增、互动效果等
    }
    
    #endregion
}
