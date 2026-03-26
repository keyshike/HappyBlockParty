namespace BlockParty.Infrastructure.Events
{
    /// <summary>
    /// 游戏事件类型枚举
    /// </summary>
    public enum GameEventType
    {
        // ========== 方块事件 ==========
        /// <summary>方块生成</summary>
        BlockSpawned,
        /// <summary>方块锁定</summary>
        BlockLocked,
        /// <summary>方块移动</summary>
        BlockMoved,
        /// <summary>方块旋转</summary>
        BlockRotated,
        /// <summary>方块硬降</summary>
        BlockHardDropped,
        
        // ========== 焦点事件 ==========
        /// <summary>焦点切换</summary>
        FocusSwitched,
        /// <summary>焦点队列更新</summary>
        FocusQueueUpdated,
        
        // ========== 消除事件 ==========
        /// <summary>行消除</summary>
        RowsCleared,
        /// <summary>连击更新</summary>
        ComboUpdated,
        /// <summary>连击中断</summary>
        ComboBroken,
        
        // ========== 得分事件 ==========
        /// <summary>得分更新</summary>
        ScoreUpdated,
        /// <summary>里程碑达成</summary>
        MilestoneReached,
        
        // ========== 游戏状态事件 ==========
        /// <summary>游戏开始</summary>
        GameStarted,
        /// <summary>游戏暂停</summary>
        GamePaused,
        /// <summary>游戏恢复</summary>
        GameResumed,
        /// <summary>游戏结束</summary>
        GameOver,
        /// <summary>高度更新</summary>
        HeightUpdated,
        
        // ========== 互动事件 ==========
        /// <summary>收到礼物</summary>
        GiftReceived,
        /// <summary>收到评论</summary>
        CommentReceived,
        /// <summary>收到点赞</summary>
        LikeReceived,
        /// <summary>派别变化</summary>
        FactionChanged,
        /// <summary>效果激活</summary>
        EffectActivated,
        /// <summary>效果结束</summary>
        EffectDeactivated,
        /// <summary>关键词触发</summary>
        KeywordTriggered,
        
        // ========== 难度事件 ==========
        /// <summary>难度阶段变化</summary>
        DifficultyStageChanged,
        /// <summary>参数更新</summary>
        ParametersUpdated,
        
        // ========== UI事件 ==========
        /// <summary>UI按钮点击</summary>
        UIButtonClicked,
        /// <summary>菜单打开</summary>
        MenuOpened,
        /// <summary>菜单关闭</summary>
        MenuClosed,
        
        // ========== 玩家事件 ==========
        /// <summary>玩家加入</summary>
        PlayerJoined,
        /// <summary>玩家离开</summary>
        PlayerLeft,
    }
}
