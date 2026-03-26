using BlockParty.Core.Models.Grid;
using BlockParty.Core.Models.Block;
using BlockParty.Core.Systems.Spawn;
using BlockParty.Core.Presenters;
using BlockParty.Core.AI;
using BlockParty.Core.Managers;
using BlockParty.Configuration;
using BlockParty.Infrastructure.Events;

namespace BlockParty.Core.Systems.Interaction
{
    /// <summary>
    /// 交互上下文：传递给效果执行器的游戏子系统引用
    /// </summary>
    public class InteractionContext
    {
        public GridModel GridModel { get; set; }
        public BlockSpawner BlockSpawner { get; set; }
        public BlockPresenter BlockPresenter { get; set; }
        public BlockFactory BlockFactory { get; set; }
        public ClearPresenter ClearPresenter { get; set; }
        public EventDispatcher EventDispatcher { get; set; }
        public GameConfig Config { get; set; }
        public AIAutoPlayer AIAutoPlayer { get; set; }
        public PlayerManager PlayerManager { get; set; }
    }
}
