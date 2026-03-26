using System;
using UnityEngine;

namespace BlockParty.Configuration
{
    /// <summary>
    /// 游戏主配置
    /// 包含所有可配置参数
    /// </summary>
    [Serializable]
    public class GameConfig
    {
        public GridConfig Grid = new();
        public BlockGenerationConfig BlockGeneration = new();
        public ScoreConfig Score = new();
        public DifficultyConfig Difficulty = new();
        public CommentConfig Comment = new();
        public GiftConfig Gift = new();
        public AISkillConfig AISkill = new();
        public LikeConfig Like = new();

        /// <summary>
        /// 从JSON字符串加载配置
        /// </summary>
        public static GameConfig LoadFromJson(string json)
        {
            try
            {
                return JsonUtility.FromJson<GameConfig>(json);
            }
            catch (Exception e)
            {
                Debug.LogError($"[GameConfig] Failed to load from JSON: {e.Message}");
                return new GameConfig();
            }
        }

        /// <summary>
        /// 转换为JSON字符串
        /// </summary>
        public string ToJson(bool prettyPrint = true)
        {
            return JsonUtility.ToJson(this, prettyPrint);
        }

        /// <summary>
        /// 获取默认配置
        /// </summary>
        public static GameConfig GetDefault()
        {
            return new GameConfig();
        }
    }

    #region 网格与场景配置

    /// <summary>
    /// 网格配置 (对应GDD 2.1节)
    /// </summary>
    [Serializable]
    public class GridConfig
    {
        [Header("网格尺寸")]
        [Tooltip("网格宽度（列数）")]
        public int Width = 20;
        
        [Tooltip("网格高度（行数）- 极限里程碑")]
        public int Height = 1000;
        
        [Tooltip("可视行数")]
        public int VisibleRows = 80;
        
        [Tooltip("顶部缓冲区行数（溢出判定）")]
        public int BufferRows = 5;
        
        [Tooltip("单元格大小（像素）")]
        public int CellSize = 32;

        [Header("摄像机")]
        [Tooltip("摄像机平滑移动速度（层/秒）")]
        public float CameraSmoothSpeed = 5f;
    }

    #endregion

    #region 方块生成配置

    /// <summary>
    /// 方块生成与下落配置 (对应GDD 2.2节)
    /// </summary>
    [Serializable]
    public class BlockGenerationConfig
    {
        [Header("生成间隔")]
        [Tooltip("默认生成间隔（秒）")]
        public float TSpawnDefault = 3f;
        
        [Tooltip("生成间隔硬下限（秒）")]
        public float TSpawnMin = 0.1f;
        
        [Tooltip("生成间隔硬上限（秒）")]
        public float TSpawnMax = 10f;

        [Header("下落速度")]
        [Tooltip("默认下落间隔（秒/层）")]
        public float TDropDefault = 0.5f;
        
        [Tooltip("下落间隔硬下限（秒/层）")]
        public float TDropMin = 0.1f;
        
        [Tooltip("下落间隔硬上限（秒/层）")]
        public float TDropMax = 2f;

        [Header("方块数量")]
        [Tooltip("同屏下落方块上限")]
        public int MaxActiveBlocks = 5;

        [Header("其他")]
        [Tooltip("软降加速倍率")]
        public float SoftDropMultiplier = 5f;
        
        [Tooltip("方块触底到锁定的延迟（秒）")]
        public float LockDelay = 0.5f;
        
        [Tooltip("生成位置在可视区域顶部外的行数")]
        public int SpawnOffsetY = 3;
    }

    #endregion

    #region 得分配置

    /// <summary>
    /// 得分配置 (对应GDD 4节)
    /// </summary>
    [Serializable]
    public class ScoreConfig
    {
        [Header("基础消除分数")]
        [Tooltip("单行消除")]
        public int ScoreSingle = 100;
        
        [Tooltip("双行消除")]
        public int ScoreDouble = 300;
        
        [Tooltip("三行消除")]
        public int ScoreTriple = 500;
        
        [Tooltip("四行消除（俄罗斯方块）")]
        public int ScoreTetris = 800;

        [Header("连击系统")]
        [Tooltip("连击倍率序列")]
        public float[] ComboMultipliers = { 1.0f, 1.2f, 1.5f, 1.8f, 2.0f, 2.5f };
        
        [Tooltip("连击额外奖励序列")]
        public int[] ComboBonuses = { 0, 50, 100, 150, 200, 300 };

        [Header("里程碑奖励")]
        public MilestoneConfig[] Milestones = {
            new() { Height = 100, Score = 1000, Title = "初出茅庐" },
            new() { Height = 250, Score = 3000, Title = "小有所成" },
            new() { Height = 500, Score = 8000, Title = "登堂入室" },
            new() { Height = 750, Score = 15000, Title = "炉火纯青" },
            new() { Height = 900, Score = 25000, Title = "登峰造极" },
            new() { Height = 1000, Score = 50000, Title = "传奇大师" }
        };

        public int GetBaseScore(int rowCount)
        {
            return rowCount switch
            {
                1 => ScoreSingle,
                2 => ScoreDouble,
                3 => ScoreTriple,
                4 => ScoreTetris,
                _ => rowCount > 4 ? ScoreTetris + (rowCount - 4) * 200 : 0
            };
        }

        public float GetComboMultiplier(int comboCount)
        {
            int index = Mathf.Clamp(comboCount - 1, 0, ComboMultipliers.Length - 1);
            return ComboMultipliers[index];
        }

        public int GetComboBonus(int comboCount)
        {
            int index = Mathf.Clamp(comboCount - 1, 0, ComboBonuses.Length - 1);
            return ComboBonuses[index];
        }
    }

    [Serializable]
    public class MilestoneConfig
    {
        public int Height;
        public int Score;
        public string Title;
    }

    #endregion

    #region 难度配置

    /// <summary>
    /// 难度递增配置 (对应GDD 2.2.4节)
    /// </summary>
    [Serializable]
    public class DifficultyConfig
    {
        [Tooltip("难度递增间隔（秒）")]
        public float DifficultyInterval = 120f;

        [Tooltip("各阶段生成间隔调整比例")]
        public float[] StageSpawnModifiers = { 0f, -0.1f, -0.2f, -0.3f, -0.4f };
        
        [Tooltip("各阶段下落速度调整比例")]
        public float[] StageDropModifiers = { 0f, -0.1f, -0.15f, -0.2f, -0.25f };

        public int GetStage(float gameTime)
        {
            int stage = Mathf.FloorToInt(gameTime / DifficultyInterval);
            return Mathf.Clamp(stage, 0, StageSpawnModifiers.Length - 1);
        }

        public float GetSpawnModifier(int stage)
        {
            return StageSpawnModifiers[Mathf.Clamp(stage, 0, StageSpawnModifiers.Length - 1)];
        }

        public float GetDropModifier(int stage)
        {
            return StageDropModifiers[Mathf.Clamp(stage, 0, StageDropModifiers.Length - 1)];
        }
    }

    #endregion

    #region 评论互动配置

    /// <summary>
    /// 评论互动配置
    /// 观众发送评论 → 生成对应形状的方块（1消耐久）
    /// </summary>
    [Serializable]
    public class CommentConfig
    {
        [Header("方块生成")]
        [Tooltip("评论生成方块的耐久度")]
        public int BlockDurability = 1;

        [Header("频率限制")]
        [Tooltip("同一用户评论冷却时间（秒）")]
        public float PerUserCooldown = 5f;

        [Tooltip("全局每秒最大触发次数")]
        public int GlobalMaxTriggersPerSecond = 3;

        [Header("形状关键词映射")]
        [Tooltip("评论内容 → 方块形状的映射")]
        public CommentShapeMapping[] ShapeMappings = {
            new() { Keyword = "I", ShapeId = "I" },
            new() { Keyword = "L", ShapeId = "L" },
            new() { Keyword = "J", ShapeId = "J" },
            new() { Keyword = "S", ShapeId = "S" },
            new() { Keyword = "Z", ShapeId = "Z" },
            new() { Keyword = "T", ShapeId = "T" },
            new() { Keyword = "O", ShapeId = "O" }
        };

        /// <summary>
        /// 根据评论内容获取方块形状ID
        /// </summary>
        public string GetShapeIdByComment(string comment)
        {
            if (string.IsNullOrEmpty(comment)) return null;
            var upper = comment.Trim().ToUpper();
            foreach (var mapping in ShapeMappings)
            {
                if (upper == mapping.Keyword.ToUpper())
                    return mapping.ShapeId;
            }
            return null;
        }
    }

    [Serializable]
    public class CommentShapeMapping
    {
        public string Keyword;
        public string ShapeId;
    }

    #endregion

    #region 礼物互动配置

    /// <summary>
    /// 礼物互动配置
    /// LV1-3: 消方块（一次性生成带耐久的方块）
    /// LV4-8: 垃圾行（持续生成带耐久的垃圾行）
    /// </summary>
    [Serializable]
    public class GiftConfig
    {
        [Header("礼物等级定义")]
        public GiftLevelDef[] Levels = {
            // LV1-3: 2消方块（需消除2次才能清除）
            new() { Level = 1, EffectType = GiftEffectType.DurableBlocks,
                     BlockCount = 1, BlockDurability = 2 },
            new() { Level = 2, EffectType = GiftEffectType.DurableBlocks,
                     BlockCount = 10, BlockDurability = 2 },
            new() { Level = 3, EffectType = GiftEffectType.DurableBlocks,
                     BlockCount = 20, BlockDurability = 2 },
            // LV4-8: 垃圾行
            new() { Level = 4, EffectType = GiftEffectType.TimedGarbageRows,
                     GarbageDurability = 1, GarbageRowsPerSecond = 1f, GarbageDuration = 5f, HolesPerRow = 1 },
            new() { Level = 5, EffectType = GiftEffectType.TimedGarbageRows,
                     GarbageDurability = 1, GarbageRowsPerSecond = 2f, GarbageDuration = 5f, HolesPerRow = 1 },
            new() { Level = 6, EffectType = GiftEffectType.TimedGarbageRows,
                     GarbageDurability = 1, GarbageRowsPerSecond = 2f, GarbageDuration = 10f, HolesPerRow = 1 },
            new() { Level = 7, EffectType = GiftEffectType.TimedGarbageRows,
                     GarbageDurability = 2, GarbageRowsPerSecond = 2f, GarbageDuration = 10f, HolesPerRow = 1 },
            new() { Level = 8, EffectType = GiftEffectType.TimedGarbageRows,
                     GarbageDurability = 4, GarbageRowsPerSecond = 2f, GarbageDuration = 10f, HolesPerRow = 1 }
        };

        [Header("礼物ID映射（对应平台 SecGiftId）")]
        public GiftIdMapping[] GiftMappings = {
            new() { Level = 1, GiftId = "", DisplayName = "小星星" },
            new() { Level = 2, GiftId = "", DisplayName = "玫瑰花" },
            new() { Level = 3, GiftId = "", DisplayName = "加速火箭" },
            new() { Level = 4, GiftId = "", DisplayName = "守护炸弹" },
            new() { Level = 5, GiftId = "", DisplayName = "超级礼花" },
            new() { Level = 6, GiftId = "", DisplayName = "传奇宝箱" },
            new() { Level = 7, GiftId = "", DisplayName = "至尊王冠" },
            new() { Level = 8, GiftId = "", DisplayName = "终极大招" }
        };

        /// <summary>
        /// 根据礼物ID获取等级
        /// </summary>
        public int GetLevelByGiftId(string giftId)
        {
            if (string.IsNullOrEmpty(giftId)) return 0;
            foreach (var mapping in GiftMappings)
            {
                if (mapping.GiftId == giftId)
                    return mapping.Level;
            }
            return 0;
        }

        /// <summary>
        /// 获取指定等级的配置
        /// </summary>
        public GiftLevelDef GetLevelDef(int level)
        {
            foreach (var def in Levels)
            {
                if (def.Level == level)
                    return def;
            }
            return null;
        }
    }

    public enum GiftEffectType
    {
        DurableBlocks,
        TimedGarbageRows
    }

    [Serializable]
    public class GiftLevelDef
    {
        [Tooltip("礼物等级 1-8")]
        public int Level;

        [Tooltip("效果类型")]
        public GiftEffectType EffectType;

        [Header("消方块参数（EffectType = DurableBlocks）")]
        [Tooltip("生成方块数量")]
        public int BlockCount;
        [Tooltip("方块耐久度")]
        public int BlockDurability;

        [Header("垃圾行参数（EffectType = TimedGarbageRows）")]
        [Tooltip("垃圾行格子耐久度")]
        public int GarbageDurability;
        [Tooltip("每秒生成垃圾行数")]
        public float GarbageRowsPerSecond;
        [Tooltip("持续时间（秒）")]
        public float GarbageDuration;
        [Tooltip("每行空洞数")]
        public int HolesPerRow = 1;
    }

    [Serializable]
    public class GiftIdMapping
    {
        [Tooltip("游戏效果等级 1-8")]
        public int Level;

        [Tooltip("平台配置的礼物 SecGiftId（上线前填入）")]
        public string GiftId;

        [Tooltip("礼物显示名称")]
        public string DisplayName;
    }

    #endregion

    #region AI技能配置

    /// <summary>
    /// AI自动释放技能配置
    /// 基于消行数触发的自平衡反馈循环
    /// 
    /// 性能瓶颈说明：
    /// AI 处理一个方块仅需 ~0.2秒（思考+旋转+横移+硬降），
    /// 而方块生成间隔默认 3.0秒，因此 AI 大部分时间在等方块。
    /// 进化/终极的 SpawnReduction 参数才是真正影响消行速率的核心参数，
    /// SpeedBoost 对实际消行速率影响很小。
    /// 
    /// 消行速率参考（Stage0，默认生成间隔 3.0s）：
    ///   正常态:                 ~0.5 行/秒
    ///   进化态(SpawnReduction=0.3): ~0.7 行/秒
    ///   终极态(SpawnReduction=0.7): ~1.7 行/秒, 20秒消 ~34 行
    /// </summary>
    [Serializable]
    public class AISkillConfig
    {
        // ============================================================
        //  累计消行技能
        //  每消满 N 行在棋盘随机位置生成一个 NxN 炸弹，清除周围方块
        // ============================================================

        [Header("累计消行技能")]
        [Tooltip("每消满N行触发一次炸弹（循环触发）。例: 5 = 每消5行触发")]
        public int BombTriggerLines = 5;

        [Tooltip("炸弹清除范围边长。2 = 2x2 (清4格), 3 = 3x3 (清9格)")]
        public int BombRadius = 2;

        // ============================================================
        //  AI进化（累计消行里程碑）
        //  累计消满 N 行后触发，AI 操作加速 + 方块生成加快
        //  可重复触发：每满 N 行触发一次
        // ============================================================

        [Header("AI进化（累计消行）")]
        [Tooltip("累计消满N行触发AI进化（可重复）。例: 20 = 每20行触发")]
        public int EvolutionTriggerLines = 20;

        [Tooltip("进化持续时间（秒）")]
        public float EvolutionDuration = 10f;

        [Tooltip("进化AI操作速度提升比例。0.5 = 提升50%（延迟 ÷ 1.5）。" +
                 "注意：AI处理速度远超生成速度，此参数影响较小")]
        public float EvolutionSpeedBoost = 0.5f;

        [Tooltip("进化方块生成间隔缩短比例。0.3 = 缩短30%（间隔 × 0.7）。" +
                 "这是进化态的主要加速来源")]
        public float EvolutionSpawnReduction = 0.3f;

        // ============================================================
        //  AI终极形态（累计消行里程碑）
        //  消行更多后触发，全面加速：AI极速操作 + 方块高速生成
        //  可重复触发：每满 N 行触发一次
        //
        //  终极态生成速率示例（UltimateSpawnReduction=0.7 时）：
        //    Stage0: 3.0s × 0.3 = 0.9s/个 → 1.1个/秒 → ~1.7行/秒
        //    Stage4: 1.8s × 0.3 = 0.54s/个 → 1.85个/秒 → ~2.8行/秒
        //    20秒终极期间理论消行：34 ~ 56 行
        // ============================================================

        [Header("AI终极（累计消行）")]
        [Tooltip("累计消满N行触发AI终极形态（可重复）。例: 50 = 每50行触发")]
        public int UltimateTriggerLines = 50;

        [Tooltip("终极持续时间（秒）")]
        public float UltimateDuration = 20f;

        [Tooltip("终极AI操作速度提升比例。1.0 = 提升100%（延迟减半）")]
        public float UltimateSpeedBoost = 1.0f;

        [Tooltip("终极方块生成间隔缩短比例。0.7 = 缩短70%（间隔 × 0.3）。" +
                 "这是终极态的核心加速参数，直接决定消行速率上限")]
        public float UltimateSpawnReduction = 0.7f;

        // ============================================================
        //  连消技能
        //  连续消行达到阈值后触发炸弹，连消越多炸弹越多
        //  3连消→1炸弹，4连消→2炸弹，5连消→3炸弹...
        //  连消中断后计数归零
        // ============================================================

        [Header("连消技能")]
        [Tooltip("达到N连消开始触发炸弹。3 = 3连消起触发，每多1连消多1个炸弹")]
        public int ComboTriggerThreshold = 3;

        [Tooltip("连消炸弹清除范围边长。2 = 2x2")]
        public int ComboBombRadius = 2;

        // ============================================================
        //  一次性消除技能
        //  单次操作消除多行时立即触发炸弹（不需要累计）
        //  消3行 → 小炸弹，消4行 → 大炸弹
        // ============================================================

        [Header("一次性消除技能")]
        [Tooltip("单次消除 >= 3行时触发的炸弹范围边长。2 = 2x2")]
        public int InstantClear3Radius = 2;

        [Tooltip("单次消除 >= 4行时触发的炸弹范围边长。3 = 3x3")]
        public int InstantClear4Radius = 3;
    }

    #endregion

    #region 点赞互动配置

    /// <summary>
    /// 点赞互动配置
    /// 每N秒检查一次，滚动窗口内 点赞/在线人数 > 阈值 时触发
    /// </summary>
    [Serializable]
    public class LikeConfig
    {
        [Header("触发判定")]
        [Tooltip("判定检查间隔（秒）")]
        public float CheckInterval = 15f;

        [Tooltip("点赞计数滚动窗口（秒）")]
        public float RollingWindowDuration = 30f;

        [Tooltip("触发阈值：点赞数/在线人数 > 此值")]
        public float ViewerRatioThreshold = 2f;

        [Header("效果概率")]
        [Tooltip("触发后生成普通方块（1消）的概率")]
        public float NormalBlockChance = 0.10f;

        [Tooltip("触发后生成耐久方块（2消）的概率")]
        public float DurableBlockChance = 0.05f;

        [Tooltip("耐久方块的耐久度")]
        public int DurableBlockDurability = 2;
    }

    #endregion
}
