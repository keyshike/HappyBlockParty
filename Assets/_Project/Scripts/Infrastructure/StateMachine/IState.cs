namespace BlockParty.Infrastructure.StateMachine
{
    /// <summary>
    /// 状态接口
    /// </summary>
    public interface IState
    {
        /// <summary>
        /// 状态名称
        /// </summary>
        string StateName { get; }

        /// <summary>
        /// 进入状态时调用
        /// </summary>
        void Enter();

        /// <summary>
        /// 每帧更新
        /// </summary>
        void Update();

        /// <summary>
        /// 固定时间步长更新
        /// </summary>
        void FixedUpdate();

        /// <summary>
        /// 退出状态时调用
        /// </summary>
        void Exit();
    }

    /// <summary>
    /// 状态基类（提供默认空实现）
    /// </summary>
    public abstract class StateBase : IState
    {
        public abstract string StateName { get; }

        public virtual void Enter() { }
        public virtual void Update() { }
        public virtual void FixedUpdate() { }
        public virtual void Exit() { }
    }
}
